// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Stationeers.PrefabKit;

/// <summary>
/// Builds a dormant Unity <see cref="GameObject"/> hierarchy, <see cref="Mesh"/>es,
/// <see cref="Material"/>s, and embedded <see cref="Texture2D"/>s from parsed <see cref="GlbSceneData"/>.
/// </summary>
internal static class GlbUnityBuilder {
	/// <summary>
	/// Instantiates <paramref name="scene"/> under <paramref name="templateHost"/> as a dormant
	/// template <see cref="GameObject"/> and records all allocated Unity assets in <paramref name="trackedObjects"/>.
	/// </summary>
	public static GameObject BuildTemplate(
		GlbSceneData scene,
		string rootName,
		Transform templateHost,
		List<Object> trackedObjects
	) {
		if (scene == null || PrefabRegistryHelper.IsHeadless) {
			return null;
		}

		Material[] materials = GlbUnityMaterialBuilder.BuildMaterials(scene, rootName, trackedObjects);
		Mesh[] meshes = BuildMeshes(scene, rootName, trackedObjects);

		GameObject root = new(string.IsNullOrEmpty(rootName) ? "GlbModel" : rootName) {
			hideFlags = HideFlags.HideAndDontSave
		};
		if (templateHost != null) {
			root.transform.SetParent(templateHost, false);
		}
		trackedObjects?.Add(root);

		if (scene.Nodes.Count == 0) {
			AttachMeshesDirectly(scene, meshes, materials, root.transform);
			return root;
		}

		GameObject[] nodeObjects = CreateNodeObjects(scene, meshes, materials);
		bool[] parented = WireNodeHierarchy(scene, nodeObjects, root.transform);
		ApplyNodeTransformsAndPruneOrphans(scene, nodeObjects, parented);

		return root;
	}

	private static void AttachMeshesDirectly(GlbSceneData scene, Mesh[] meshes, Material[] materials, Transform parent) {
		// Scene without explicit nodes: attach meshes directly under root.
		for (int i = 0; i < meshes.Length; i++) {
			if (meshes[i] == null) continue;
			GameObject child = new(meshes[i].name);
			child.transform.SetParent(parent, false);
			AttachMeshComponents(child, scene.Meshes[i], meshes[i], materials);
		}
	}

	private static GameObject[] CreateNodeObjects(GlbSceneData scene, Mesh[] meshes, Material[] materials) {
		GameObject[] nodeObjects = new GameObject[scene.Nodes.Count];
		for (int i = 0; i < scene.Nodes.Count; i++) {
			GlbNodeData node = scene.Nodes[i];
			GameObject go = new(string.IsNullOrEmpty(node.Name) ? $"Node_{i}" : node.Name) {
				hideFlags = HideFlags.HideAndDontSave
			};
			if (node.MeshIndex >= 0 && node.MeshIndex < meshes.Length && meshes[node.MeshIndex] != null) {
				AttachMeshComponents(go, scene.Meshes[node.MeshIndex], meshes[node.MeshIndex], materials);
			}
			nodeObjects[i] = go;
		}
		return nodeObjects;
	}

	private static bool[] WireNodeHierarchy(GlbSceneData scene, GameObject[] nodeObjects, Transform rootTransform) {
		bool[] parented = new bool[scene.Nodes.Count];
		for (int i = 0; i < scene.Nodes.Count; i++) {
			ParentChildNodes(scene.Nodes[i].Children, nodeObjects, nodeObjects[i].transform, parented);
		}
		ParentChildNodes(scene.RootNodes, nodeObjects, rootTransform, parented);
		return parented;
	}

	private static void ParentChildNodes(List<int> childIndices, GameObject[] nodeObjects, Transform parent, bool[] parented) {
		for (int c = 0; c < childIndices.Count; c++) {
			int idx = childIndices[c];
			if (idx >= 0 && idx < nodeObjects.Length) {
				nodeObjects[idx].transform.SetParent(parent, false);
				parented[idx] = true;
			}
		}
	}

	private static void ApplyNodeTransformsAndPruneOrphans(GlbSceneData scene, GameObject[] nodeObjects, bool[] parented) {
		// Apply local TRS transforms after parenting so localPosition/Rotation/Scale are exact,
		// and destroy any orphan nodes not referenced by the active scene to prevent leaks.
		for (int i = 0; i < scene.Nodes.Count; i++) {
			if (!parented[i]) {
				Object.Destroy(nodeObjects[i]);
				continue;
			}
			GlbNodeData node = scene.Nodes[i];
			Transform t = nodeObjects[i].transform;
			t.localPosition = new Vector3(node.LocalPosition.X, node.LocalPosition.Y, node.LocalPosition.Z);
			t.localRotation = new Quaternion(node.LocalRotation.X, node.LocalRotation.Y, node.LocalRotation.Z, node.LocalRotation.W);
			t.localScale = new Vector3(node.LocalScale.X, node.LocalScale.Y, node.LocalScale.Z);
		}
	}

	private static Mesh[] BuildMeshes(GlbSceneData scene, string rootName, List<Object> trackedObjects) {
		Mesh[] meshes = new Mesh[scene.Meshes.Count];
		for (int i = 0; i < scene.Meshes.Count; i++) {
			Mesh mesh = BuildSingleMesh(i, scene.Meshes[i], rootName);
			if (mesh != null) {
				meshes[i] = mesh;
				trackedObjects?.Add(mesh);
			}
		}
		return meshes;
	}

	private static Mesh BuildSingleMesh(int index, GlbMeshData src, string rootName) {
		if (src.Positions == null || src.Positions.Length == 0 || src.Submeshes.Count == 0) {
			return null;
		}

		int vertCount = src.Positions.Length;
		Mesh mesh = new() {
			name = string.IsNullOrEmpty(src.Name) ? $"{rootName}_Mesh_{index}" : src.Name,
			hideFlags = HideFlags.HideAndDontSave
		};
		if (vertCount > 65535) {
			mesh.indexFormat = IndexFormat.UInt32;
		}

		mesh.vertices = ToVector3Array(src.Positions);
		ApplyOptionalMeshBuffers(mesh, src, vertCount);

		mesh.subMeshCount = src.Submeshes.Count;
		for (int s = 0; s < src.Submeshes.Count; s++) {
			mesh.SetTriangles(src.Submeshes[s].Indices, s, calculateBounds: false);
		}

		EnsureMeshNormalsAndTangents(mesh, src, vertCount);
		mesh.RecalculateBounds();
		mesh.Optimize();
		return mesh;
	}

	private static void EnsureMeshNormalsAndTangents(Mesh mesh, GlbMeshData src, int vertCount) {
		if (src.Normals == null || src.Normals.Length != vertCount) {
			mesh.RecalculateNormals();
		}
		if ((src.Tangents == null || src.Tangents.Length != vertCount)
			&& src.Uv0 != null
			&& src.Uv0.Length == vertCount) {
			mesh.RecalculateTangents();
		}
	}

	private static void ApplyOptionalMeshBuffers(Mesh mesh, GlbMeshData src, int vertCount) {
		ApplyOptionalGeometryBuffers(mesh, src, vertCount);
		ApplyOptionalSurfaceBuffers(mesh, src, vertCount);
	}

	private static void ApplyOptionalGeometryBuffers(Mesh mesh, GlbMeshData src, int vertCount) {
		if (src.Normals != null && src.Normals.Length == vertCount) {
			mesh.normals = ToVector3Array(src.Normals);
		}
		if (src.Tangents != null && src.Tangents.Length == vertCount) {
			mesh.tangents = ToVector4Array(src.Tangents);
		}
	}

	private static void ApplyOptionalSurfaceBuffers(Mesh mesh, GlbMeshData src, int vertCount) {
		if (src.Uv0 != null && src.Uv0.Length == vertCount) {
			mesh.uv = ToVector2Array(src.Uv0);
		}
		if (src.Uv1 != null && src.Uv1.Length == vertCount) {
			mesh.uv2 = ToVector2Array(src.Uv1);
		}
		if (src.Colors != null && src.Colors.Length == vertCount) {
			mesh.colors = ToColorArray(src.Colors);
		}
	}

	private static Vector3[] ToVector3Array(GlbVec3[] src) {
		Vector3[] result = new Vector3[src.Length];
		for (int i = 0; i < src.Length; i++) {
			GlbVec3 v = src[i];
			result[i] = new Vector3(v.X, v.Y, v.Z);
		}
		return result;
	}

	private static Vector4[] ToVector4Array(GlbVec4[] src) {
		Vector4[] result = new Vector4[src.Length];
		for (int i = 0; i < src.Length; i++) {
			GlbVec4 v = src[i];
			result[i] = new Vector4(v.X, v.Y, v.Z, v.W);
		}
		return result;
	}

	private static Vector2[] ToVector2Array(GlbVec2[] src) {
		Vector2[] result = new Vector2[src.Length];
		for (int i = 0; i < src.Length; i++) {
			GlbVec2 v = src[i];
			result[i] = new Vector2(v.X, v.Y);
		}
		return result;
	}

	private static Color[] ToColorArray(GlbVec4[] src) {
		Color[] result = new Color[src.Length];
		for (int i = 0; i < src.Length; i++) {
			GlbVec4 v = src[i];
			result[i] = new Color(v.X, v.Y, v.Z, v.W);
		}
		return result;
	}

	private static void AttachMeshComponents(
		GameObject go,
		GlbMeshData meshData,
		Mesh mesh,
		Material[] materials
	) {
		MeshFilter mf = go.AddComponent<MeshFilter>();
		mf.sharedMesh = mesh;

		MeshRenderer mr = go.AddComponent<MeshRenderer>();
		Material[] assigned = new Material[meshData.Submeshes.Count];
		for (int s = 0; s < meshData.Submeshes.Count; s++) {
			int matIdx = meshData.Submeshes[s].MaterialIndex;
			if (matIdx >= 0 && matIdx < materials.Length) {
				assigned[s] = materials[matIdx];
			}
		}
		mr.sharedMaterials = assigned;
	}
}

/// <summary>
/// Builds Unity <see cref="Texture2D"/> and <see cref="Material"/> instances from parsed <see cref="GlbSceneData"/>.
/// </summary>
internal static class GlbUnityMaterialBuilder {
	/// <summary>Builds Unity <see cref="Material"/> instances and embedded textures for all materials in <paramref name="scene"/>.</summary>
	public static Material[] BuildMaterials(GlbSceneData scene, string rootName, List<Object> trackedObjects) {
		Texture2D[] textures = BuildTextures(scene, rootName, trackedObjects);
		Material[] materials = new Material[scene.Materials.Count];
		Shader baseShader = PrefabShaderIds.FindStandardShaderFallback();
		if (baseShader == null) {
			return materials;
		}

		for (int i = 0; i < scene.Materials.Count; i++) {
			Material mat = BuildSingleMaterial(i, scene.Materials[i], baseShader, textures);
			materials[i] = mat;
			trackedObjects?.Add(mat);
		}
		return materials;
	}

	/// <summary>Decodes PNG/JPEG bytes into a Unity <see cref="Texture2D"/> with optional mipmaps, DXT compression, and non-readable upload.</summary>
	internal static Texture2D DecodePngTexture(byte[] bytes, string name, bool mipChain, bool readable, bool linear) {
		if (bytes == null || bytes.Length == 0) {
			return null;
		}
		Texture2D tex = new(2, 2, TextureFormat.RGBA32, mipChain, linear) {
			name = name ?? string.Empty,
			hideFlags = HideFlags.HideAndDontSave
		};
		if (!ImageConversion.LoadImage(tex, bytes, markNonReadable: false)) {
			Object.Destroy(tex);
			return null;
		}
		if (!readable && (tex.width & 3) == 0 && (tex.height & 3) == 0) {
			tex.Compress(highQuality: true);
		}
		tex.Apply(updateMipmaps: mipChain, makeNoLongerReadable: !readable);
		return tex;
	}

	private static Texture2D[] BuildTextures(GlbSceneData scene, string rootName, List<Object> trackedObjects) {
		Texture2D[] textures = new Texture2D[scene.Images.Count];
		for (int i = 0; i < scene.Images.Count; i++) {
			Texture2D tex = DecodePngTexture(scene.Images[i], $"{rootName}_Tex_{i}", mipChain: true, readable: false, linear: false);
			if (tex != null) {
				textures[i] = tex;
				trackedObjects?.Add(tex);
			}
		}
		return textures;
	}

	private static Material BuildSingleMaterial(int index, GlbMaterialData src, Shader baseShader, Texture2D[] textures) {
		Material mat = new(baseShader) {
			name = string.IsNullOrEmpty(src.Name) ? $"Material_{index}" : src.Name,
			hideFlags = HideFlags.HideAndDontSave,
			color = new Color(src.BaseColor.X, src.BaseColor.Y, src.BaseColor.Z, src.BaseColor.W),
			enableInstancing = true
		};
		if (mat.HasProperty(PrefabShaderIds.Metallic)) {
			mat.SetFloat(PrefabShaderIds.Metallic, src.Metallic);
		}
		if (mat.HasProperty(PrefabShaderIds.Glossiness)) {
			mat.SetFloat(PrefabShaderIds.Glossiness, Mathf.Clamp01(1f - src.Roughness));
		}
		if (src.BaseColorImageIndex >= 0 && src.BaseColorImageIndex < textures.Length && textures[src.BaseColorImageIndex] != null) {
			mat.mainTexture = textures[src.BaseColorImageIndex];
		}
		return mat;
	}
}

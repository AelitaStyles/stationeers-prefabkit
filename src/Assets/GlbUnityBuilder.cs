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
	private static readonly int MetallicId = Shader.PropertyToID("_Metallic");
	private static readonly int GlossinessId = Shader.PropertyToID("_Glossiness");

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

		Texture2D[] textures = BuildTextures(scene, rootName, trackedObjects);
		Material[] materials = BuildMaterials(scene, textures, trackedObjects);
		Mesh[] meshes = BuildMeshes(scene, rootName, trackedObjects);

		GameObject root = new(string.IsNullOrEmpty(rootName) ? "GlbModel" : rootName);
		root.hideFlags = HideFlags.HideAndDontSave;
		if (templateHost != null) {
			root.transform.SetParent(templateHost, false);
		}
		trackedObjects?.Add(root);

		if (scene.Nodes.Count == 0) {
			// Scene without explicit nodes: attach meshes directly under root.
			for (int i = 0; i < meshes.Length; i++) {
				if (meshes[i] == null) continue;
				GameObject child = new(meshes[i].name);
				child.transform.SetParent(root.transform, false);
				AttachMeshComponents(child, scene.Meshes[i], meshes[i], materials);
			}
			return root;
		}

		GameObject[] nodeObjects = new GameObject[scene.Nodes.Count];
		for (int i = 0; i < scene.Nodes.Count; i++) {
			GlbNodeData node = scene.Nodes[i];
			GameObject go = new(string.IsNullOrEmpty(node.Name) ? $"Node_{i}" : node.Name);
			if (node.MeshIndex >= 0 && node.MeshIndex < meshes.Length && meshes[node.MeshIndex] != null) {
				AttachMeshComponents(go, scene.Meshes[node.MeshIndex], meshes[node.MeshIndex], materials);
			}
			nodeObjects[i] = go;
		}

		for (int i = 0; i < scene.Nodes.Count; i++) {
			GlbNodeData node = scene.Nodes[i];
			for (int c = 0; c < node.Children.Count; c++) {
				int childIdx = node.Children[c];
				if (childIdx >= 0 && childIdx < nodeObjects.Length) {
					nodeObjects[childIdx].transform.SetParent(nodeObjects[i].transform, false);
				}
			}
		}

		for (int r = 0; r < scene.RootNodes.Count; r++) {
			int rootIdx = scene.RootNodes[r];
			if (rootIdx >= 0 && rootIdx < nodeObjects.Length) {
				nodeObjects[rootIdx].transform.SetParent(root.transform, false);
			}
		}

		// Apply local TRS transforms after parenting so localPosition/Rotation/Scale are exact.
		for (int i = 0; i < scene.Nodes.Count; i++) {
			GlbNodeData node = scene.Nodes[i];
			Transform t = nodeObjects[i].transform;
			t.localPosition = new Vector3(node.LocalPosition.X, node.LocalPosition.Y, node.LocalPosition.Z);
			t.localRotation = new Quaternion(node.LocalRotation.X, node.LocalRotation.Y, node.LocalRotation.Z, node.LocalRotation.W);
			t.localScale = new Vector3(node.LocalScale.X, node.LocalScale.Y, node.LocalScale.Z);
		}

		return root;
	}

	private static Texture2D[] BuildTextures(GlbSceneData scene, string rootName, List<Object> trackedObjects) {
		Texture2D[] textures = new Texture2D[scene.Images.Count];
		for (int i = 0; i < scene.Images.Count; i++) {
			byte[] imgBytes = scene.Images[i];
			if (imgBytes == null || imgBytes.Length == 0) continue;

			Texture2D tex = new(2, 2, TextureFormat.RGBA32, mipChain: true) {
				name = $"{rootName}_Tex_{i}",
				hideFlags = HideFlags.HideAndDontSave
			};
			if (ImageConversion.LoadImage(tex, imgBytes, markNonReadable: false)) {
				if ((tex.width & 3) == 0 && (tex.height & 3) == 0) {
					tex.Compress(highQuality: true);
				}
				tex.Apply(updateMipmaps: true, makeNoLongerReadable: true);
				textures[i] = tex;
				trackedObjects?.Add(tex);
			} else {
				Object.Destroy(tex);
			}
		}
		return textures;
	}

	private static Material[] BuildMaterials(GlbSceneData scene, Texture2D[] textures, List<Object> trackedObjects) {
		Shader standard = Shader.Find("Standard");
		Material[] materials = new Material[scene.Materials.Count];
		for (int i = 0; i < scene.Materials.Count; i++) {
			GlbMaterialData src = scene.Materials[i];
			Material mat = standard != null ? new Material(standard) : new Material(Shader.Find("Sprites/Default"));
			mat.name = string.IsNullOrEmpty(src.Name) ? $"Material_{i}" : src.Name;
			mat.hideFlags = HideFlags.HideAndDontSave;
			mat.color = new Color(src.BaseColor.X, src.BaseColor.Y, src.BaseColor.Z, src.BaseColor.W);
			if (mat.HasProperty(MetallicId)) {
				mat.SetFloat(MetallicId, src.Metallic);
			}
			if (mat.HasProperty(GlossinessId)) {
				mat.SetFloat(GlossinessId, Mathf.Clamp01(1f - src.Roughness));
			}
			if (src.BaseColorImageIndex >= 0 && src.BaseColorImageIndex < textures.Length && textures[src.BaseColorImageIndex] != null) {
				mat.mainTexture = textures[src.BaseColorImageIndex];
			}
			materials[i] = mat;
			trackedObjects?.Add(mat);
		}
		return materials;
	}

	private static Mesh[] BuildMeshes(GlbSceneData scene, string rootName, List<Object> trackedObjects) {
		Mesh[] meshes = new Mesh[scene.Meshes.Count];
		for (int i = 0; i < scene.Meshes.Count; i++) {
			GlbMeshData src = scene.Meshes[i];
			if (src.Positions == null || src.Positions.Length == 0 || src.Submeshes.Count == 0) {
				continue;
			}

			Mesh mesh = new() {
				name = string.IsNullOrEmpty(src.Name) ? $"{rootName}_Mesh_{i}" : src.Name,
				hideFlags = HideFlags.HideAndDontSave
			};
			if (src.Positions.Length > 65535) {
				mesh.indexFormat = IndexFormat.UInt32;
			}

			Vector3[] verts = new Vector3[src.Positions.Length];
			for (int v = 0; v < verts.Length; v++) {
				GlbVec3 p = src.Positions[v];
				verts[v] = new Vector3(p.X, p.Y, p.Z);
			}
			mesh.vertices = verts;

			if (src.Normals != null && src.Normals.Length == verts.Length) {
				Vector3[] norms = new Vector3[verts.Length];
				for (int v = 0; v < norms.Length; v++) {
					GlbVec3 n = src.Normals[v];
					norms[v] = new Vector3(n.X, n.Y, n.Z);
				}
				mesh.normals = norms;
			}

			if (src.Tangents != null && src.Tangents.Length == verts.Length) {
				Vector4[] tans = new Vector4[verts.Length];
				for (int v = 0; v < tans.Length; v++) {
					GlbVec4 t = src.Tangents[v];
					tans[v] = new Vector4(t.X, t.Y, t.Z, t.W);
				}
				mesh.tangents = tans;
			}

			if (src.Uv0 != null && src.Uv0.Length == verts.Length) {
				Vector2[] uv0 = new Vector2[verts.Length];
				for (int v = 0; v < uv0.Length; v++) {
					GlbVec2 uv = src.Uv0[v];
					uv0[v] = new Vector2(uv.X, uv.Y);
				}
				mesh.uv = uv0;
			}

			if (src.Uv1 != null && src.Uv1.Length == verts.Length) {
				Vector2[] uv1 = new Vector2[verts.Length];
				for (int v = 0; v < uv1.Length; v++) {
					GlbVec2 uv = src.Uv1[v];
					uv1[v] = new Vector2(uv.X, uv.Y);
				}
				mesh.uv2 = uv1;
			}

			if (src.Colors != null && src.Colors.Length == verts.Length) {
				Color[] cols = new Color[verts.Length];
				for (int v = 0; v < cols.Length; v++) {
					GlbVec4 c = src.Colors[v];
					cols[v] = new Color(c.X, c.Y, c.Z, c.W);
				}
				mesh.colors = cols;
			}

			mesh.subMeshCount = src.Submeshes.Count;
			for (int s = 0; s < src.Submeshes.Count; s++) {
				mesh.SetTriangles(src.Submeshes[s].Indices, s, calculateBounds: false);
			}

			if (src.Normals == null || src.Normals.Length != verts.Length) {
				mesh.RecalculateNormals();
			}
			mesh.RecalculateBounds();

			meshes[i] = mesh;
			trackedObjects?.Add(mesh);
		}
		return meshes;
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

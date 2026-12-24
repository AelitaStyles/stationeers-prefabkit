// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using UnityEngine;
using UnityEngine.Rendering;

namespace Stationeers.PrefabKit;

/// <summary>
/// Bakes a glTF node hierarchy's root-relative transform into a standalone <see cref="Mesh"/>
/// when callers load a bare mesh via <see cref="EmbeddedAssetPack.LoadMesh"/> instead of
/// instantiating the full <see cref="GameObject"/> hierarchy.
/// </summary>
internal static class GlbMeshTransformBaker {
	private const float IdentityEpsilon = 1e-5f;

	/// <summary>
	/// Returns <paramref name="sourceMesh"/> directly if <paramref name="meshTransform"/> has an
	/// identity transform relative to <paramref name="modelRoot"/>; otherwise returns a new baked
	/// <see cref="Mesh"/> with vertices, normals, and tangents transformed into model-root space.
	/// </summary>
	public static Mesh BakeToModelRoot(
		Transform modelRoot,
		Transform meshTransform,
		Mesh sourceMesh,
		out bool createdClone
	) {
		createdClone = false;
		if (modelRoot == null || meshTransform == null || sourceMesh == null) {
			return sourceMesh;
		}

		Matrix4x4 localToRoot = modelRoot.worldToLocalMatrix * meshTransform.localToWorldMatrix;
		if (IsIdentityMatrix(localToRoot)) {
			return sourceMesh;
		}

		Mesh baked = CreateBakedMesh(sourceMesh, localToRoot);
		createdClone = true;
		return baked;
	}

	private static Mesh CreateBakedMesh(Mesh source, Matrix4x4 localToRoot) {
		Vector3[] srcVerts = source.vertices;
		Vector3[] dstVerts = new Vector3[srcVerts.Length];
		for (int i = 0; i < srcVerts.Length; i++) {
			dstVerts[i] = localToRoot.MultiplyPoint3x4(srcVerts[i]);
		}

		Mesh baked = new() {
			name = source.name,
			hideFlags = HideFlags.HideAndDontSave,
			indexFormat = source.indexFormat,
			vertices = dstVerts,
			uv = source.uv,
			uv2 = source.uv2,
			colors = source.colors,
			subMeshCount = source.subMeshCount
		};

		bool flipWinding = localToRoot.determinant < 0f;
		ApplyBakedNormals(source, baked, localToRoot);
		ApplyBakedTangents(source, baked, localToRoot, flipWinding);
		CopySubMeshes(source, baked, flipWinding);
		baked.RecalculateBounds();
		return baked;
	}

	private static void ApplyBakedNormals(Mesh source, Mesh baked, Matrix4x4 localToRoot) {
		Vector3[] srcNormals = source.normals;
		if (srcNormals == null || srcNormals.Length == 0) {
			return;
		}

		Matrix4x4 normalMatrix = localToRoot.inverse.transpose;
		Vector3[] dstNormals = new Vector3[srcNormals.Length];
		for (int i = 0; i < srcNormals.Length; i++) {
			Vector3 n = normalMatrix.MultiplyVector(srcNormals[i]);
			dstNormals[i] = n.sqrMagnitude > 1e-12f ? n.normalized : Vector3.up;
		}
		baked.normals = dstNormals;
	}

	private static void ApplyBakedTangents(Mesh source, Mesh baked, Matrix4x4 localToRoot, bool flipHandedness) {
		Vector4[] srcTangents = source.tangents;
		if (srcTangents == null || srcTangents.Length == 0) {
			return;
		}

		Vector4[] dstTangents = new Vector4[srcTangents.Length];
		for (int i = 0; i < srcTangents.Length; i++) {
			Vector4 t = srcTangents[i];
			Vector3 dir = localToRoot.MultiplyVector(new Vector3(t.x, t.y, t.z));
			dir = dir.sqrMagnitude > 1e-12f ? dir.normalized : Vector3.right;
			dstTangents[i] = new Vector4(dir.x, dir.y, dir.z, flipHandedness ? -t.w : t.w);
		}
		baked.tangents = dstTangents;
	}

	private static void CopySubMeshes(Mesh source, Mesh baked, bool flipWinding) {
		for (int s = 0; s < source.subMeshCount; s++) {
			int[] indices = source.GetIndices(s);
			MeshTopology topology = source.GetTopology(s);
			if (flipWinding && topology == MeshTopology.Triangles) {
				FlipTriangleWinding(indices);
			}
			baked.SetIndices(indices, topology, s);
		}
	}

	private static void FlipTriangleWinding(int[] indices) {
		for (int i = 0; i + 2 < indices.Length; i += 3) {
			(indices[i + 1], indices[i + 2]) = (indices[i + 2], indices[i + 1]);
		}
	}

	private static bool IsIdentityMatrix(Matrix4x4 m) {
		Matrix4x4 id = Matrix4x4.identity;
		for (int i = 0; i < 16; i++) {
			if (Mathf.Abs(m[i] - id[i]) > IdentityEpsilon) {
				return false;
			}
		}
		return true;
	}
}

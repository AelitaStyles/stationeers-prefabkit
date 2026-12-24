// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Stationeers.PrefabKit;

/// <summary>
/// Internal world-space box-mapped UV projection helper backing
/// <see cref="PrefabSurfaceHelper.ApplyWorldAlignedUvs"/>.
/// </summary>
internal static class PrefabWorldUvHelper {
	internal static Mesh ApplyWorldAlignedUvs(
		MeshFilter filter,
		MeshRenderer renderer,
		Func<string, bool> slotPredicate,
		float tileMeters
	) {
		if (!CanProject(filter, renderer, slotPredicate, tileMeters)) {
			return null;
		}

		Material[] mats = renderer.sharedMaterials;
		if (mats == null || mats.Length == 0) {
			return null;
		}

		Mesh original = filter.sharedMesh;
		if (!original.isReadable) {
			return null;
		}
		bool[] targetVerts = CollectMatchingVertices(original, mats, slotPredicate);
		if (targetVerts == null) {
			return null;
		}

		Mesh clone = Object.Instantiate(original);
		clone.name = $"{original.name}_WorldUv";
		ReprojectVertices(clone, filter.transform, targetVerts, tileMeters);
		filter.sharedMesh = clone;
		return clone;
	}

	private static bool CanProject(
		MeshFilter filter,
		MeshRenderer renderer,
		Func<string, bool> slotPredicate,
		float tileMeters
	) =>
		!PrefabRegistryHelper.IsHeadless
		&& filter != null
		&& renderer != null
		&& filter.sharedMesh != null
		&& slotPredicate != null
		&& tileMeters > 0f;

	private static bool[] CollectMatchingVertices(Mesh mesh, Material[] mats, Func<string, bool> slotPredicate) {
		int subMeshCount = Math.Min(mesh.subMeshCount, mats.Length);
		bool[] marked = null;

		for (int s = 0; s < subMeshCount; s++) {
			string matName = mats[s] != null ? mats[s].name : string.Empty;
			if (!slotPredicate(matName)) {
				continue;
			}
			marked ??= new bool[mesh.vertexCount];
			MarkSubmeshVertices(mesh, s, marked);
		}

		return marked;
	}

	private static void MarkSubmeshVertices(Mesh mesh, int subMeshIndex, bool[] marked) {
		int[] tris = mesh.GetTriangles(subMeshIndex);
		for (int i = 0; i < tris.Length; i++) {
			int vi = tris[i];
			if (vi >= 0 && vi < marked.Length) {
				marked[vi] = true;
			}
		}
	}

	private static void ReprojectVertices(Mesh clone, Transform tf, bool[] targetVerts, float tileMeters) {
		Vector3[] verts = clone.vertices;
		Vector3[] normals = clone.normals;
		Vector2[] uvs = clone.uv;
		if (uvs == null || uvs.Length != verts.Length) {
			uvs = new Vector2[verts.Length];
		}

		for (int i = 0; i < verts.Length; i++) {
			if (!targetVerts[i]) {
				continue;
			}
			Vector3 worldPos = tf.TransformPoint(verts[i]);
			Vector3 worldNorm = normals != null && i < normals.Length
				? tf.TransformDirection(normals[i])
				: Vector3.up;
			uvs[i] = ProjectWorldUv(worldPos, worldNorm, tileMeters);
		}
		clone.uv = uvs;
	}

	private static Vector2 ProjectWorldUv(Vector3 worldPos, Vector3 worldNorm, float tileMeters) {
		float ax = Mathf.Abs(worldNorm.x);
		float ay = Mathf.Abs(worldNorm.y);
		float az = Mathf.Abs(worldNorm.z);

		if (ay >= ax && ay >= az) {
			return new Vector2(worldPos.x / tileMeters, worldPos.z / tileMeters);
		}
		if (az >= ax) {
			return new Vector2(worldPos.x / tileMeters, worldPos.y / tileMeters);
		}
		return new Vector2(worldPos.z / tileMeters, worldPos.y / tileMeters);
	}
}

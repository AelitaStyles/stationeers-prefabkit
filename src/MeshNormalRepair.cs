// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System.Collections.Generic;
using Assets.Scripts;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Stationeers.PrefabKit;

/// <summary>
/// Repairs inverted or degenerate vertex normals on cloned or imported meshes and tracks
/// owned repaired <see cref="Mesh"/> clones for disposal on <c>Prefab.Clear</c> or shutdown.
/// </summary>
public static class PrefabMeshNormalRepair {
	private const float MinSqrMagnitude = 1e-10f;

	private static readonly Dictionary<(Mesh Source, int SubMeshIndex), Mesh> RepairedCache = new();
	private static readonly List<Mesh> OwnedMeshes = new();

	/// <summary>
	/// Repairs inverted or degenerate vertex normals on <paramref name="source"/> for either
	/// a specific <paramref name="subMeshIndex"/> or all submeshes when negative.
	/// Returns a cached owned clone when repairs were needed, <paramref name="source"/> when
	/// unchanged or running headless, or <c>null</c> if <paramref name="source"/> is <c>null</c>.
	/// </summary>
	public static Mesh RepairMesh(Mesh source, int subMeshIndex = -1) {
		if (source == null) {
			return null;
		}
		if (GameManager.IsBatchMode || !source.isReadable) {
			return source;
		}

		var cacheKey = (source, subMeshIndex);
		if (RepairedCache.TryGetValue(cacheKey, out Mesh cached) && cached != null) {
			return cached;
		}

		Mesh repaired = TryBuildRepairedClone(source, subMeshIndex);
		if (repaired == null) {
			return source;
		}

		RepairedCache[cacheKey] = repaired;
		OwnedMeshes.Add(repaired);
		return repaired;
	}

	/// <summary>
	/// Repairs inverted or degenerate vertex normals on every <see cref="MeshFilter"/> under
	/// <paramref name="modelRoot"/> (including inactive children) and replaces each filter's
	/// <see cref="MeshFilter.sharedMesh"/> when a repaired clone is produced.
	/// Returns the number of mesh filters updated.
	/// </summary>
	public static int RepairRendererMeshes(GameObject modelRoot, int subMeshIndex = -1) {
		if (GameManager.IsBatchMode || modelRoot == null) {
			return 0;
		}

		int updated = 0;
		MeshFilter[] filters = modelRoot.GetComponentsInChildren<MeshFilter>(includeInactive: true);
		for (int i = 0; i < filters.Length; i++) {
			if (TryRepairMeshFilter(filters[i], subMeshIndex)) {
				updated++;
			}
		}
		return updated;
	}

	/// <summary>Destroys all owned repaired mesh clones and clears the repair cache.</summary>
	public static void Reset() {
		for (int i = 0; i < OwnedMeshes.Count; i++) {
			Mesh mesh = OwnedMeshes[i];
			if (mesh != null) {
				Object.Destroy(mesh);
			}
		}
		OwnedMeshes.Clear();
		RepairedCache.Clear();
	}

	/// <summary>Repairs <paramref name="filter"/>'s shared mesh if needed; returns <c>true</c> if replaced.</summary>
	private static bool TryRepairMeshFilter(MeshFilter filter, int subMeshIndex) {
		if (filter == null || filter.sharedMesh == null) {
			return false;
		}

		Mesh original = filter.sharedMesh;
		Mesh repaired = RepairMesh(original, subMeshIndex);
		if (repaired == null || repaired == original) {
			return false;
		}

		filter.sharedMesh = repaired;
		return true;
	}

	/// <summary>Clones <paramref name="source"/> with repaired normals when needed, or returns <c>null</c>.</summary>
	private static Mesh TryBuildRepairedClone(Mesh source, int subMeshIndex) {
		Vector3[] vertices = source.vertices;
		if (vertices == null || vertices.Length == 0 || source.subMeshCount <= 0) {
			return null;
		}

		Vector3[] normals = source.normals;
		if (normals == null || normals.Length != vertices.Length) {
			return CloneWithRecalculatedNormals(source);
		}

		if (!RepairNormalsAcrossSubmeshes(source, vertices, normals, subMeshIndex)) {
			return null;
		}

		return CreateOwnedClone(source, normals);
	}

	/// <summary>Clones <paramref name="source"/> and calls <see cref="Mesh.RecalculateNormals()"/> when normals are absent.</summary>
	private static Mesh CloneWithRecalculatedNormals(Mesh source) {
		Mesh clone = Object.Instantiate(source);
		clone.name = $"{source.name}_FixedNormals";
		clone.RecalculateNormals();
		clone.hideFlags = HideFlags.HideAndDontSave;
		return clone;
	}

	/// <summary>Creates an owned clone of <paramref name="source"/> with the repaired <paramref name="normals"/> applied.</summary>
	private static Mesh CreateOwnedClone(Mesh source, Vector3[] normals) {
		Mesh clone = Object.Instantiate(source);
		clone.name = $"{source.name}_FixedNormals";
		clone.normals = normals;
		clone.hideFlags = HideFlags.HideAndDontSave;
		return clone;
	}

	/// <summary>Repairs inverted or degenerate normals across the requested submesh range.</summary>
	private static bool RepairNormalsAcrossSubmeshes(
		Mesh source,
		Vector3[] vertices,
		Vector3[] normals,
		int subMeshIndex
	) {
		int start = subMeshIndex >= 0 ? subMeshIndex : 0;
		int end = subMeshIndex >= 0 ? subMeshIndex + 1 : source.subMeshCount;
		if (start >= source.subMeshCount) {
			return false;
		}

		bool repairedAny = false;
		HashSet<int> checkedVerts = new();
		for (int sub = start; sub < end; sub++) {
			int[] tris = source.GetTriangles(sub);
			if (tris != null && tris.Length >= 3 && RepairSubmeshNormals(vertices, normals, tris, checkedVerts)) {
				repairedAny = true;
			}
		}
		return repairedAny;
	}

	/// <summary>Flips inverted normals and rebuilds degenerate normals against each triangle's face normal.</summary>
	private static bool RepairSubmeshNormals(
		Vector3[] vertices,
		Vector3[] normals,
		int[] tris,
		HashSet<int> checkedVerts
	) {
		bool repairedAny = false;
		for (int i = 0; i + 2 < tris.Length; i += 3) {
			Vector3 faceNormal = Vector3.Cross(
				vertices[tris[i + 1]] - vertices[tris[i]],
				vertices[tris[i + 2]] - vertices[tris[i]]
			);
			if (faceNormal.sqrMagnitude < MinSqrMagnitude) {
				continue;
			}

			if (RepairTriangleVertices(normals, tris, i, faceNormal, checkedVerts)) {
				repairedAny = true;
			}
		}
		return repairedAny;
	}

	/// <summary>Checks and repairs the three vertex normals of one triangle against <paramref name="faceNormal"/>.</summary>
	private static bool RepairTriangleVertices(
		Vector3[] normals,
		int[] tris,
		int triOffset,
		Vector3 faceNormal,
		HashSet<int> checkedVerts
	) {
		bool repaired = false;
		for (int k = 0; k < 3; k++) {
			int vi = tris[triOffset + k];
			if (!checkedVerts.Add(vi)) {
				continue;
			}

			if (normals[vi].sqrMagnitude < MinSqrMagnitude) {
				normals[vi] = faceNormal.normalized;
				repaired = true;
			} else if (Vector3.Dot(normals[vi], faceNormal) < 0f) {
				normals[vi] = -normals[vi];
				repaired = true;
			}
		}
		return repaired;
	}
}

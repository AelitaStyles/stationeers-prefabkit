// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using Assets.Scripts.Objects;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Stationeers.PrefabKit;

/// <summary>
/// Internal bounds computation, collider fitting, hierarchy lookup, and submesh UV aspect measurement
/// helpers backing <see cref="PrefabRegistryHelper"/>.
/// </summary>
internal static class PrefabGeometryHelper {
	private static readonly Dictionary<(Mesh, int), float> SubmeshAspectCache = new();

	internal static void Reset() {
		SubmeshAspectCache.Clear();
	}

	internal static Bounds TransformBounds(Transform source, Transform targetSpace, Bounds localBounds) {
		if (source == null || targetSpace == null) return localBounds;

		Vector3 min = new(float.MaxValue, float.MaxValue, float.MaxValue);
		Vector3 max = new(float.MinValue, float.MinValue, float.MinValue);
		Vector3 bMin = localBounds.min;
		Vector3 bMax = localBounds.max;

		for (int mask = 0; mask < 8; mask++) {
			Vector3 corner = new(
				(mask & 1) == 0 ? bMin.x : bMax.x,
				(mask & 2) == 0 ? bMin.y : bMax.y,
				(mask & 4) == 0 ? bMin.z : bMax.z
			);
			Vector3 pt = targetSpace.InverseTransformPoint(source.TransformPoint(corner));
			min = Vector3.Min(min, pt);
			max = Vector3.Max(max, pt);
		}

		Bounds result = new();
		result.SetMinMax(min, max);
		return result;
	}

	internal static bool FitBoundsToModel(
		Thing target,
		GameObject modelRoot,
		bool stripMeshColliders,
		bool addBoxColliderIfMissing
	) {
		if (target == null || modelRoot == null) return false;
		if (!TryComputeCombinedBounds(target.transform, modelRoot, out Bounds combined)) {
			return false;
		}

		BoxCollider col = FindOrAddPrimaryBoxCollider(target, addBoxColliderIfMissing);
		if (stripMeshColliders) {
			StripExtraNonTriggerColliders(target, col);
		}
		if (col != null) {
			ApplyBoundsToBoxCollider(target.transform, col, combined);
		}

		target.Bounds = combined;
		RefreshInteractableBounds(target);
		return true;
	}

	internal static void RefreshInteractableBounds(Thing target) {
		if (target == null || target.Interactables == null) {
			return;
		}
		for (int i = 0; i < target.Interactables.Count; i++) {
			target.Interactables[i]?.CacheBounds();
		}
	}

	private static bool TryComputeCombinedBounds(Transform targetSpace, GameObject modelRoot, out Bounds combined) {
		combined = default;
		bool hasBounds = false;
		MeshFilter[] filters = modelRoot.GetComponentsInChildren<MeshFilter>(true);
		for (int i = 0; i < filters.Length; i++) {
			MeshFilter mf = filters[i];
			if (mf == null || mf.sharedMesh == null || mf.sharedMesh.vertexCount == 0) continue;
			Bounds b = TransformMeshBounds(mf.transform, targetSpace, mf.sharedMesh);
			if (!hasBounds) {
				combined = b;
				hasBounds = true;
			} else {
				combined.Encapsulate(b);
			}
		}
		return hasBounds;
	}

	private static Bounds TransformMeshBounds(Transform source, Transform targetSpace, Mesh mesh) {
		if (!mesh.isReadable || Quaternion.Angle(source.rotation, targetSpace.rotation) <= 0.1f) {
			return TransformBounds(source, targetSpace, mesh.bounds);
		}
		Vector3[] verts = mesh.vertices;
		if (verts == null || verts.Length == 0) {
			return TransformBounds(source, targetSpace, mesh.bounds);
		}
		Matrix4x4 toTarget = targetSpace.worldToLocalMatrix * source.localToWorldMatrix;
		Vector3 min = new(float.MaxValue, float.MaxValue, float.MaxValue);
		Vector3 max = new(float.MinValue, float.MinValue, float.MinValue);
		for (int i = 0; i < verts.Length; i++) {
			Vector3 pt = toTarget.MultiplyPoint3x4(verts[i]);
			min = Vector3.Min(min, pt);
			max = Vector3.Max(max, pt);
		}
		Bounds result = new();
		result.SetMinMax(min, max);
		return result;
	}

	private static void StripExtraNonTriggerColliders(Thing target, BoxCollider keepPrimary) {
		foreach (Collider col in target.GetComponentsInChildren<Collider>(true)) {
			if (col == null || col.isTrigger || col == keepPrimary) {
				continue;
			}
			Object.DestroyImmediate(col);
		}
	}

	private static BoxCollider FindOrAddPrimaryBoxCollider(Thing target, bool addIfMissing) {
		BoxCollider rootCol = target.GetComponent<BoxCollider>();
		if (rootCol != null && !rootCol.isTrigger) {
			return rootCol;
		}
		foreach (BoxCollider candidate in target.GetComponentsInChildren<BoxCollider>(true)) {
			if (candidate != null && !candidate.isTrigger) {
				return candidate;
			}
		}
		return addIfMissing ? target.gameObject.AddComponent<BoxCollider>() : null;
	}

	private static void ApplyBoundsToBoxCollider(Transform targetSpace, BoxCollider col, Bounds combined) {
		if (col.transform == targetSpace) {
			col.center = combined.center;
			col.size = combined.size;
		} else if (col.transform.parent == targetSpace && col.GetComponent<MeshRenderer>() == null) {
			col.transform.localPosition = combined.center;
			col.transform.localRotation = Quaternion.identity;
			col.transform.localScale = Vector3.one;
			col.center = Vector3.zero;
			col.size = combined.size;
		} else {
			Bounds colBounds = TransformBounds(targetSpace, col.transform, combined);
			col.center = colBounds.center;
			col.size = colBounds.size;
		}
	}

	internal static bool TryFindChildByNames(Transform root, string[] names, out Transform matched) {
		matched = null;
		if (root == null || names == null || names.Length == 0) return false;
		foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) {
			if (t == root) continue;
			if (MatchesAnyName(t.name, names)) {
				matched = t;
				return true;
			}
		}
		return false;
	}

	private static bool MatchesAnyName(string candidate, string[] names) {
		for (int i = 0; i < names.Length; i++) {
			if (string.Equals(candidate, names[i], StringComparison.OrdinalIgnoreCase)) {
				return true;
			}
		}
		return false;
	}

	internal static MeshRenderer FindRendererByChildNames(Transform root, string[] names) {
		if (!TryFindChildByNames(root, names, out Transform tf)) {
			return null;
		}
		MeshRenderer direct = tf.GetComponent<MeshRenderer>();
		return direct != null ? direct : tf.GetComponentInChildren<MeshRenderer>(true);
	}

	internal static float MeasureSubmeshUvAspect(
		MeshRenderer renderer,
		int submeshIndex,
		float minAspect,
		float maxAspect,
		float defaultAspect
	) {
		Mesh mesh = ResolveReadableMesh(renderer, submeshIndex);
		if (mesh == null) return defaultAspect;

		var key = (mesh, submeshIndex);
		if (!SubmeshAspectCache.TryGetValue(key, out float rawAspect)) {
			rawAspect = ComputeRawSubmeshUvAspect(mesh, submeshIndex);
			SubmeshAspectCache[key] = rawAspect;
		}
		return float.IsNaN(rawAspect) ? defaultAspect : Mathf.Clamp(rawAspect, minAspect, maxAspect);
	}

	private static Mesh ResolveReadableMesh(MeshRenderer renderer, int submeshIndex) {
		if (renderer == null || submeshIndex < 0) return null;
		MeshFilter mf = renderer.GetComponent<MeshFilter>();
		Mesh mesh = mf != null ? mf.sharedMesh : null;
		return mesh != null && mesh.isReadable && submeshIndex < mesh.subMeshCount ? mesh : null;
	}

	private static float ComputeRawSubmeshUvAspect(Mesh mesh, int submeshIndex) {
		Vector3[] verts = mesh.vertices;
		Vector2[] uvs = mesh.uv;
		int[] tris = mesh.GetTriangles(submeshIndex);
		if (verts == null || uvs == null || uvs.Length != verts.Length || tris == null || tris.Length < 3) {
			return float.NaN;
		}

		AccumulateUvGradients(verts, uvs, tris, out double sumDu, out double sumDv, out double totalWeight);
		return totalWeight > 1e-7 && sumDv > 1e-7 ? (float)(sumDu / sumDv) : float.NaN;
	}

	private static void AccumulateUvGradients(
		Vector3[] verts,
		Vector2[] uvs,
		int[] tris,
		out double sumDu,
		out double sumDv,
		out double totalWeight
	) {
		sumDu = 0.0;
		sumDv = 0.0;
		totalWeight = 0.0;
		for (int i = 0; i + 2 < tris.Length; i += 3) {
			int i0 = tris[i];
			int i1 = tris[i + 1];
			int i2 = tris[i + 2];
			Vector3 dp1 = verts[i1] - verts[i0];
			Vector3 dp2 = verts[i2] - verts[i0];
			Vector2 duv1 = uvs[i1] - uvs[i0];
			Vector2 duv2 = uvs[i2] - uvs[i0];
			float det = duv1.x * duv2.y - duv2.x * duv1.y;
			float absDet = Mathf.Abs(det);
			if (absDet < 1e-7f) continue;

			float invDet = 1f / det;
			Vector3 dPdu = (dp1 * duv2.y - dp2 * duv1.y) * invDet;
			Vector3 dPdv = (dp2 * duv1.x - dp1 * duv2.x) * invDet;
			sumDu += dPdu.magnitude * absDet;
			sumDv += dPdv.magnitude * absDet;
			totalWeight += absDet;
		}
	}
}

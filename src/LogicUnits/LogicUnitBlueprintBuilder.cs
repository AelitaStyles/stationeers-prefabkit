// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using Assets.Scripts.Objects;
using Assets.Scripts.Objects.Electrical;
using Assets.Scripts.UI;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Stationeers.PrefabKit;

/// <summary>
/// Builds a matching placement construction ghost (<see cref="Thing.Blueprint"/> + <see cref="Wireframe"/>)
/// from the custom housing mesh, vector silkscreen, power switch, and mounted screw terminals.
/// </summary>
internal static class LogicUnitBlueprintBuilder {
	private static readonly List<Object> OwnedAssets = new();

	/// <summary>Disposes cloned blueprint prefabs and combined ghost meshes on <c>Prefab.Clear</c> or shutdown.</summary>
	internal static void Reset() {
		for (int i = 0; i < OwnedAssets.Count; i++) {
			if (OwnedAssets[i] != null) {
				Object.Destroy(OwnedAssets[i]);
			}
		}
		OwnedAssets.Clear();
	}

	/// <summary>
	/// Clones <paramref name="source"/>'s <see cref="Thing.Blueprint"/> and replaces its mesh and
	/// <see cref="Wireframe.WireframeEdges"/> with <paramref name="clone"/>'s custom housing, switch, and screws.
	/// </summary>
	internal static void Apply(
		LogicUnitBase clone,
		LogicUnitBase source,
		LogicUnitSpec spec,
		Mesh housingMesh,
		Vector2[] screwPositions,
		float screwFaceZ
	) {
		if (PrefabRegistryHelper.IsHeadless || clone == null || source == null || source.Blueprint == null || housingMesh == null) {
			return;
		}

		Mesh ghostMesh = BuildCombinedGhostMesh(clone, spec, housingMesh, screwPositions, screwFaceZ);
		List<Edge> edges = LogicUnitWireframeExtractor.ExtractFeatureEdges(ghostMesh);

		GameObject tempRoot = new($"{clone.PrefabName}_TempBpRoot");
		tempRoot.SetActive(false);
		GameObject bp;
		try {
			bp = Object.Instantiate(source.Blueprint, tempRoot.transform);
			bp.name = $"{clone.PrefabName}_Blueprint";
			bp.SetActive(source.Blueprint.activeSelf);

			ConfigureBlueprintComponents(bp, ghostMesh, edges);

			if (Prefab.PrefabsGameObject != null) {
				bp.transform.SetParent(Prefab.PrefabsGameObject.transform, false);
			} else {
				bp.transform.SetParent(null, false);
				Object.DontDestroyOnLoad(bp);
			}
		} finally {
			Object.DestroyImmediate(tempRoot);
		}

		clone.Blueprint = bp;

		OwnedAssets.Add(ghostMesh);
		OwnedAssets.Add(bp);
	}

	private static void ConfigureBlueprintComponents(GameObject bp, Mesh ghostMesh, List<Edge> edges) {
		MeshFilter directMf = bp.GetComponent<MeshFilter>();
		MeshFilter mf = directMf != null ? directMf : bp.GetComponentInChildren<MeshFilter>(true);
		MeshRenderer directMr = bp.GetComponent<MeshRenderer>();
		MeshRenderer mr = directMr != null ? directMr : bp.GetComponentInChildren<MeshRenderer>(true);
		if (mf != null) {
			mf.sharedMesh = ghostMesh;
		}

		Wireframe wf = bp.GetComponent<Wireframe>();
		if (wf != null) {
			wf.BlueprintTransform = bp.transform;
			wf.BlueprintMeshFilter = mf;
			wf.BlueprintRenderer = mr;
			wf.BlueprintBounds = new Bounds(Vector3.zero, ghostMesh.bounds.size);
			wf.WireframeEdges = edges;
		}
	}

	private static Mesh BuildCombinedGhostMesh(
		LogicUnitBase clone,
		LogicUnitSpec spec,
		Mesh housingMesh,
		Vector2[] screwPositions,
		float screwFaceZ
	) {
		List<Vector3> verts = new(housingMesh.vertexCount + 1024);
		List<int> tris = new(4096);

		AppendUnityMesh(verts, tris, housingMesh, Matrix4x4.identity);

		LogicChipPartsBundle parts = LogicUnitHousingMeshBuilder.GetOrLoadParts();
		if (parts?.Switch != null) {
			Transform swTf = clone.transform.Find("OnOffNoShadow");
			Matrix4x4 swMtx = swTf != null
				? Matrix4x4.TRS(swTf.localPosition, swTf.localRotation, swTf.localScale)
				: Matrix4x4.TRS(new Vector3(0.1367f, 0.1473f, 0.0952f), Quaternion.Euler(90f, 0f, 0f), Vector3.one);
			AppendPartMesh(verts, tris, parts.Switch, swMtx);
		}

		if (parts?.Screw != null && spec?.Screws != null && screwPositions != null) {
			AppendAllScrews(verts, tris, parts.Screw, spec.Screws, screwPositions, screwFaceZ);
		}

		Mesh combined = new() {
			name = $"{clone.PrefabName}_BlueprintMesh"
		};
		combined.SetVertices(verts);
		combined.SetTriangles(tris, 0);
		combined.RecalculateNormals();
		combined.RecalculateBounds();
		return combined;
	}

	private static void AppendAllScrews(
		List<Vector3> verts,
		List<int> tris,
		LogicPartMeshData screwPart,
		IReadOnlyList<LogicScrewSpec> screws,
		Vector2[] screwPositions,
		float screwFaceZ
	) {
		float defaultScale = LogicUnitFaceLayout.RecommendedScrewScale(screws.Count);
		int count = Math.Min(screws.Count, screwPositions.Length);
		for (int i = 0; i < count; i++) {
			float scale = screws[i].ScrewScale > 0f ? screws[i].ScrewScale : defaultScale;
			Vector2 p = screwPositions[i];
			Matrix4x4 mtx = Matrix4x4.TRS(new Vector3(p.x, p.y, screwFaceZ), Quaternion.identity, Vector3.one * scale);
			AppendPartMesh(verts, tris, screwPart, mtx);
		}
	}

	private static void AppendUnityMesh(List<Vector3> destVerts, List<int> destTris, Mesh src, Matrix4x4 mtx) {
		int baseIdx = destVerts.Count;
		Vector3[] srcVerts = src.vertices;
		for (int i = 0; i < srcVerts.Length; i++) {
			destVerts.Add(mtx.MultiplyPoint3x4(srcVerts[i]));
		}
		for (int s = 0; s < src.subMeshCount; s++) {
			int[] subTris = src.GetTriangles(s);
			for (int i = 0; i < subTris.Length; i++) {
				destTris.Add(baseIdx + subTris[i]);
			}
		}
	}

	private static void AppendPartMesh(List<Vector3> destVerts, List<int> destTris, LogicPartMeshData part, Matrix4x4 mtx) {
		int baseIdx = destVerts.Count;
		for (int i = 0; i < part.Positions.Length; i++) {
			destVerts.Add(mtx.MultiplyPoint3x4(part.Positions[i]));
		}
		for (int i = 0; i < part.Sub0Triangles.Length; i++) {
			destTris.Add(baseIdx + part.Sub0Triangles[i]);
		}
	}
}

/// <summary>
/// Linear-time feature-edge extractor producing non-coplanar crease and boundary <see cref="Edge"/>s
/// for Stationeers <see cref="Wireframe"/> construction ghosts.
/// </summary>
internal static class LogicUnitWireframeExtractor {
	private const float MinEdgeLengthSqr = 0.0022f * 0.0022f;
	private const float CoplanarDotThreshold = 0.992f;
	private const float VertexQuantiseScale = 10000f;

	/// <summary>Quantised integer 3D vertex coordinate for welding coincident blueprint edges.</summary>
	private readonly struct QuantVert : IEquatable<QuantVert> {
		private readonly int _x;
		private readonly int _y;
		private readonly int _z;

		/// <summary>Quantises <paramref name="v"/> onto the blueprint welding grid.</summary>
		public QuantVert(Vector3 v) {
			_x = Mathf.RoundToInt(v.x * VertexQuantiseScale);
			_y = Mathf.RoundToInt(v.y * VertexQuantiseScale);
			_z = Mathf.RoundToInt(v.z * VertexQuantiseScale);
		}

		/// <summary>Returns <c>true</c> if this vertex sorts lexicographically before <paramref name="other"/>.</summary>
		public bool LessThan(QuantVert other) {
			if (_x != other._x) return _x < other._x;
			if (_y != other._y) return _y < other._y;
			return _z < other._z;
		}

		/// <inheritdoc />
		public bool Equals(QuantVert other) => _x == other._x && _y == other._y && _z == other._z;

		/// <inheritdoc />
		public override bool Equals(object obj) => obj is QuantVert other && Equals(other);

		/// <inheritdoc />
		public override int GetHashCode() => unchecked((( _x * 397) ^ _y) * 397 ^ _z);
	}

	/// <summary>Order-independent key identifying an undirected mesh edge between two quantised vertices.</summary>
	private readonly struct EdgeKey : IEquatable<EdgeKey> {
		private readonly QuantVert _a;
		private readonly QuantVert _b;

		/// <summary>Creates a canonical undirected edge key ordered from smaller to larger vertex.</summary>
		public EdgeKey(QuantVert u, QuantVert v) {
			if (u.LessThan(v)) {
				_a = u;
				_b = v;
			} else {
				_a = v;
				_b = u;
			}
		}

		/// <inheritdoc />
		public bool Equals(EdgeKey other) => _a.Equals(other._a) && _b.Equals(other._b);

		/// <inheritdoc />
		public override bool Equals(object obj) => obj is EdgeKey other && Equals(other);

		/// <inheritdoc />
		public override int GetHashCode() => unchecked((_a.GetHashCode() * 397) ^ _b.GetHashCode());
	}

	/// <summary>Tracks adjacent triangle count and dihedral crease detection for a mesh edge.</summary>
	private struct EdgeAccumulator {
		public Vector3 P1;
		public Vector3 P2;
		public Vector3 FirstNormal;
		public int Count;
		public bool HasCrease;
	}

	internal static List<Edge> ExtractFeatureEdges(Mesh mesh) {
		Vector3[] verts = mesh.vertices;
		int[] tris = mesh.triangles;
		var map = new Dictionary<EdgeKey, EdgeAccumulator>(tris.Length);

		for (int i = 0; i + 2 < tris.Length; i += 3) {
			Vector3 a = verts[tris[i]];
			Vector3 b = verts[tris[i + 1]];
			Vector3 c = verts[tris[i + 2]];
			Vector3 cross = Vector3.Cross(b - a, c - a);
			float mag = cross.magnitude;
			if (mag < 1e-9f) {
				continue;
			}
			Vector3 nrm = cross / mag;
			AccumulateEdge(map, a, b, nrm);
			AccumulateEdge(map, b, c, nrm);
			AccumulateEdge(map, c, a, nrm);
		}

		List<Edge> result = new(map.Count / 2);
		foreach (EdgeAccumulator acc in map.Values) {
			if (acc.Count == 1 || acc.HasCrease) {
				result.Add(new Edge { Point1 = acc.P1, Point2 = acc.P2 });
			}
		}
		return result;
	}

	private static void AccumulateEdge(Dictionary<EdgeKey, EdgeAccumulator> map, Vector3 p1, Vector3 p2, Vector3 normal) {
		if ((p2 - p1).sqrMagnitude < MinEdgeLengthSqr) {
			return;
		}
		QuantVert q1 = new(p1);
		QuantVert q2 = new(p2);
		if (q1.Equals(q2)) {
			return;
		}

		EdgeKey key = new(q1, q2);
		if (!map.TryGetValue(key, out EdgeAccumulator acc)) {
			map[key] = new EdgeAccumulator {
				P1 = p1,
				P2 = p2,
				FirstNormal = normal,
				Count = 1,
				HasCrease = false
			};
			return;
		}

		acc.Count++;
		if (!acc.HasCrease && Vector3.Dot(acc.FirstNormal, normal) < CoplanarDotThreshold) {
			acc.HasCrease = true;
		}
		map[key] = acc;
	}
}

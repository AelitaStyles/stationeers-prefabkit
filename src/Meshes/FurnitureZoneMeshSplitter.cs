// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Stationeers.PrefabKit;

/// <summary>
/// Cached output of <see cref="FurnitureZoneMeshSplitter"/> describing a zone-split furniture mesh
/// and the <see cref="FurnitureZoneRole"/> of each resulting submesh.
/// </summary>
public sealed class SplitFurnitureMesh {
	/// <summary>Owned split mesh instance.</summary>
	public Mesh Mesh { get; }

	/// <summary>Maps each output submesh index back to its source submesh index.</summary>
	public IReadOnlyList<int> SourceSubmesh { get; }

	/// <summary>Role assigned to each output submesh.</summary>
	public IReadOnlyList<FurnitureZoneRole> Roles { get; }

	/// <summary>Initialises a split furniture mesh descriptor.</summary>
	public SplitFurnitureMesh(Mesh mesh, int[] sourceSubmesh, FurnitureZoneRole[] roles) {
		Mesh = mesh;
		SourceSubmesh = Array.AsReadOnly(sourceSubmesh);
		Roles = Array.AsReadOnly(roles);
	}
}

/// <summary>
/// Splits readable furniture meshes into independent Primary (cushions/tabletop), Secondary (frame/base),
/// and optional WoodTop/Preserved submeshes, remapping neutral-palette UVs into the paintable swatch half
/// when secondary paint is active and projecting seamless local-space wood UVs when wood is active.
/// </summary>
public static class FurnitureZoneMeshSplitter {
	private readonly struct CacheKey : IEquatable<CacheKey> {
		public readonly int MeshId;
		public readonly int SplitSubmeshMask;
		public readonly FurnitureZoneSplitMode Mode;
		public readonly bool RemapSecondaryToSwatch;
		public readonly bool ProjectWoodUvs;
		public readonly bool ProjectSecondaryWoodUvs;

		public CacheKey(
			int meshId,
			int splitSubmeshMask,
			FurnitureZoneSplitMode mode,
			bool remapSecondaryToSwatch,
			bool projectWoodUvs,
			bool projectSecondaryWoodUvs
		) {
			MeshId = meshId;
			SplitSubmeshMask = splitSubmeshMask;
			Mode = mode;
			RemapSecondaryToSwatch = remapSecondaryToSwatch;
			ProjectWoodUvs = projectWoodUvs;
			ProjectSecondaryWoodUvs = projectSecondaryWoodUvs;
		}

		public bool Equals(CacheKey other) =>
			MeshId == other.MeshId
			&& SplitSubmeshMask == other.SplitSubmeshMask
			&& Mode == other.Mode
			&& RemapSecondaryToSwatch == other.RemapSecondaryToSwatch
			&& ProjectWoodUvs == other.ProjectWoodUvs
			&& ProjectSecondaryWoodUvs == other.ProjectSecondaryWoodUvs;

		public override bool Equals(object obj) => obj is CacheKey other && Equals(other);

		public override int GetHashCode() {
			unchecked {
				int hash = MeshId;
				hash = (hash * 397) ^ SplitSubmeshMask;
				hash = (hash * 397) ^ (int)Mode;
				hash = (hash * 397) ^ (RemapSecondaryToSwatch ? 1 : 0);
				hash = (hash * 397) ^ (ProjectWoodUvs ? 1 : 0);
				return (hash * 397) ^ (ProjectSecondaryWoodUvs ? 1 : 0);
			}
		}
	}

	private static readonly Dictionary<CacheKey, SplitFurnitureMesh> Cache = new();

	static FurnitureZoneMeshSplitter() {
		PrefabResetRegistry.Register(Reset);
	}

	/// <summary>Destroys all cached zone-split furniture meshes on <c>Prefab.Clear</c> or shutdown.</summary>
	public static void Reset() {
		foreach (SplitFurnitureMesh entry in Cache.Values) {
			Mesh mesh = entry?.Mesh;
			PrefabCacheCleanup.DestroyAndNull(ref mesh);
		}
		Cache.Clear();
	}

	/// <summary>
	/// Returns a cached zone-split mesh for <paramref name="source"/> where submeshes in
	/// <paramref name="splitSubmeshMask"/> are partitioned according to <paramref name="mode"/>.
	/// </summary>
	public static SplitFurnitureMesh GetOrCreate(
		Mesh source,
		int splitSubmeshMask,
		FurnitureZoneSplitMode mode,
		bool remapSecondaryToSwatch,
		bool projectWoodUvs,
		float woodTileMeters = FurnitureZoneUvLogic.DefaultWoodTileMeters,
		bool projectSecondaryWoodUvs = false
	) {
		if (PrefabRegistryHelper.IsHeadless || source == null || !source.isReadable || splitSubmeshMask == 0) {
			return null;
		}

		var key = new CacheKey(
			source.GetInstanceID(),
			splitSubmeshMask,
			mode,
			remapSecondaryToSwatch,
			projectWoodUvs,
			projectSecondaryWoodUvs
		);
		if (Cache.TryGetValue(key, out SplitFurnitureMesh cached) && cached != null && cached.Mesh != null) {
			return cached;
		}

		SplitFurnitureMesh built = BuildSplitMesh(
			source,
			splitSubmeshMask,
			mode,
			remapSecondaryToSwatch,
			projectWoodUvs,
			projectSecondaryWoodUvs,
			woodTileMeters
		);
		if (built != null) {
			Cache[key] = built;
		}
		return built;
	}

	private static SplitFurnitureMesh BuildSplitMesh(
		Mesh source,
		int splitSubmeshMask,
		FurnitureZoneSplitMode mode,
		bool remapSecondaryToSwatch,
		bool projectWoodUvs,
		bool projectSecondaryWoodUvs,
		float woodTileMeters
	) {
		var builder = new ZoneMeshBuilder(source, woodTileMeters);
		int subCount = source.subMeshCount;
		var submeshTris = new List<List<int>>();
		var sourceMap = new List<int>();
		var roles = new List<FurnitureZoneRole>();

		for (int sm = 0; sm < subCount; sm++) {
			int[] tris = source.GetTriangles(sm);
			if ((splitSubmeshMask & (1 << sm)) == 0) {
				ZoneMeshBuilder.AddPassthroughSubmesh(sm, tris, submeshTris, sourceMap, roles);
				continue;
			}

			builder.SplitSubmesh(
				sm,
				tris,
				mode,
				remapSecondaryToSwatch,
				projectWoodUvs,
				projectSecondaryWoodUvs,
				submeshTris,
				sourceMap,
				roles
			);
		}

		Mesh mesh = builder.ToMesh(source.name + "_ZoneSplit", submeshTris);
		return new SplitFurnitureMesh(mesh, sourceMap.ToArray(), roles.ToArray());
	}

	private sealed class ZoneMeshBuilder {
		private readonly Vector3[] _srcVerts;
		private readonly Vector3[] _srcNormals;
		private readonly Vector4[] _srcTangents;
		private readonly Vector2[] _srcUv0;
		private readonly bool _hasNormals;
		private readonly bool _hasTangents;
		private readonly bool _hasUv0;
		private readonly float _woodTileMeters;

		private readonly List<Vector3> _verts;
		private readonly List<Vector3> _normals;
		private readonly List<Vector4> _tangents;
		private readonly List<Vector2> _uv0;

		public ZoneMeshBuilder(Mesh source, float woodTileMeters) {
			_srcVerts = source.vertices;
			_srcNormals = source.normals;
			_srcTangents = source.tangents;
			_srcUv0 = source.uv;
			_woodTileMeters = woodTileMeters;

			_hasNormals = _srcNormals != null && _srcNormals.Length == _srcVerts.Length;
			_hasTangents = _srcTangents != null && _srcTangents.Length == _srcVerts.Length;
			_hasUv0 = _srcUv0 != null && _srcUv0.Length == _srcVerts.Length;

			_verts = new List<Vector3>(_srcVerts);
			_normals = _hasNormals ? new List<Vector3>(_srcNormals) : null;
			_tangents = _hasTangents ? new List<Vector4>(_srcTangents) : null;
			_uv0 = _hasUv0 ? new List<Vector2>(_srcUv0) : new List<Vector2>(new Vector2[_srcVerts.Length]);
		}

		public static void AddPassthroughSubmesh(
			int sourceSubmesh,
			int[] tris,
			List<List<int>> outTris,
			List<int> outSource,
			List<FurnitureZoneRole> outRoles
		) {
			outTris.Add(new List<int>(tris));
			outSource.Add(sourceSubmesh);
			outRoles.Add(FurnitureZoneRole.Preserved);
		}

		public void SplitSubmesh(
			int sourceSubmesh,
			int[] tris,
			FurnitureZoneSplitMode mode,
			bool remapSecondaryToSwatch,
			bool projectWoodUvs,
			bool projectSecondaryWoodUvs,
			List<List<int>> outTris,
			List<int> outSource,
			List<FurnitureZoneRole> outRoles
		) {
			var primaryTris = new List<int>();
			var secondaryTris = new List<int>();
			var woodTopTris = new List<int>();
			var preservedTris = new List<int>();

			byte maxNeutralLum = PartitionTriangles(tris, mode, primaryTris, secondaryTris, woodTopTris, preservedTris);

			// Duplicate vertices whenever a submesh alters UVs so adjacent zones sharing border vertices stay crisp.
			if (primaryTris.Count > 0) {
				bool projectPrimaryAsWood = projectWoodUvs && mode != FurnitureZoneSplitMode.RectangularTableWood;
				List<int> finalPrimary = projectPrimaryAsWood
					? DuplicateWithWoodUvs(primaryTris)
					: primaryTris;
				AppendBucket(finalPrimary, sourceSubmesh, FurnitureZoneRole.Primary, outTris, outSource, outRoles);
			}

			if (secondaryTris.Count > 0) {
				List<int> finalSecondary = secondaryTris;
				if (projectSecondaryWoodUvs) {
					finalSecondary = DuplicateWithWoodUvs(secondaryTris);
				} else if (remapSecondaryToSwatch) {
					finalSecondary = DuplicateWithRemappedSwatchUvs(secondaryTris, maxNeutralLum);
				}
				AppendBucket(finalSecondary, sourceSubmesh, FurnitureZoneRole.Secondary, outTris, outSource, outRoles);
			}

			if (woodTopTris.Count > 0) {
				List<int> finalWood = projectWoodUvs
					? DuplicateWithWoodUvs(woodTopTris)
					: woodTopTris;
				AppendBucket(finalWood, sourceSubmesh, FurnitureZoneRole.WoodTop, outTris, outSource, outRoles);
			}

			if (preservedTris.Count > 0) {
				AppendBucket(preservedTris, sourceSubmesh, FurnitureZoneRole.Preserved, outTris, outSource, outRoles);
			}
		}

		private byte PartitionTriangles(
			int[] tris,
			FurnitureZoneSplitMode mode,
			List<int> primaryTris,
			List<int> secondaryTris,
			List<int> woodTopTris,
			List<int> preservedTris
		) {
			byte maxNeutralLum = 0;
			for (int i = 0; i + 2 < tris.Length; i += 3) {
				int i0 = tris[i];
				int i1 = tris[i + 1];
				int i2 = tris[i + 2];

				float minY = Math.Min(_srcVerts[i0].y, Math.Min(_srcVerts[i1].y, _srcVerts[i2].y));
				float maxY = Math.Max(_srcVerts[i0].y, Math.Max(_srcVerts[i1].y, _srcVerts[i2].y));
				float cu = _hasUv0 ? (_srcUv0[i0].x + _srcUv0[i1].x + _srcUv0[i2].x) / 3f : 0f;
				float cv = _hasUv0 ? (_srcUv0[i0].y + _srcUv0[i1].y + _srcUv0[i2].y) / 3f : 0f;

				FurnitureZoneRole role = FurnitureZoneUvLogic.ClassifyTriangle(mode, cu, cv, minY, maxY);
				List<int> target = SelectBucket(role, primaryTris, secondaryTris, woodTopTris, preservedTris);
				target.Add(i0);
				target.Add(i1);
				target.Add(i2);

				if (role == FurnitureZoneRole.Secondary && _hasUv0 && !FurnitureZoneUvLogic.IsPaintableSwatchV(cv)) {
					byte lum = FurnitureZoneUvLogic.SampleNeutralLuminance(cu, cv);
					if (lum > maxNeutralLum) {
						maxNeutralLum = lum;
					}
				}
			}
			return maxNeutralLum;
		}

		private static List<int> SelectBucket(
			FurnitureZoneRole role,
			List<int> primary,
			List<int> secondary,
			List<int> woodTop,
			List<int> preserved
		) => role switch {
			FurnitureZoneRole.Primary => primary,
			FurnitureZoneRole.Secondary => secondary,
			FurnitureZoneRole.WoodTop => woodTop,
			_ => preserved
		};

		private List<int> DuplicateWithRemappedSwatchUvs(List<int> tris, byte maxNeutralLum) {
			var cache = new Dictionary<(int, float, float), int>(tris.Count / 2);
			var remapped = new List<int>(tris.Count);
			for (int i = 0; i + 2 < tris.Count; i += 3) {
				int i0 = tris[i];
				int i1 = tris[i + 1];
				int i2 = tris[i + 2];

				float cu = _hasUv0 ? (_srcUv0[i0].x + _srcUv0[i1].x + _srcUv0[i2].x) / 3f : 0f;
				float cv = _hasUv0 ? (_srcUv0[i0].y + _srcUv0[i1].y + _srcUv0[i2].y) / 3f : 0f;
				bool alreadyPaintable = _hasUv0 && FurnitureZoneUvLogic.IsPaintableSwatchV(cv);

				if (alreadyPaintable) {
					remapped.Add(i0);
					remapped.Add(i1);
					remapped.Add(i2);
					continue;
				}

				byte lum = FurnitureZoneUvLogic.SampleNeutralLuminance(cu, cv);
				FurnitureZoneUvLogic.MapNeutralLuminanceToSwatchUv(lum, maxNeutralLum, out float outU, out float outV);
				remapped.Add(GetOrCloneSwatchVertex(cache, i0, outU, outV));
				remapped.Add(GetOrCloneSwatchVertex(cache, i1, outU, outV));
				remapped.Add(GetOrCloneSwatchVertex(cache, i2, outU, outV));
			}
			return remapped;
		}

		private int GetOrCloneSwatchVertex(Dictionary<(int, float, float), int> cache, int srcIdx, float u, float v) {
			var key = (srcIdx, u, v);
			if (cache.TryGetValue(key, out int existing)) {
				return existing;
			}
			int cloned = CloneVertexWithUv(srcIdx, new Vector2(u, v));
			cache[key] = cloned;
			return cloned;
		}

		private List<int> DuplicateWithWoodUvs(List<int> tris) {
			var indexMap = new Dictionary<int, int>(tris.Count / 2);
			var remapped = new List<int>(tris.Count);
			for (int i = 0; i < tris.Count; i++) {
				int srcIdx = tris[i];
				if (!indexMap.TryGetValue(srcIdx, out int clonedIdx)) {
					Vector3 pos = _srcVerts[srcIdx];
					Vector3 norm = _hasNormals ? _srcNormals[srcIdx] : Vector3.up;
					FurnitureZoneUvLogic.ProjectLocalBoxWoodUv(
						pos.x, pos.y, pos.z,
						norm.x, norm.y, norm.z,
						_woodTileMeters,
						out float u, out float v
					);
					clonedIdx = CloneVertexWithUv(srcIdx, new Vector2(u, v));
					indexMap[srcIdx] = clonedIdx;
				}
				remapped.Add(clonedIdx);
			}
			return remapped;
		}

		private int CloneVertexWithUv(int srcIdx, Vector2 uv) {
			int nextIdx = _verts.Count;
			_verts.Add(_srcVerts[srcIdx]);
			if (_hasNormals) {
				_normals.Add(_srcNormals[srcIdx]);
			}
			if (_hasTangents) {
				_tangents.Add(_srcTangents[srcIdx]);
			}
			_uv0.Add(uv);
			return nextIdx;
		}

		private static void AppendBucket(
			List<int> bucket,
			int sourceSubmesh,
			FurnitureZoneRole role,
			List<List<int>> outTris,
			List<int> outSource,
			List<FurnitureZoneRole> outRoles
		) {
			outTris.Add(bucket);
			outSource.Add(sourceSubmesh);
			outRoles.Add(role);
		}

		public Mesh ToMesh(string meshName, List<List<int>> submeshes) {
			var mesh = new Mesh {
				name = meshName,
				hideFlags = HideFlags.HideAndDontSave,
				indexFormat = _verts.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16
			};

			mesh.SetVertices(_verts);
			if (_hasNormals) {
				mesh.SetNormals(_normals);
			}
			if (_hasTangents) {
				mesh.SetTangents(_tangents);
			}
			mesh.SetUVs(0, _uv0);

			mesh.subMeshCount = submeshes.Count;
			for (int i = 0; i < submeshes.Count; i++) {
				mesh.SetTriangles(submeshes[i], i, calculateBounds: false);
			}

			mesh.RecalculateBounds();
			return mesh;
		}
	}
}

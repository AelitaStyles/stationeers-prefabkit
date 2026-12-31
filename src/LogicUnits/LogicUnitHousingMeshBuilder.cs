// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using Assets.Scripts.Objects.Electrical;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Stationeers.PrefabKit;

/// <summary>Decoded CPU-readable mesh part from <c>LogicChipParts.bin.gz</c>.</summary>
internal sealed class LogicPartMeshData {
	public Vector3[] Positions;
	public Vector3[] Normals;
	public Vector2[] Uvs;
	public int[] Sub0Triangles;
	public int[] Sub1Triangles;
}

/// <summary>Bundle of decoded CPU-readable logic unit housing, screw, and switch parts.</summary>
internal sealed class LogicChipPartsBundle {
	public LogicPartMeshData SplitHousing;
	public LogicPartMeshData JoinedHousing;
	public LogicPartMeshData DirectionalHousing;
	public LogicPartMeshData Screw;
	public LogicPartMeshData Switch;
}

/// <summary>
/// Replaces a cloned <see cref="LogicUnitBase"/>'s housing mesh with a port-matched vanilla IC package mesh
/// (Split 2-port or Joined 1-port) and appends true 3D vector silkscreen triangles into Submesh 1 (<c>spaceships_dif</c>).
/// </summary>
internal static class LogicUnitHousingMeshBuilder {
	private const string ResourceName = "Stationeers.PrefabKit.Assets.LogicChipParts.bin.gz";

	private static LogicChipPartsBundle _cachedParts;
	private static readonly List<Mesh> OwnedMeshes = new();

	/// <summary>Destroys generated faceplate meshes on <c>Prefab.Clear</c> or shutdown.</summary>
	internal static void Reset() => PrefabCacheCleanup.DestroyAndClear(OwnedMeshes);

	/// <summary>Returns the cached CPU-readable logic chip parts bundle (loading from embedded resources on first access).</summary>
	internal static LogicChipPartsBundle GetOrLoadParts() {
		if (_cachedParts != null) {
			return _cachedParts;
		}

		using Stream rawStream = typeof(LogicUnitHousingMeshBuilder).Assembly.GetManifestResourceStream(ResourceName);
		if (rawStream == null) {
			return null;
		}

		using GZipStream gz = new(rawStream, CompressionMode.Decompress);
		using MemoryStream ms = new();
		gz.CopyTo(ms);
		ms.Position = 0;

		using BinaryReader reader = new(ms);
		if (reader.ReadByte() != 'S' || reader.ReadByte() != 'L' || reader.ReadByte() != 'P' || reader.ReadByte() != '3') {
			return null;
		}

		_cachedParts = new LogicChipPartsBundle {
			SplitHousing = ReadPart(reader),
			JoinedHousing = ReadPart(reader),
			DirectionalHousing = ReadPart(reader),
			Screw = ReadPart(reader),
			Switch = ReadPart(reader)
		};
		return _cachedParts;
	}

	/// <summary>
	/// Builds and assigns a custom housing <see cref="Mesh"/> combining the port-matched vanilla IC package
	/// with 3D vector silkscreen polygons for <paramref name="spec"/>.
	/// </summary>
	internal static Mesh ApplyFaceplateMesh(LogicUnitBase clone, LogicUnitSpec spec, Vector2[] screwPositions) {
		if (PrefabRegistryHelper.IsHeadless || clone == null || spec == null) {
			return null;
		}

		MeshFilter mf = clone.GetComponent<MeshFilter>();
		if (mf == null) {
			return null;
		}

		LogicChipPartsBundle parts = GetOrLoadParts();
		LogicPartMeshData baseData = ResolveHousingPart(parts, clone, spec.ConnectionMode);
		if (baseData == null) {
			return null;
		}

		Mesh built = LogicUnitSilkscreenBuilder.BuildHousingMesh(baseData, spec, screwPositions);
		OwnedMeshes.Add(built);
		mf.sharedMesh = built;
		return built;
	}

	private static LogicPartMeshData ResolveHousingPart(
		LogicChipPartsBundle parts,
		LogicUnitBase clone,
		LogicConnectionMode mode
	) {
		if (parts == null) {
			return null;
		}
		return mode switch {
			LogicConnectionMode.JoinedPowerAndData => parts.JoinedHousing,
			LogicConnectionMode.DirectionalData => parts.DirectionalHousing,
			LogicConnectionMode.PreserveSource => InferPreservedHousingPart(parts, clone),
			_ => parts.SplitHousing
		};
	}

	private static LogicPartMeshData InferPreservedHousingPart(LogicChipPartsBundle parts, LogicUnitBase clone) {
		if (clone.OpenEnds == null) {
			return parts.DirectionalHousing;
		}
		int dataCount = 0;
		bool hasJoined = false;
		for (int i = 0; i < clone.OpenEnds.Count; i++) {
			Assets.Scripts.Objects.NetworkType t = clone.OpenEnds[i].ConnectionType;
			if (t == Assets.Scripts.Objects.NetworkType.PowerAndData) {
				hasJoined = true;
			} else if ((t & Assets.Scripts.Objects.NetworkType.Data) != 0) {
				dataCount++;
			}
		}
		if (dataCount >= 2) {
			return parts.DirectionalHousing;
		}
		return hasJoined ? parts.JoinedHousing : parts.SplitHousing;
	}

	private static LogicPartMeshData ReadPart(BinaryReader reader) {
		int vertCount = reader.ReadUInt16();
		int sub0Tris = reader.ReadUInt16();
		int sub1Tris = reader.ReadUInt16();

		LogicPartMeshData data = new() {
			Positions = new Vector3[vertCount],
			Normals = new Vector3[vertCount],
			Uvs = new Vector2[vertCount],
			Sub0Triangles = new int[sub0Tris * 3],
			Sub1Triangles = new int[sub1Tris * 3]
		};

		for (int i = 0; i < vertCount; i++) {
			data.Positions[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
			data.Normals[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
			data.Uvs[i] = new Vector2(reader.ReadSingle(), reader.ReadSingle());
		}
		for (int i = 0; i < data.Sub0Triangles.Length; i++) {
			data.Sub0Triangles[i] = reader.ReadUInt16();
		}
		for (int i = 0; i < data.Sub1Triangles.Length; i++) {
			data.Sub1Triangles[i] = reader.ReadUInt16();
		}
		return data;
	}
}

internal static class LogicUnitSilkscreenBuilder {
	private const float SilkscreenZ = 0.09631f;
	private const float MaxTitleCellSize = 0.0084f;
	private const float DefaultLabelCellSize = 0.0035f;
	private static readonly Vector2 SilkscreenUv = new(0.688f, 0.445f);

	internal static Mesh BuildHousingMesh(LogicPartMeshData baseData, LogicUnitSpec spec, Vector2[] screwPositions) {
		List<Vector3> silkVerts = new(512);
		AppendTitleTriangles(silkVerts, spec, screwPositions);
		AppendScrewLabelTriangles(silkVerts, spec, screwPositions);
		return CombineMesh(baseData, silkVerts, spec.PrefabName);
	}

	private static void AppendTitleTriangles(List<Vector3> dest, LogicUnitSpec spec, Vector2[] screwPositions) {
		if (string.IsNullOrEmpty(spec.FaceplateTitle)) {
			return;
		}

		Vector2 titlePos = spec.TitlePosition ?? new Vector2(0f, 0.004f);
		float maxUnits = LogicUnitVectorFont.MeasureMaxLineUnits(spec.FaceplateTitle);
		if (maxUnits <= 0f) {
			return;
		}

		float availableWidth = ComputeAvailableCentreWidth(spec, screwPositions);
		float fittedCell = Mathf.Min(MaxTitleCellSize, availableWidth / maxUnits);
		LogicUnitVectorFont.AppendText(dest, spec.FaceplateTitle, titlePos, fittedCell, SilkscreenZ, LogicUnitVectorFont.VerticalAlign.Middle);
	}

	private static float ComputeAvailableCentreWidth(LogicUnitSpec spec, Vector2[] screwPositions) {
		float halfSpan = 0.162f;
		if (screwPositions == null || spec.Screws == null) {
			return halfSpan * 2f;
		}

		float defaultScale = LogicUnitFaceLayout.RecommendedScrewScale(spec.Screws.Count);
		int count = Math.Min(spec.Screws.Count, screwPositions.Length);
		for (int i = 0; i < count; i++) {
			Vector2 p = screwPositions[i];
			if (Mathf.Abs(p.y) > 0.065f) {
				continue;
			}
			float scale = spec.Screws[i].ScrewScale > 0f ? spec.Screws[i].ScrewScale : defaultScale;
			float innerEdge = Mathf.Abs(p.x) - (0.045f * scale + 0.014f);
			if (innerEdge > 0.04f && innerEdge < halfSpan) {
				halfSpan = innerEdge;
			}
		}
		return halfSpan * 2f;
	}

	private static void AppendScrewLabelTriangles(List<Vector3> dest, LogicUnitSpec spec, Vector2[] screwPositions) {
		IReadOnlyList<LogicScrewSpec> screws = spec.Screws;
		if (screws == null || screwPositions == null) {
			return;
		}

		float defaultScale = LogicUnitFaceLayout.RecommendedScrewScale(screws.Count);
		int count = Math.Min(screws.Count, screwPositions.Length);
		for (int i = 0; i < count; i++) {
			string label = screws[i].Label;
			if (string.IsNullOrEmpty(label)) {
				continue;
			}
			Vector2 pos = screwPositions[i];
			float scale = screws[i].ScrewScale > 0f ? screws[i].ScrewScale : defaultScale;
			bool isBottom = pos.y < -0.08f;
			float offset = 0.040f * scale + 0.008f;
			Vector2 anchor = new(pos.x, isBottom ? pos.y + offset : pos.y - offset);
			var align = isBottom ? LogicUnitVectorFont.VerticalAlign.Bottom : LogicUnitVectorFont.VerticalAlign.Top;
			LogicUnitVectorFont.AppendText(dest, label, anchor, DefaultLabelCellSize, SilkscreenZ, align);
		}
	}

	private static Mesh CombineMesh(LogicPartMeshData baseData, List<Vector3> silkVerts, string prefabName) {
		int baseVertCount = baseData.Positions.Length;
		int silkCount = silkVerts.Count;
		int totalVerts = baseVertCount + silkCount;

		Vector3[] positions = new Vector3[totalVerts];
		Vector3[] normals = new Vector3[totalVerts];
		Vector2[] uvs = new Vector2[totalVerts];

		Array.Copy(baseData.Positions, positions, baseVertCount);
		Array.Copy(baseData.Normals, normals, baseVertCount);
		Array.Copy(baseData.Uvs, uvs, baseVertCount);

		for (int i = 0; i < silkCount; i++) {
			int dst = baseVertCount + i;
			positions[dst] = silkVerts[i];
			normals[dst] = Vector3.forward;
			uvs[dst] = SilkscreenUv;
		}

		int baseSub1Len = baseData.Sub1Triangles.Length;
		int[] sub1 = new int[baseSub1Len + silkCount];
		Array.Copy(baseData.Sub1Triangles, sub1, baseSub1Len);
		for (int i = 0; i < silkCount; i++) {
			sub1[baseSub1Len + i] = baseVertCount + i;
		}

		Mesh mesh = new() {
			name = $"{prefabName}_HousingMesh",
			hideFlags = HideFlags.HideAndDontSave
		};
		mesh.vertices = positions;
		mesh.normals = normals;
		mesh.uv = uvs;
		mesh.subMeshCount = 2;
		mesh.SetTriangles(baseData.Sub0Triangles, 0);
		mesh.SetTriangles(sub1, 1);
		mesh.RecalculateTangents();
		mesh.RecalculateBounds();
		return mesh;
	}
}

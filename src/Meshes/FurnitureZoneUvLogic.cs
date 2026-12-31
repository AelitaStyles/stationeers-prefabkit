// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;

namespace Stationeers.PrefabKit;

/// <summary>
/// Painting or surface zone assigned to an output submesh built by <see cref="FurnitureZoneMeshSplitter"/>.
/// </summary>
public enum FurnitureZoneRole : byte {
	/// <summary>Unmodified source submesh or preserved neutral element (e.g. bed mattress or light fixture).</summary>
	Preserved = 0,
	/// <summary>Primary paint zone (cushions, tabletop, or bedding; matches vanilla single-can painting).</summary>
	Primary = 1,
	/// <summary>Secondary paint zone (outer frame, shell, legs, or pedestal base).</summary>
	Secondary = 2,
	/// <summary>Dedicated top-slab wood override zone (used when wood covers a neutral tabletop slab).</summary>
	WoodTop = 3
}

/// <summary>
/// Triangle classification policy for splitting a furniture mesh's paintable submesh into zones.
/// </summary>
public enum FurnitureZoneSplitMode : byte {
	/// <summary>Splits swatch-atlas triangles into Primary (<c>v &gt;= 0.5</c>) and Secondary (<c>v &lt; 0.5</c>).</summary>
	StandardSwatch = 0,
	/// <summary>
	/// Bed frame mode: preserves the white mattress triangles (<c>y</c> in mattress band, bright white neutral cell)
	/// and routes all remaining frame triangles into Secondary so the entire frame paints cohesively.
	/// </summary>
	BedFrame = 1,
	/// <summary>
	/// Rectangular coffee-table mode when wood is applied: routes the top slab (<c>minY &gt;= 0.335</c>)
	/// into <see cref="FurnitureZoneRole.WoodTop"/>, <c>v &gt;= 0.5</c> into Primary, and remaining faces into Secondary.
	/// </summary>
	RectangularTableWood = 2,
	/// <summary>
	/// Routes every triangle in the masked submesh directly into <see cref="FurnitureZoneRole.Secondary"/>
	/// (used for multi-submesh furniture whose frame/base already occupies its own dedicated submesh, e.g. <c>StructureChair</c>).
	/// </summary>
	WholeSubmeshSecondary = 3
}

/// <summary>
/// Pure UV classification, neutral-to-swatch luminance remapping, and local box wood UV maths
/// for Stationeers furniture meshes using the standard <c>Color*</c> swatch atlas.
/// </summary>
public static class FurnitureZoneUvLogic {
	/// <summary>Default wood tile period in metres for furniture tabletops (matches Cozy Living counters).</summary>
	public const float DefaultWoodTileMeters = 0.75f;

	private const float PaintableVThreshold = 0.5f;
	private const float RectangularTableTopMinY = 0.335f;
	private const float BedMattressMinY = 0.24f;
	private const float BedMattressMaxY = 0.38f;
	private const byte BedMattressMinLuminance = 225;
	private const byte MinReferenceLuminance = 64;

	// 32x32 luminance lookup for the bottom-left neutral quadrant (u in [0, 0.5), v in [0, 0.5))
	// sampled directly from Stationeers' vanilla Color* swatch atlas (identical across all paint swatches).
	// Row 0 = v near 0 (bottom), row 31 = v near 0.5; col 0 = u near 0, col 31 = u near 0.5.
	private static readonly byte[] NeutralQuadrantLuminance = Convert.FromBase64String(
		"TExMTJaWlpbi4uLiHR0dHTU1NTXl5eXl/////+Xl5eVMTExMlpaWluLi4uIdHR0dNTU1NeXl5eX/////5eXl5UxMTEyWlpaW"
		+ "4uLi4h0dHR01NTU15eXl5f/////l5eXlTExMTJaWlpbi4uLiHR0dHTU1NTXl5eXl/////+Xl5eV2bkcqXz8zIKSNTycxJyQV"
		+ "Q0M+J0I4LhlXSz0iKyslFc+1n43ErJZz5NXJvtGtYzXPuINGbmBXTc60mG+0jmVA4tva1mtKOh41LCYbRzAmGD4nHhJLPTUk"
		+ "YUs7J5aGVjX/9u7m9LiMe3JlUUWSiXdgn4lrT8KlfmbVxbSO28i5qf/////l5eXl/////+Xl5eX/////5eXl5f/////l5eXl"
		+ "/////+Xl5eX/////5eXl5f/////l5eXl/////+Xl5eX/////5eXl5f/////l5eXl/////+Xl5eX/////5eXl5f/////l5eXl"
		+ "/////+Xl5eX/////5eXl5f/////l5eXlxcXFxYmJiYlycnJyOTk5OTY2Njaqqqqq5eXl5f/////FxcXFiYmJiXJycnI5OTk5"
		+ "NjY2Nqqqqqrl5eXl/////8XFxcWJiYmJcnJycjk5OTk2NjY2qqqqquXl5eX/////xcXFxYmJiYlycnJyOTk5OTY2Njaqqqqq"
		+ "5eXl5f////8fHx8fSEhISCUlJSVvb29vYmJiYo6Ojo5xcXFxY2NjYx8fHx9ISEhIJSUlJW9vb29iYmJijo6OjnFxcXFjY2Nj"
		+ "Hx8fH0hISEglJSUlb29vb2JiYmKOjo6OcXFxcWNjY2MfHx8fSEhISCUlJSVvb29vYmJiYo6Ojo5xcXFxY2NjY6SkpKR3d3d3"
		+ "YGBgYERERERUVFRUUVFRUUFBQUEvLy8vpKSkpHd3d3dgYGBgRERERFRUVFRRUVFRQUFBQS8vLy+kpKSkd3d3d2BgYGBERERE"
		+ "VFRUVFFRUVFBQUFBLy8vL6SkpKR3d3d3YGBgYERERERUVFRUUVFRUUFBQUEvLy8vPDw8PC4uLi5GRkZGICAgIDY2NjZLS0tL"
		+ "h4eHhz4+Pj48PDw8Li4uLkZGRkYgICAgNjY2NktLS0uHh4eHPj4+Pjw8PDwuLi4uRkZGRiAgICA2NjY2S0tLS4eHh4c+Pj4+"
		+ "PDw8PC4uLi5GRkZGICAgIDY2NjZLS0tLh4eHhz4+Pj7FxcXFubm5uT09PT0zMzMzGRkZGRMTExMJCQkJAAAAAMXFxcW5ubm5"
		+ "PT09PTMzMzMZGRkZExMTEwkJCQkAAAAAxcXFxbm5ubk9PT09MzMzMxkZGRkTExMTCQkJCQAAAADFxcXFubm5uT09PT0zMzMz"
		+ "GRkZGRMTExMJCQkJAAAAAA=="
	);

	/// <summary>Wraps a UV coordinate into <c>[0, 1)</c>, handling negative coordinates cleanly.</summary>
	public static float Wrap01(float value) {
		float wrapped = value - (float)Math.Floor(value);
		return wrapped >= 1f ? 0f : wrapped;
	}

	/// <summary>Returns <c>true</c> when <paramref name="v"/> lies in the paintable top half (<c>v &gt;= 0.5</c>) of the swatch atlas.</summary>
	public static bool IsPaintableSwatchV(float v) => Wrap01(v) >= PaintableVThreshold;

	/// <summary>
	/// Classifies a single triangle on a <c>Color*</c> submesh into a <see cref="FurnitureZoneRole"/>
	/// according to <paramref name="mode"/>, centroid UV, and triangle vertical bounds.
	/// </summary>
	public static FurnitureZoneRole ClassifyTriangle(
		FurnitureZoneSplitMode mode,
		float centroidU,
		float centroidV,
		float minY,
		float maxY
	) {
		if (mode == FurnitureZoneSplitMode.WholeSubmeshSecondary) {
			return FurnitureZoneRole.Secondary;
		}
		if (mode == FurnitureZoneSplitMode.RectangularTableWood && minY >= RectangularTableTopMinY) {
			return FurnitureZoneRole.WoodTop;
		}

		bool isPaintableUv = IsPaintableSwatchV(centroidV);
		if (mode == FurnitureZoneSplitMode.BedFrame) {
			if (!isPaintableUv
				&& minY >= BedMattressMinY
				&& maxY <= BedMattressMaxY
				&& SampleNeutralLuminance(centroidU, centroidV) >= BedMattressMinLuminance) {
				return FurnitureZoneRole.Preserved;
			}
			return FurnitureZoneRole.Secondary;
		}

		return isPaintableUv ? FurnitureZoneRole.Primary : FurnitureZoneRole.Secondary;
	}

	/// <summary>
	/// Returns the approximate sRGB luminance (<c>0..255</c>) of the neutral bottom-half swatch cell at (<paramref name="u"/>, <paramref name="v"/>).
	/// </summary>
	public static byte SampleNeutralLuminance(float u, float v) {
		float wu = Wrap01(u);
		float wv = Wrap01(v);
		if (wv >= PaintableVThreshold) {
			return 128;
		}
		if (wu >= 0.5f) {
			return 192;
		}

		int col = Math.Min(31, Math.Max(0, (int)(wu * 64f)));
		int row = Math.Min(31, Math.Max(0, (int)(wv * 64f)));
		return NeutralQuadrantLuminance[(row * 32) + col];
	}

	/// <summary>
	/// Maps a neutral-palette luminance value into the centre of a matching paintable shade cell in the
	/// top half (<c>v &gt;= 0.5</c>) of Stationeers' <c>Color*</c> swatch atlas, normalised against
	/// <paramref name="referenceMaxLuminance"/> so dark-metal frames still take bright paint cleanly.
	/// </summary>
	public static void MapNeutralLuminanceToSwatchUv(
		byte luminance,
		byte referenceMaxLuminance,
		out float outU,
		out float outV
	) {
		float denom = Math.Max((int)referenceMaxLuminance, (int)MinReferenceLuminance);
		float ratio = luminance / denom;

		if (ratio >= 0.85f) {
			// Shade 3 (row 0, col 3): vivid primary swatch colour.
			outU = 0.875f;
			outV = 0.875f;
		} else if (ratio >= 0.62f) {
			// Shade 4 (row 1, col 0): rich mid-base shade.
			outU = 0.125f;
			outV = 0.625f;
		} else if (ratio >= 0.38f) {
			// Shade 5 (row 1, col 1): medium-dark bevel shade.
			outU = 0.375f;
			outV = 0.625f;
		} else {
			// Shade 6 (row 1, col 2): shadowed underside/crevice shade.
			outU = 0.625f;
			outV = 0.625f;
		}
	}

	/// <summary>
	/// Computes local-space box-mapped wood UVs so tabletop grain runs cleanly parallel to table edges
	/// and stays shareable across rotated instances for GPU instancing.
	/// </summary>
	public static void ProjectLocalBoxWoodUv(
		float x,
		float y,
		float z,
		float nx,
		float ny,
		float nz,
		float tileMeters,
		out float u,
		out float v
	) {
		float scale = tileMeters > 1e-4f ? 1f / tileMeters : 1f / DefaultWoodTileMeters;
		float ax = Math.Abs(nx);
		float ay = Math.Abs(ny);
		float az = Math.Abs(nz);

		if (ay >= ax && ay >= az) {
			u = x * scale;
			v = z * scale;
		} else if (az >= ax) {
			u = x * scale;
			v = y * scale;
		} else {
			u = z * scale;
			v = y * scale;
		}
	}
}

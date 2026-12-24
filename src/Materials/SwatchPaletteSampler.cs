// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System.Collections.Generic;
using Assets.Scripts.Objects;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Stationeers.PrefabKit;

/// <summary>
/// Samples and caches colour cells from Stationeers' 4x4 paintable <see cref="ColorSwatch"/>
/// palette textures (columns 0..3 left-to-right, rows 0..3 top-to-bottom).
/// Cleared automatically by <see cref="PrefabCloneHelper.Reset"/>.
/// </summary>
public static class SwatchPaletteSampler {
	private static readonly Dictionary<long, Color32> Cache = new();

	/// <summary>
	/// Samples cell (<paramref name="col"/>, <paramref name="row"/>) from <paramref name="swatch"/>'s
	/// 4x4 paintable palette texture, caching per colour index and cell.
	/// Falls back to a darkened tint of <see cref="ColorSwatch.Color"/> when the texture cannot be sampled.
	/// </summary>
	public static Color32 Sample(ColorSwatch swatch, int col, int row, Color32? fallback = null) {
		Color32 defaultColor = fallback ?? new Color32(18, 20, 24, 255);
		if (swatch == null || PrefabRegistryHelper.IsHeadless) {
			return defaultColor;
		}

		int clampedCol = Mathf.Clamp(col, 0, 3);
		int clampedRow = Mathf.Clamp(row, 0, 3);
		long key = ((long)swatch.Index << 8) | (uint)((clampedRow << 4) | clampedCol);
		if (Cache.TryGetValue(key, out Color32 cached)) {
			return cached;
		}

		Material normalMat = swatch.Normal;
		Texture paletteTex = normalMat != null && normalMat.HasProperty("_MainTex") ? normalMat.mainTexture : null;
		Color32 result = paletteTex != null && TrySampleCell(paletteTex, clampedCol, clampedRow, out Color32 sampled)
			? sampled
			: DarkenFallback(swatch.Color);

		Cache[key] = result;
		return result;
	}

	/// <summary>Clears all cached swatch colour samples.</summary>
	public static void Reset() {
		Cache.Clear();
	}

	private static bool TrySampleCell(Texture paletteTex, int col, int rowFromTop, out Color32 color) {
		color = default;
		Texture2D readable = PrefabTextureHelper.BlitToReadable(paletteTex, 16, 16);
		if (readable == null) {
			return false;
		}

		try {
			float u = (col + 0.5f) / 4f;
			float v = 1f - (rowFromTop + 0.5f) / 4f;
			int px = Mathf.Clamp(Mathf.FloorToInt(u * readable.width), 0, readable.width - 1);
			int py = Mathf.Clamp(Mathf.FloorToInt(v * readable.height), 0, readable.height - 1);
			color = ToColor32(readable.GetPixel(px, py));
			return true;
		} finally {
			Object.Destroy(readable);
		}
	}

	private static Color32 DarkenFallback(Color baseColor) =>
		ToColor32(Color.Lerp(baseColor, Color.black, 0.72f));

	private static Color32 ToColor32(Color c) => new(
		(byte)Mathf.Clamp(Mathf.RoundToInt(c.r * 255f), 0, 255),
		(byte)Mathf.Clamp(Mathf.RoundToInt(c.g * 255f), 0, 255),
		(byte)Mathf.Clamp(Mathf.RoundToInt(c.b * 255f), 0, 255),
		255
	);
}

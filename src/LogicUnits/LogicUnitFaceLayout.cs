// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using UnityEngine;

namespace Stationeers.PrefabKit;

/// <summary>
/// Pure-math screw terminal layout helpers for programmatic Stationeers logic buildables.
/// </summary>
internal static class LogicUnitFaceLayout {
	/// <summary>Default horizontal span (metres) for screw terminals on a vanilla logic unit housing.</summary>
	public const float DefaultMinX = -0.155f;

	/// <summary>Default horizontal span (metres) for screw terminals on a vanilla logic unit housing.</summary>
	public const float DefaultMaxX = 0.155f;

	/// <summary>Default top row Y coordinate (below the power switch and faceplate title).</summary>
	public const float DefaultTopY = 0.025f;

	/// <summary>Default bottom row Y coordinate on a vanilla logic unit housing.</summary>
	public const float DefaultBottomY = -0.155f;

	/// <summary>
	/// Computes evenly spaced <c>(x, y)</c> faceplate positions for <paramref name="count"/> screw terminals,
	/// ordered left-to-right, top-to-bottom.
	/// </summary>
	public static Vector2[] ComputeScrewGrid(
		int count,
		float minX = DefaultMinX,
		float maxX = DefaultMaxX,
		float topY = DefaultTopY,
		float bottomY = DefaultBottomY,
		int maxColumns = 3
	) {
		if (count <= 0) {
			return Array.Empty<Vector2>();
		}

		int cols = Math.Max(1, Math.Min(count, Math.Max(1, maxColumns)));
		int rows = (count + cols - 1) / cols;
		Vector2[] positions = new Vector2[count];

		for (int i = 0; i < count; i++) {
			int row = i / cols;
			int col = i % cols;
			int rowItems = Math.Min(cols, count - row * cols);
			float x = InterpolateAxis(col, rowItems, minX, maxX);
			float y = InterpolateAxis(row, rows, topY, bottomY);
			positions[i] = new Vector2(x, y);
		}

		return positions;
	}

	/// <summary>
	/// Returns a recommended uniform screw scale factor so terminals and labels fit comfortably without overlapping.
	/// </summary>
	public static float RecommendedScrewScale(int count) {
		if (count <= 2) {
			return 1.0f;
		}
		if (count <= 4) {
			return 0.78f;
		}
		if (count <= 6) {
			return 0.68f;
		}
		return 0.60f;
	}

	/// <summary>Interpolates an item's coordinate along a bounded axis, centring single-item rows or columns.</summary>
	private static float InterpolateAxis(int index, int count, float start, float end) {
		if (count <= 1) {
			return (start + end) * 0.5f;
		}
		float t = (float)index / (count - 1);
		return start + (end - start) * t;
	}
}

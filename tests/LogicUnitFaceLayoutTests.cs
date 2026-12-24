// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using Stationeers.PrefabKit;
using UnityEngine;
using Xunit;

namespace Stationeers.PrefabKit.Tests;

public sealed class LogicUnitFaceLayoutTests {
	[Fact]
	public void ComputeScrewGrid_ZeroOrNegative_ReturnsEmpty() {
		Assert.Empty(LogicUnitFaceLayout.ComputeScrewGrid(0));
		Assert.Empty(LogicUnitFaceLayout.ComputeScrewGrid(-3));
	}

	[Fact]
	public void ComputeScrewGrid_SingleScrew_CentresOnFaceplate() {
		Vector2[] pts = LogicUnitFaceLayout.ComputeScrewGrid(1);
		Assert.Single(pts);
		Assert.Equal(0f, pts[0].x, precision: 4);
		Assert.Equal((LogicUnitFaceLayout.DefaultTopY + LogicUnitFaceLayout.DefaultBottomY) * 0.5f, pts[0].y, precision: 4);
	}

	[Fact]
	public void ComputeScrewGrid_SixScrewsInThreeColumns_ProducesTwoEvenRows() {
		Vector2[] pts = LogicUnitFaceLayout.ComputeScrewGrid(6, maxColumns: 3);
		Assert.Equal(6, pts.Length);

		// Top row
		Assert.Equal(LogicUnitFaceLayout.DefaultMinX, pts[0].x, precision: 4);
		Assert.Equal(0f, pts[1].x, precision: 4);
		Assert.Equal(LogicUnitFaceLayout.DefaultMaxX, pts[2].x, precision: 4);
		Assert.Equal(LogicUnitFaceLayout.DefaultTopY, pts[0].y, precision: 4);
		Assert.Equal(LogicUnitFaceLayout.DefaultTopY, pts[2].y, precision: 4);

		// Bottom row
		Assert.Equal(LogicUnitFaceLayout.DefaultMinX, pts[3].x, precision: 4);
		Assert.Equal(0f, pts[4].x, precision: 4);
		Assert.Equal(LogicUnitFaceLayout.DefaultMaxX, pts[5].x, precision: 4);
		Assert.Equal(LogicUnitFaceLayout.DefaultBottomY, pts[3].y, precision: 4);
		Assert.Equal(LogicUnitFaceLayout.DefaultBottomY, pts[5].y, precision: 4);
	}

	[Fact]
	public void ComputeScrewGrid_FiveScrews_CentresPartialBottomRow() {
		Vector2[] pts = LogicUnitFaceLayout.ComputeScrewGrid(5, maxColumns: 3);
		Assert.Equal(5, pts.Length);
		Assert.Equal(LogicUnitFaceLayout.DefaultMinX, pts[3].x, precision: 4);
		Assert.Equal(LogicUnitFaceLayout.DefaultMaxX, pts[4].x, precision: 4);
		Assert.Equal(LogicUnitFaceLayout.DefaultBottomY, pts[3].y, precision: 4);
	}

	[Theory]
	[InlineData(1, 1.0f)]
	[InlineData(2, 1.0f)]
	[InlineData(4, 0.78f)]
	[InlineData(6, 0.68f)]
	[InlineData(8, 0.60f)]
	public void RecommendedScrewScale_ScalesDownWithTerminalCount(int count, float expected) {
		Assert.Equal(expected, LogicUnitFaceLayout.RecommendedScrewScale(count), precision: 3);
	}
}

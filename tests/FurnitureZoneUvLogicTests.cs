// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using Stationeers.PrefabKit;
using Xunit;

namespace StationeersPrefabKit.Tests;

/// <summary>
/// Unit tests for <see cref="FurnitureZoneUvLogic"/> swatch UV classification, neutral palette
/// luminance sampling, swatch remapping, and local box wood UV projection.
/// </summary>
public sealed class FurnitureZoneUvLogicTests {
	[Theory]
	[InlineData(0.50f, true)]
	[InlineData(0.875f, true)]
	[InlineData(1.625f, true)]
	[InlineData(-0.25f, true)]
	[InlineData(0.49f, false)]
	[InlineData(0.10f, false)]
	[InlineData(-0.75f, false)]
	public void IsPaintableSwatchV_WrapsAndClassifiesTopHalf(float v, bool expected) {
		Assert.Equal(expected, FurnitureZoneUvLogic.IsPaintableSwatchV(v));
	}

	[Fact]
	public void ClassifyTriangle_StandardMode_SplitsPrimaryAndSecondaryByV() {
		Assert.Equal(
			FurnitureZoneRole.Primary,
			FurnitureZoneUvLogic.ClassifyTriangle(FurnitureZoneSplitMode.StandardSwatch, 0.25f, 0.65f, 0.2f, 0.4f)
		);
		Assert.Equal(
			FurnitureZoneRole.Secondary,
			FurnitureZoneUvLogic.ClassifyTriangle(FurnitureZoneSplitMode.StandardSwatch, 0.06f, 0.10f, 0.0f, 0.49f)
		);
	}

	[Fact]
	public void ClassifyTriangle_BedFrameMode_PreservesWhiteMattressAndRoutesFrameToSecondary() {
		// Mattress triangle: white neutral cell at (0.05, 0.12) inside y=[0.24, 0.38]
		Assert.Equal(
			FurnitureZoneRole.Preserved,
			FurnitureZoneUvLogic.ClassifyTriangle(FurnitureZoneSplitMode.BedFrame, 0.05f, 0.12f, 0.25f, 0.37f)
		);

		// Dark metal bed frame inside same Y band must paint as Secondary
		Assert.Equal(
			FurnitureZoneRole.Secondary,
			FurnitureZoneUvLogic.ClassifyTriangle(FurnitureZoneSplitMode.BedFrame, 0.08f, 0.10f, 0.25f, 0.37f)
		);

		// Paintable headboard accent also routes to Secondary so the bed frame paints cohesively
		Assert.Equal(
			FurnitureZoneRole.Secondary,
			FurnitureZoneUvLogic.ClassifyTriangle(FurnitureZoneSplitMode.BedFrame, 0.125f, 0.625f, 0.20f, 0.70f)
		);
	}

	[Fact]
	public void ClassifyTriangle_RectangularTableWood_RoutesTopSlabToWoodTop() {
		Assert.Equal(
			FurnitureZoneRole.WoodTop,
			FurnitureZoneUvLogic.ClassifyTriangle(FurnitureZoneSplitMode.RectangularTableWood, 0.06f, 0.10f, 0.34f, 0.40f)
		);
		Assert.Equal(
			FurnitureZoneRole.Primary,
			FurnitureZoneUvLogic.ClassifyTriangle(FurnitureZoneSplitMode.RectangularTableWood, 0.875f, 0.875f, 0.22f, 0.30f)
		);
		Assert.Equal(
			FurnitureZoneRole.Secondary,
			FurnitureZoneUvLogic.ClassifyTriangle(FurnitureZoneSplitMode.RectangularTableWood, 0.06f, 0.10f, 0.00f, 0.32f)
		);
	}

	[Fact]
	public void ClassifyTriangle_WholeSubmeshSecondary_RoutesAllTrianglesToSecondary() {
		Assert.Equal(
			FurnitureZoneRole.Secondary,
			FurnitureZoneUvLogic.ClassifyTriangle(FurnitureZoneSplitMode.WholeSubmeshSecondary, 0.875f, 0.875f, 0.00f, 0.10f)
		);
		Assert.Equal(
			FurnitureZoneRole.Secondary,
			FurnitureZoneUvLogic.ClassifyTriangle(FurnitureZoneSplitMode.WholeSubmeshSecondary, 0.06f, 0.10f, 0.00f, 0.10f)
		);
	}

	[Fact]
	public void SampleNeutralLuminance_MatchesKeyVanillaAtlasCells() {
		Assert.InRange(FurnitureZoneUvLogic.SampleNeutralLuminance(0.06f, 0.10f), 205, 220);
		Assert.InRange(FurnitureZoneUvLogic.SampleNeutralLuminance(0.09f, 0.12f), 175, 195);
		Assert.InRange(FurnitureZoneUvLogic.SampleNeutralLuminance(0.05f, 0.12f), 225, 240);
		Assert.InRange(FurnitureZoneUvLogic.SampleNeutralLuminance(0.08f, 0.10f), 65, 85);
	}

	[Fact]
	public void MapNeutralLuminanceToSwatchUv_MapsRelativeBrightnessIntoPaintableHalf() {
		FurnitureZoneUvLogic.MapNeutralLuminanceToSwatchUv(214, 214, out float uHi, out float vHi);
		FurnitureZoneUvLogic.MapNeutralLuminanceToSwatchUv(150, 214, out float uMid, out float vMid);
		FurnitureZoneUvLogic.MapNeutralLuminanceToSwatchUv(100, 214, out float uLow, out float vLow);
		FurnitureZoneUvLogic.MapNeutralLuminanceToSwatchUv(40, 214, out float uDark, out float vDark);

		Assert.True(FurnitureZoneUvLogic.IsPaintableSwatchV(vHi));
		Assert.True(FurnitureZoneUvLogic.IsPaintableSwatchV(vMid));
		Assert.True(FurnitureZoneUvLogic.IsPaintableSwatchV(vLow));
		Assert.True(FurnitureZoneUvLogic.IsPaintableSwatchV(vDark));

		Assert.Equal((0.875f, 0.875f), (uHi, vHi));
		Assert.Equal((0.125f, 0.625f), (uMid, vMid));
		Assert.Equal((0.375f, 0.625f), (uLow, vLow));
		Assert.Equal((0.625f, 0.625f), (uDark, vDark));
	}

	[Fact]
	public void ProjectLocalBoxWoodUv_ProjectsTopFaceOntoXZPlane() {
		FurnitureZoneUvLogic.ProjectLocalBoxWoodUv(1.5f, 0.4f, 0.75f, 0f, 1f, 0f, 0.75f, out float u, out float v);
		Assert.Equal(2.0f, u, precision: 4);
		Assert.Equal(1.0f, v, precision: 4);
	}
}

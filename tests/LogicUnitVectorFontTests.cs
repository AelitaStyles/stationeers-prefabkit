// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace Stationeers.PrefabKit.Tests;

public sealed class LogicUnitVectorFontTests {
	[Fact]
	public void MeasureMaxLineUnits_AccountsForNarrowGlyphsAndMultiline() {
		Assert.Equal(37f, LogicUnitVectorFont.MeasureMaxLineUnits("AIRLOCK"), precision: 3);
		Assert.Equal(37f, LogicUnitVectorFont.MeasureMaxLineUnits("ADV\nAIRLOCK"), precision: 3);
		Assert.Equal(8f, LogicUnitVectorFont.MeasureMaxLineUnits("D1"), precision: 3);
	}

	[Fact]
	public void AppendText_ProducesFrontFacingTrianglesAtRequestedZ() {
		List<Vector3> verts = new();
		LogicUnitVectorFont.AppendText(
			verts,
			"ADV\nAIRLOCK 0123456789",
			new Vector2(0f, 0f),
			cellSize: 0.005f,
			surfaceZ: 0.09631f
		);

		Assert.NotEmpty(verts);
		Assert.Equal(0, verts.Count % 3);

		for (int i = 0; i < verts.Count; i += 3) {
			Vector3 a = verts[i];
			Vector3 b = verts[i + 1];
			Vector3 c = verts[i + 2];
			Assert.Equal(0.09631f, a.z, precision: 5);
			float crossZ = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
			Assert.True(crossZ > 0f, $"Triangle at {i / 3} has non-positive cross.z ({crossZ}).");
		}
	}
}

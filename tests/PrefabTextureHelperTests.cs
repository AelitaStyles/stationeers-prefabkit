// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using Assets.Scripts.Objects;
using UnityEngine;
using Xunit;

namespace Stationeers.PrefabKit.Tests;

public sealed class PrefabTextureHelperTests {
	[Theory]
	[InlineData(0f, 0f, 0f, 0f)]
	[InlineData(1f, 1f, 1f, 1f)]
	[InlineData(1f, 0f, 0f, 0.299f)]
	[InlineData(0f, 1f, 0f, 0.587f)]
	[InlineData(0f, 0f, 1f, 0.114f)]
	[InlineData(0.5f, 0.25f, 0.75f, 0.299f * 0.5f + 0.587f * 0.25f + 0.114f * 0.75f)]
	public void GetLuminance_ReturnsRec601PerceivedLuminance(float r, float g, float b, float expected) {
		float actual = PrefabTextureHelper.GetLuminance(new Color(r, g, b, 0.2f));
		Assert.Equal(expected, actual, precision: 5);
	}

	[Fact]
	public void ApplyCoverTiling_WiderTexture_CropsHorizontallyAndCentresOffset() {
		Material mat = new();
		Texture tex = new() { width = 200, height = 100 }; // aspect 2.0

		PrefabTextureHelper.ApplyCoverTiling(mat, tex, targetAspect: 1f);

		Assert.Equal(0.5f, mat.mainTextureScale.x, precision: 5);
		Assert.Equal(1f, mat.mainTextureScale.y, precision: 5);
		Assert.Equal(0.25f, mat.mainTextureOffset.x, precision: 5);
		Assert.Equal(0f, mat.mainTextureOffset.y, precision: 5);
	}

	[Fact]
	public void ApplyCoverTiling_TallerTexture_CropsVerticallyAndCentresOffset() {
		Material mat = new();
		Texture tex = new() { width = 100, height = 200 }; // aspect 0.5

		PrefabTextureHelper.ApplyCoverTiling(mat, tex, targetAspect: 1f);

		Assert.Equal(1f, mat.mainTextureScale.x, precision: 5);
		Assert.Equal(0.5f, mat.mainTextureScale.y, precision: 5);
		Assert.Equal(0f, mat.mainTextureOffset.x, precision: 5);
		Assert.Equal(0.25f, mat.mainTextureOffset.y, precision: 5);
	}

	[Fact]
	public void ApplyCoverTiling_MatchingAspect_SetsUnitScaleAndZeroOffset() {
		Material mat = new();
		Texture tex = new() { width = 160, height = 90 };

		PrefabTextureHelper.ApplyCoverTiling(mat, tex, targetAspect: 16f / 9f);

		Assert.Equal(1f, mat.mainTextureScale.x, precision: 5);
		Assert.Equal(1f, mat.mainTextureScale.y, precision: 5);
		Assert.Equal(0f, mat.mainTextureOffset.x, precision: 5);
		Assert.Equal(0f, mat.mainTextureOffset.y, precision: 5);
	}

	[Theory]
	[InlineData(0, 100, 1f)]
	[InlineData(100, 0, 1f)]
	[InlineData(100, 100, 0f)]
	[InlineData(100, 100, -1f)]
	public void ApplyCoverTiling_InvalidDimensionsOrAspect_ResetsToIdentity(int width, int height, float targetAspect) {
		Material mat = new() {
			mainTextureScale = new Vector2(0.2f, 0.3f),
			mainTextureOffset = new Vector2(0.4f, 0.5f)
		};
		Texture tex = new() { width = width, height = height };

		PrefabTextureHelper.ApplyCoverTiling(mat, tex, targetAspect);

		Assert.Equal(Vector2.one, mat.mainTextureScale);
		Assert.Equal(Vector2.zero, mat.mainTextureOffset);
	}

	[Fact]
	public void ApplyCoverTiling_NullMaterial_DoesNotThrow() {
		Exception ex = Record.Exception(() => PrefabTextureHelper.ApplyCoverTiling(null, new Texture { width = 64, height = 64 }, 1f));
		Assert.Null(ex);
	}

	[Fact]
	public void GetCustomColorIndex_ResolvesNullUnsetAndSetStates() {
		Assert.Equal(-1, PrefabTextureHelper.GetCustomColorIndex(null));
		Assert.Equal(-1, PrefabTextureHelper.GetCustomColorIndex(new Thing()));
		Assert.Equal(-1, PrefabTextureHelper.GetCustomColorIndex(new Thing {
			CustomColor = new CustomColorState { IsSet = false, Index = 4 }
		}));
		Assert.Equal(0, PrefabTextureHelper.GetCustomColorIndex(new Thing {
			CustomColor = new CustomColorState { IsSet = true, Index = 0 }
		}));
		Assert.Equal(7, PrefabTextureHelper.GetCustomColorIndex(new Thing {
			CustomColor = new CustomColorState { IsSet = true, Index = 7 }
		}));
	}

	[Fact]
	public void SetEmissionAndClearEmission_TogglesKeywordAndProperties() {
		Material mat = new();
		mat.SupportedIntProperties.Add(PrefabTextureHelper.EmissionColorId);
		mat.SupportedIntProperties.Add(PrefabTextureHelper.EmissionMapId);
		Texture mask = new() { name = "Mask" };
		Color glow = new(0.8f, 0.4f, 0.1f, 1f);

		PrefabTextureHelper.SetEmission(mat, glow, mask, emissiveIsBlack: false);

		Assert.Contains("_EMISSION", mat.EnabledKeywords);
		Assert.Equal(MaterialGlobalIlluminationFlags.None, mat.globalIlluminationFlags);
		Assert.Equal(glow, mat.ColorProperties[PrefabTextureHelper.EmissionColorId]);
		Assert.Same(mask, mat.TextureProperties[PrefabTextureHelper.EmissionMapId]);

		PrefabTextureHelper.ClearEmission(mat);

		Assert.DoesNotContain("_EMISSION", mat.EnabledKeywords);
		Assert.Equal(Color.black, mat.ColorProperties[PrefabTextureHelper.EmissionColorId]);
		Assert.Null(mat.TextureProperties[PrefabTextureHelper.EmissionMapId]);
	}

	[Fact]
	public void SetEmission_DefaultEmissiveIsBlackFlag_SetsEmissiveIsBlack() {
		Material mat = new();

		PrefabTextureHelper.SetEmission(mat, new Color(1f, 1f, 1f));

		Assert.Equal(MaterialGlobalIlluminationFlags.EmissiveIsBlack, mat.globalIlluminationFlags);
		Assert.Empty(mat.ColorProperties);
		Assert.Empty(mat.TextureProperties);
	}
}

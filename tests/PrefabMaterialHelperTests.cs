// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using Assets.Scripts.Objects;
using Assets.Scripts.Objects.Items;
using UnityEngine;
using Xunit;

namespace Stationeers.PrefabKit.Tests;

public sealed class PrefabMaterialHelperTests {
	private static readonly Color32 PaintableOrange = new(255, 102, 43, 255);

	[Fact]
	public void IsWithinColorBand_ExactMatchWithZeroTolerance_ReturnsTrue() {
		Assert.True(PrefabMaterialHelper.IsWithinColorBand(PaintableOrange, PaintableOrange, 0));
	}

	[Fact]
	public void IsWithinColorBand_BoundaryOffsets_ReturnsTrueAtToleranceAndFalseBeyond() {
		Color32 atLowerBound = new(215, 62, 3, 255);
		Color32 atUpperBound = new(255, 142, 83, 255);
		Color32 redOut = new(214, 102, 43, 255);
		Color32 greenOut = new(255, 143, 43, 255);
		Color32 blueOut = new(255, 102, 2, 255);

		Assert.True(PrefabMaterialHelper.IsWithinColorBand(atLowerBound, PaintableOrange, 40));
		Assert.True(PrefabMaterialHelper.IsWithinColorBand(atUpperBound, PaintableOrange, 40));
		Assert.False(PrefabMaterialHelper.IsWithinColorBand(redOut, PaintableOrange, 40));
		Assert.False(PrefabMaterialHelper.IsWithinColorBand(greenOut, PaintableOrange, 40));
		Assert.False(PrefabMaterialHelper.IsWithinColorBand(blueOut, PaintableOrange, 40));
	}

	[Fact]
	public void IsWithinColorBand_NegativeTolerance_ClampsToZero() {
		Color32 offByOne = new(254, 102, 43, 255);

		Assert.True(PrefabMaterialHelper.IsWithinColorBand(PaintableOrange, PaintableOrange, -10));
		Assert.False(PrefabMaterialHelper.IsWithinColorBand(offByOne, PaintableOrange, -10));
	}

	[Fact]
	public void IsWithinColorBand_ByteExtremesAndAlpha_DoNotOverflowAndIgnoreAlpha() {
		Color32 blackTransparent = new(0, 0, 0, 0);
		Color32 blackOpaque = new(0, 0, 0, 255);
		Color32 white = new(255, 255, 255, 255);

		Assert.True(PrefabMaterialHelper.IsWithinColorBand(blackTransparent, blackOpaque, 0));
		Assert.False(PrefabMaterialHelper.IsWithinColorBand(blackOpaque, white, 254));
		Assert.True(PrefabMaterialHelper.IsWithinColorBand(blackOpaque, white, 255));
	}

	[Fact]
	public void RemapColorBand_RemapsMatchingPixelsAndPreservesTextureMetadata() {
		PrefabRegistryHelper.IsHeadless = false;
		Color32 replacement = new(20, 180, 90, 255);
		Color32 untouched = new(10, 10, 10, 255);
		Texture2D source = new(2, 1) {
			name = "BodyAlbedo",
			filterMode = FilterMode.Point,
			wrapMode = TextureWrapMode.Clamp,
			isReadable = true
		};
		source.SetPixels32(new[] { new Color32(240, 110, 50, 255), untouched });

		Texture2D result = PrefabMaterialHelper.RemapColorBand(source, PaintableOrange, 20, replacement, mipChain: true);

		Assert.NotNull(result);
		Assert.Equal("BodyAlbedo_Remapped", result.name);
		Assert.Equal(FilterMode.Point, result.filterMode);
		Assert.Equal(TextureWrapMode.Clamp, result.wrapMode);
		Assert.True(result.Applied);
		Assert.True(result.AppliedMipmaps);
		Assert.False(result.isReadable);
		Color32[] pixels = result.InspectPixelsForTest();
		Assert.Equal(replacement, pixels[0]);
		Assert.Equal(untouched, pixels[1]);
	}

	[Fact]
	public void RemapPixels_HeadlessOrNullArguments_ReturnsNull() {
		Texture2D source = new(1, 1) { isReadable = true };

		PrefabRegistryHelper.IsHeadless = true;
		Assert.Null(PrefabMaterialHelper.RemapPixels(source, p => p));

		PrefabRegistryHelper.IsHeadless = false;
		Assert.Null(PrefabMaterialHelper.RemapPixels(null, p => p));
		Assert.Null(PrefabMaterialHelper.RemapPixels(source, null));
	}

	[Fact]
	public void RemapPixels_EmptySourceName_UsesFallbackName() {
		PrefabRegistryHelper.IsHeadless = false;
		Texture2D source = new(1, 1) { name = string.Empty, isReadable = true };

		Texture2D result = PrefabMaterialHelper.RemapPixels(source, p => p);

		Assert.NotNull(result);
		Assert.Equal("RemappedTexture", result.name);
	}

	[Fact]
	public void ResolveStationeersShader_SkipsErrorShaderAndFollowsFallbackOrder() {
		Prefab.Registered.Clear();
		Shader.RegisteredShaders.Clear();

		Shader errorShader = new() { name = "Hidden/InternalErrorShader" };
		Shader rendererShader = new() { name = "Stationeers/Surface" };
		Shader sprayCanShader = new() { name = "Stationeers/SprayCan" };
		Shader standardShader = new() { name = "Standard" };
		Shader.RegisteredShaders["Standard"] = standardShader;

		Thing templateWithRendererShader = new() {
			PaintableMaterial = new Material { shader = errorShader }
		};
		templateWithRendererShader.MeshRenderers.Add(new MeshRenderer {
			sharedMaterials = new[] { new Material { shader = rendererShader } }
		});

		Assert.Same(rendererShader, PrefabMaterialHelper.ResolveStationeersShader(templateWithRendererShader));

		Prefab.Registered["ItemSprayCanWhite"] = new SprayCan {
			PaintMaterial = new Material { shader = sprayCanShader }
		};
		Assert.Same(sprayCanShader, PrefabMaterialHelper.ResolveStationeersShader(null));

		Prefab.Registered.Clear();
		Assert.Same(standardShader, PrefabMaterialHelper.ResolveStationeersShader(null));
	}

	[Fact]
	public void CreateCutoutDecalMaterial_HeadlessReturnsNull_ClientConfiguresStandardCutout() {
		Shader.RegisteredShaders.Clear();
		Shader standard = new() { name = "Standard" };
		Shader.RegisteredShaders["Standard"] = standard;

		PrefabRegistryHelper.IsHeadless = true;
		try {
			Assert.Null(PrefabMaterialHelper.CreateCutoutDecalMaterial());
		} finally {
			PrefabRegistryHelper.IsHeadless = false;
		}

		Material mat = PrefabMaterialHelper.CreateCutoutDecalMaterial(cutoff: 0.4f, hideFlags: HideFlags.HideAndDontSave);
		Assert.NotNull(mat);
		Assert.Equal(HideFlags.HideAndDontSave, mat.hideFlags);
		Assert.Equal(2450, mat.renderQueue);
		Assert.Equal(0.4f, mat.NamedFloatProperties["_Cutoff"], 4);
		Assert.Contains("_ALPHATEST_ON", mat.EnabledKeywords);
	}
}

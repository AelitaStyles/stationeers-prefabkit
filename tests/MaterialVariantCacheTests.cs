// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using UnityEngine;
using Xunit;

namespace Stationeers.PrefabKit.Tests;

public sealed class MaterialVariantCacheTests {
	[Fact]
	public void GetOrCreate_CachesByBaseMaterialAndVariantKey() {
		PrefabRegistryHelper.IsHeadless = false;
		MaterialVariantCache<int> cache = new();
		Material baseMat = new() { name = "BaseGlass" };
		int configureCalls = 0;

		Material first = cache.GetOrCreate(baseMat, 1, "Tinted_1", m => {
			configureCalls++;
			m.color = new Color(1f, 0.5f, 0f, 1f);
		});
		Material second = cache.GetOrCreate(baseMat, 1, "Tinted_1", _ => configureCalls++);
		Material otherKey = cache.GetOrCreate(baseMat, 2, null, _ => configureCalls++);

		Assert.NotNull(first);
		Assert.Same(first, second);
		Assert.NotSame(first, otherKey);
		Assert.Equal(2, configureCalls);
		Assert.Equal("Tinted_1", first.name);
		Assert.Equal("BaseGlass", otherKey.name);
		Assert.Equal(HideFlags.HideAndDontSave, first.hideFlags);
	}

	[Fact]
	public void GetOrCreate_HeadlessOrNullBase_ReturnsNull() {
		MaterialVariantCache<string> cache = new();
		Material baseMat = new() { name = "Base" };

		PrefabRegistryHelper.IsHeadless = true;
		try {
			Assert.Null(cache.GetOrCreate(baseMat, "warm", "Warm", null));
		} finally {
			PrefabRegistryHelper.IsHeadless = false;
		}

		Assert.Null(cache.GetOrCreate(null, "warm", "Warm", null));
	}

	[Fact]
	public void Clear_DestroysCachedMaterialsAndAllowsFreshCreation() {
		PrefabRegistryHelper.IsHeadless = false;
		MaterialVariantCache<int> cache = new();
		Material baseMat = new() { name = "BaseEmissive" };

		Material first = cache.GetOrCreate(baseMat, 0, "Variant0", null);
		Assert.NotNull(first);
		Assert.False(first.Destroyed);

		cache.Clear();

		Assert.True(first.Destroyed);
		Material recreated = cache.GetOrCreate(baseMat, 0, "Variant0", null);
		Assert.NotNull(recreated);
		Assert.NotSame(first, recreated);
	}

	[Fact]
	public void TrackOwnedTexture_SetsHideFlagsAndDestroysOnClear() {
		PrefabRegistryHelper.IsHeadless = false;
		MaterialVariantCache<int> cache = new();
		Material baseMat = new() { name = "BaseLabel" };
		Texture2D ownedTex = new(2, 2);

		Assert.Null(cache.TrackOwnedTexture(null));

		Material mat = cache.GetOrCreate(baseMat, 1, "Label_1", m => {
			Texture2D tracked = cache.TrackOwnedTexture(ownedTex);
			Assert.Same(ownedTex, tracked);
			// Tracking twice should be idempotent.
			Assert.Same(ownedTex, cache.TrackOwnedTexture(ownedTex));
			m.mainTexture = tracked;
		});

		Assert.NotNull(mat);
		Assert.Same(ownedTex, mat.mainTexture);
		Assert.Equal(HideFlags.HideAndDontSave, ownedTex.hideFlags);
		Assert.False(ownedTex.Destroyed);

		cache.Clear();

		Assert.True(mat.Destroyed);
		Assert.True(ownedTex.Destroyed);
	}

	[Fact]
	public void GetOrCreateWithTexture_CachesMaterialAndDisposesPairedTextureOnClear() {
		PrefabRegistryHelper.IsHeadless = false;
		MaterialVariantCache<string> cache = new();
		Material baseMat = new() { name = "BaseDecal" };
		Texture2D createdTex = null;
		int configureCalls = 0;

		Material first = cache.GetOrCreateWithTexture(baseMat, "red", "Decal_Red", m => {
			configureCalls++;
			createdTex = new Texture2D(4, 4);
			m.mainTexture = createdTex;
			return createdTex;
		});
		Material second = cache.GetOrCreateWithTexture(baseMat, "red", "Decal_Red", _ => {
			configureCalls++;
			return new Texture2D(4, 4);
		});
		Material noTex = cache.GetOrCreateWithTexture(baseMat, "plain", "Decal_Plain", null);

		Assert.NotNull(first);
		Assert.Same(first, second);
		Assert.NotNull(noTex);
		Assert.Equal(1, configureCalls);
		Assert.NotNull(createdTex);
		Assert.Equal(HideFlags.HideAndDontSave, createdTex.hideFlags);
		Assert.False(createdTex.Destroyed);

		cache.Clear();

		Assert.True(first.Destroyed);
		Assert.True(noTex.Destroyed);
		Assert.True(createdTex.Destroyed);
	}
}

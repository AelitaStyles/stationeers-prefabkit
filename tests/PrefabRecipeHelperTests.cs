// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using Assets.Scripts.Objects;
using Assets.Scripts.Util;
using Reagents;
using Xunit;

namespace Stationeers.PrefabKit.Tests;

public sealed class PrefabRecipeHelperTests {
	[Fact]
	public void TryInjectRecipe_NullTargetOrEmptyName_ReturnsFalse() {
		Prefab.Registered.Clear();
		DynamicThingRecipeComparable target = new();

		Assert.False(PrefabRecipeHelper.TryInjectRecipe(null, "ItemTest", new Recipe()));
		Assert.False(PrefabRecipeHelper.TryInjectRecipe(target, null, new Recipe()));
		Assert.False(PrefabRecipeHelper.TryInjectRecipe(target, string.Empty, new Recipe()));
		Assert.Empty(target.AddedRecipes);
	}

	[Fact]
	public void TryInjectRecipe_UnknownPrefab_ReturnsFalse() {
		Prefab.Registered.Clear();
		DynamicThingRecipeComparable target = new();

		bool result = PrefabRecipeHelper.TryInjectRecipe(target, "ItemMissing", new Recipe());

		Assert.False(result);
		Assert.Empty(target.AddedRecipes);
	}

	[Fact]
	public void TryInjectRecipe_AlreadyRegisteredInAllRecipes_ReturnsFalse() {
		Prefab.Registered.Clear();
		DynamicThing prefab = new() { name = "ItemExisting" };
		Prefab.Registered["ItemExisting"] = prefab;
		DynamicThingRecipeComparable target = new();
		target.AllRecipes[prefab] = new Recipe();

		bool result = PrefabRecipeHelper.TryInjectRecipe(target, "ItemExisting", new Recipe(), refreshList: true);

		Assert.False(result);
		Assert.Empty(target.AddedRecipes);
		Assert.Equal(0, target.GenerateRecipeListCalls);
	}

	[Fact]
	public void TryInjectRecipe_ValidPrefab_AddsRecipeAndRefreshesOnlyWhenRequestedAndAdded() {
		Prefab.Registered.Clear();
		DynamicThing prefab = new() { name = "ItemSprayerMkII" };
		Prefab.Registered["ItemSprayerMkII"] = prefab;
		Recipe recipe = new() { Label = "MkII" };

		DynamicThingRecipeComparable targetNoRefresh = new() { AddRecipeReturnValue = true };
		Assert.True(PrefabRecipeHelper.TryInjectRecipe(targetNoRefresh, "ItemSprayerMkII", recipe, MachineTier.TierTwo, refreshList: false));
		Assert.Single(targetNoRefresh.AddedRecipes);
		Assert.Equal("ItemSprayerMkII", targetNoRefresh.AddedRecipes[0].PrefabName);
		Assert.Equal(MachineTier.TierTwo, targetNoRefresh.AddedRecipes[0].RecipeTier);
		Assert.Same(recipe, targetNoRefresh.AddedRecipes[0].Recipe);
		Assert.Equal(0, targetNoRefresh.GenerateRecipeListCalls);

		DynamicThingRecipeComparable targetRefresh = new() { AddRecipeReturnValue = true };
		Assert.True(PrefabRecipeHelper.TryInjectRecipe(targetRefresh, "ItemSprayerMkII", recipe, refreshList: true));
		Assert.Equal(1, targetRefresh.GenerateRecipeListCalls);

		DynamicThingRecipeComparable targetRejected = new() { AddRecipeReturnValue = false };
		Assert.False(PrefabRecipeHelper.TryInjectRecipe(targetRejected, "ItemSprayerMkII", recipe, refreshList: true));
		Assert.Equal(0, targetRejected.GenerateRecipeListCalls);
	}
}

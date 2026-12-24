// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using Assets.Scripts;
using Assets.Scripts.Objects;
using Assets.Scripts.Util;
using Reagents;

namespace Stationeers.PrefabKit;

/// <summary>
/// Helpers for injecting custom crafting recipes into Stationeers fabricator
/// <see cref="DynamicThingRecipeComparable"/> tables with duplicate-entry guards.
/// </summary>
public static class PrefabRecipeHelper {
	/// <summary>
	/// Injects <paramref name="recipe"/> for <paramref name="prefabName"/> into <paramref name="target"/>
	/// if the prefab exists and is not already registered, optionally refreshing the sorted recipe list.
	/// Returns <c>true</c> if the recipe was added; <c>false</c> if skipped or rejected.
	/// </summary>
	public static bool TryInjectRecipe(
		DynamicThingRecipeComparable target,
		string prefabName,
		Recipe recipe,
		MachineTier tier = MachineTier.TierOne,
		bool refreshList = false
	) {
		if (target == null || string.IsNullOrEmpty(prefabName)) {
			return false;
		}

		DynamicThing prefab = Prefab.Find<DynamicThing>(prefabName);
		if (prefab == null) {
			return false;
		}

		if (target.AllRecipes != null && target.AllRecipes.ContainsKey(prefab)) {
			return false;
		}

		bool added = target.AddRecipe(new WorldManager.RecipeData {
			PrefabName = prefabName,
			RecipeTier = tier,
			Recipe = recipe
		}, null);

		if (added && refreshList) {
			target.GenerateRecipieList();
		}

		return added;
	}

	/// <summary>
	/// Injects <paramref name="recipe"/> for <paramref name="prefabName"/> into an
	/// <see cref="ItemRecipeComparable"/> table (such as <c>ChemistryStation.RecipeComparable</c>)
	/// if the item prefab exists and is not already registered.
	/// </summary>
	public static bool TryInjectItemRecipe(
		ItemRecipeComparable target,
		string prefabName,
		Recipe recipe,
		MachineTier tier = MachineTier.TierOne
	) {
		if (target == null || string.IsNullOrEmpty(prefabName)) {
			return false;
		}

		Item prefab = Prefab.Find<Item>(prefabName);
		if (prefab == null || (target.AllRecipes != null && target.AllRecipes.ContainsValue(prefab))) {
			return false;
		}

		return target.AddRecipe(new WorldManager.RecipeData {
			PrefabName = prefabName,
			RecipeTier = tier,
			Recipe = recipe
		}, null);
	}

	/// <summary>
	/// Injects <paramref name="recipe"/> for <paramref name="prefabName"/> into <paramref name="target"/>
	/// if not already registered, optionally refreshing the sorted recipe list.
	/// </summary>
	public static void InjectRecipe(
		DynamicThingRecipeComparable target,
		string prefabName,
		Recipe recipe,
		MachineTier tier = MachineTier.TierOne,
		bool refreshList = false
	) {
		TryInjectRecipe(target, prefabName, recipe, tier, refreshList);
	}
}

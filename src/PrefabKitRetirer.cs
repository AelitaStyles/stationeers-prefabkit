// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.Linq;
using Assets.Scripts;
using Assets.Scripts.Inventory;
using Assets.Scripts.Objects;
using Assets.Scripts.Objects.Electrical;
using Assets.Scripts.Objects.Items;
using Assets.Scripts.UI;
using Assets.Scripts.UI.ImGuiUi;
using Assets.Scripts.Util;
using Object = UnityEngine.Object;

namespace Stationeers.PrefabKit;

/// <summary>
/// Retires superseded construction kits or prefabs from spawn, fabricator, and Stationpedia
/// menus while keeping their prefabs registered so existing saves continue to load cleanly.
/// </summary>
public static class PrefabKitRetirer {
	/// <summary>Unity tag used by Stationeers to exclude prefabs from spawn and inventory lists.</summary>
	public const string NotSpawnableTag = "NotSpawnable";

	/// <summary>
	/// Hides <paramref name="retiredKit"/> from the Creative Spawn Menu, fabricator registries,
	/// and Stationpedia, strips its recipe from any supplied <paramref name="fabricators"/>, and
	/// rebinds Stationpedia constructor lookups for its constructables to <paramref name="replacementKit"/>.
	/// </summary>
	public static void RetireKit(
		MultiConstructor retiredKit,
		MultiConstructor replacementKit = null,
		params DynamicThingRecipeComparable[] fabricators
	) {
		if (retiredKit == null) {
			return;
		}

		TagAsNotSpawnable(retiredKit);
		RemoveFromSpawnMenus(retiredKit);
		RemoveFromFabricatorPrefabs(retiredKit.PrefabHash);
		StripFromFabricators(retiredKit.PrefabName, fabricators);
		RebindVariantConstructors(retiredKit, replacementKit);
	}

	/// <summary>
	/// Tags <paramref name="prefab"/> and any matching <c>WorldManager.SourcePrefabs</c> entries
	/// as <see cref="NotSpawnableTag"/> and hides them from Stationpedia.
	/// </summary>
	public static void TagAsNotSpawnable(Thing prefab) {
		if (prefab == null) {
			return;
		}

		prefab.tag = NotSpawnableTag;
		prefab.HideInStationpedia = true;

		List<Thing> sourcePrefabs = WorldManager.Instance != null ? WorldManager.Instance.SourcePrefabs : null;
		if (sourcePrefabs == null) {
			return;
		}

		int targetHash = prefab.PrefabHash;
		foreach (Thing source in sourcePrefabs.Where(s => s != null && s.PrefabHash == targetHash)) {
			source.tag = NotSpawnableTag;
			source.HideInStationpedia = true;
		}
	}

	/// <summary>Removes <paramref name="prefab"/> from the Creative Spawn Menu and inventory prefab lists.</summary>
	public static void RemoveFromSpawnMenus(Thing prefab) {
		if (prefab == null) {
			return;
		}

		int targetHash = prefab.PrefabHash;
		string targetName = prefab.PrefabName;
		string objectName = prefab.name;

		ImguiCreativeSpawnMenu.Spawnable?.RemoveAll(item => MatchesSpawnable(item, targetHash, targetName));
		ImguiCreativeSpawnMenu.Focused?.RemoveAll(item => MatchesSpawnable(item, targetHash, targetName));
		InventoryManager.DynamicThingPrefabs?.RemoveAll(
			name => string.Equals(name, targetName, StringComparison.Ordinal)
				|| string.Equals(name, objectName, StringComparison.Ordinal)
		);
	}

	/// <summary>Removes <paramref name="prefabHash"/> from <see cref="DynamicThing"/> and <see cref="InputPrefabs"/> UI registries.</summary>
	public static void RemoveFromFabricatorPrefabs(int prefabHash) {
		DynamicThing.DynamicThingPrefabs?.RemoveAll(dt => dt != null && dt.PrefabHash == prefabHash);
		if (InputPrefabs.PrefabReferences == null
			|| !InputPrefabs.PrefabReferences.TryGetValue(prefabHash, out PrefabReference prefabRef)) {
			return;
		}

		InputPrefabs.PrefabReferences.Remove(prefabHash);
		InputPrefabs.ActivePrefabReferences?.Remove(prefabHash);
		if (prefabRef != null && prefabRef.gameObject != null) {
			Object.Destroy(prefabRef.gameObject);
		}
	}

	/// <summary>
	/// Strips recipes matching <paramref name="prefabName"/> from <paramref name="comparable"/>'s
	/// recipe dictionaries, optionally refreshing the sorted recipe list.
	/// Returns <c>true</c> if any entry was removed.
	/// </summary>
	public static bool StripRecipeFromComparable(
		DynamicThingRecipeComparable comparable,
		string prefabName,
		bool refreshList = false
	) {
		if (comparable == null || string.IsNullOrEmpty(prefabName)) {
			return false;
		}

		bool removed = RemoveFromRecipeDict(comparable.AllRecipes, key => string.Equals(key.PrefabName, prefabName, StringComparison.Ordinal));
		removed |= RemoveFromRecipeDict(comparable._initialAllRecipes, key => string.Equals(key.PrefabName, prefabName, StringComparison.Ordinal));

		if (removed && refreshList) {
			comparable.GenerateRecipieList();
		}
		return removed;
	}

	/// <summary>
	/// Strips recipes matching <paramref name="prefabHash"/> from <paramref name="comparable"/>'s
	/// recipe dictionaries, optionally refreshing the sorted recipe list.
	/// Returns <c>true</c> if any entry was removed.
	/// </summary>
	public static bool StripRecipeFromComparable(
		DynamicThingRecipeComparable comparable,
		int prefabHash,
		bool refreshList = false
	) {
		if (comparable == null) {
			return false;
		}

		bool removed = RemoveFromRecipeDict(comparable.AllRecipes, key => key.PrefabHash == prefabHash);
		removed |= RemoveFromRecipeDict(comparable._initialAllRecipes, key => key.PrefabHash == prefabHash);

		if (removed && refreshList) {
			comparable.GenerateRecipieList();
		}
		return removed;
	}

	/// <summary>Updates Stationpedia's constructor lookup so <paramref name="variant"/> points to its active kit.</summary>
	public static void RebindConstructorLookup(
		Structure variant,
		MultiConstructor addKit,
		MultiConstructor removeKit = null
	) {
		if (variant == null || ElectronicReader._constructKitLookup == null) {
			return;
		}

		if (!ElectronicReader._constructKitLookup.TryGetValue(variant.PrefabHash, out List<IConstructionKit> kits)
			|| kits == null) {
			if (addKit == null) {
				return;
			}
			kits = new List<IConstructionKit>(1);
			ElectronicReader._constructKitLookup[variant.PrefabHash] = kits;
		}

		if (removeKit != null) {
			kits.Remove(removeKit);
		}
		if (addKit != null && !kits.Contains(addKit)) {
			kits.Add(addKit);
		}
	}

	/// <summary>Strips <paramref name="prefabName"/> from each supplied fabricator and refreshes modified lists.</summary>
	private static void StripFromFabricators(string prefabName, DynamicThingRecipeComparable[] fabricators) {
		if (fabricators == null || string.IsNullOrEmpty(prefabName)) {
			return;
		}

		for (int i = 0; i < fabricators.Length; i++) {
			StripRecipeFromComparable(fabricators[i], prefabName, refreshList: true);
		}
	}

	/// <summary>Rebinds Stationpedia's "Constructed By" lookup for every constructable on <paramref name="retiredKit"/>.</summary>
	private static void RebindVariantConstructors(MultiConstructor retiredKit, MultiConstructor replacementKit) {
		if (retiredKit.Constructables == null) {
			return;
		}

		for (int i = 0; i < retiredKit.Constructables.Count; i++) {
			RebindConstructorLookup(retiredKit.Constructables[i], addKit: replacementKit, removeKit: retiredKit);
		}
	}

	/// <summary>Returns <c>true</c> if <paramref name="item"/> refers to the target prefab by hash or name.</summary>
	private static bool MatchesSpawnable(ICreativeSpawnable item, int targetHash, string targetName) {
		if (item == null) {
			return false;
		}
		if (item is Thing thing && thing.PrefabHash == targetHash) {
			return true;
		}
		return string.Equals(item.SpawnableName, targetName, StringComparison.Ordinal);
	}

	/// <summary>Removes every entry matching <paramref name="predicate"/> from a fabricator recipe dictionary.</summary>
	private static bool RemoveFromRecipeDict(
		Dictionary<DynamicThing, Reagents.Recipe> dict,
		Func<DynamicThing, bool> predicate
	) {
		if (dict == null || dict.Count == 0) {
			return false;
		}

		List<DynamicThing> toRemove = dict.Keys
			.Where(key => key != null && predicate(key))
			.ToList();

		if (toRemove.Count == 0) {
			return false;
		}

		for (int i = 0; i < toRemove.Count; i++) {
			dict.Remove(toRemove[i]);
		}
		return true;
	}
}

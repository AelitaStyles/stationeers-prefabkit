// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System.Collections.Generic;
using Assets.Scripts;
using Assets.Scripts.Objects;
using Assets.Scripts.Objects.Items;
using Assets.Scripts.Objects.Structures;
using Assets.Scripts.UI;
using Reagents;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Stationeers.PrefabKit;

/// <summary>
/// Internal prefab registration and fabricator UI synchronisation helpers backing <see cref="PrefabRegistryHelper"/>.
/// </summary>
internal static class PrefabRegistrationCore {
	internal static MultiConstructor CloneKit(MultiConstructor source, string prefabName, string displayName) {
		if (source == null || string.IsNullOrEmpty(prefabName)) {
			return null;
		}
		return PrefabCloneHelper.CloneDormant(source, prefabName, kit => {
			kit.CustomName = displayName;
			kit.Constructables = new List<Structure>();
			kit.LastSelectedIndex = 0;
		});
	}

	internal static void RegisterDynamicThing(DynamicThing prefab) {
		if (prefab == null) return;
		prefab._originalPrefab = prefab;
		if (!string.IsNullOrEmpty(prefab.CustomName)) {
			PrefabLocalization.EnsureThingRegistered(prefab.PrefabHash, prefab.CustomName);
		}
		if (Prefab.Find<Thing>(prefab.PrefabName) == null) {
			Prefab.RegisterExisting(prefab);
		}
		RegisterSourcePrefab(prefab);

		if (DynamicThing.DynamicThingPrefabs is { } dynamicPrefabs) {
			if (!dynamicPrefabs.Contains(prefab)) {
				dynamicPrefabs.Add(prefab);
			}
			dynamicPrefabs.Sort((x, y) => x.CompareTo(y));
		}

		if (prefab is Cartridge cartridge
			&& Cartridge.AllCartridgePrefabs is { } cartridgePrefabs
			&& !cartridgePrefabs.Contains(cartridge)) {
			cartridgePrefabs.Add(cartridge);
		}
	}

	internal static void RegisterCraftableDynamicThing(DynamicThing prefab, MachineTier tier, Sprite thumbnail) {
		if (prefab == null) return;
		prefab.RecipeTier = tier;
		RegisterDynamicThing(prefab);
		EnsureInputPrefabsEntry(prefab, thumbnail != null ? thumbnail : prefab.Thumbnail);
	}

	internal static void RegisterSourcePrefab(Thing prefab) {
		if (prefab == null || WorldManager.Instance == null || WorldManager.Instance.SourcePrefabs == null) return;
		if (!WorldManager.Instance.SourcePrefabs.Contains(prefab)) {
			WorldManager.Instance.SourcePrefabs.Add(prefab);
		}
	}

	internal static void RegisterStructurePrefab(Structure structure) {
		if (structure == null) return;
		structure._originalPrefab = structure;
		if (!string.IsNullOrEmpty(structure.CustomName)) {
			PrefabLocalization.EnsureThingRegistered(structure.PrefabHash, structure.CustomName);
		}
		if (Prefab.Find<Thing>(structure.PrefabName) == null) {
			Prefab.RegisterExisting(structure);
		}
		RegisterSourcePrefab(structure);
	}

	internal static void EnsureInputPrefabsEntry(DynamicThing prefab, Sprite thumbnail) {
		if (PrefabRegistryHelper.IsHeadless || prefab == null || !IsInputPrefabsReady()) {
			return;
		}

		Sprite effectiveThumb = thumbnail != null ? thumbnail : prefab.Thumbnail;
		if (InputPrefabs.PrefabReferences.ContainsKey(prefab.PrefabHash)) {
			SyncInputPrefabsThumbnail(prefab.PrefabHash, effectiveThumb);
			return;
		}
		if (!InputPrefabs.Instance._transformLookup.TryGetValue(prefab.SortingClass, out RectTransform parent) || parent == null) {
			return;
		}

		PrefabReference prefabRef = Object.Instantiate(InputPrefabs.Instance.PrefabReference, parent);
		Recipe recipe = InputPrefabs.Fabricator != null
			? InputPrefabs.Fabricator.GetRecipeSafe(prefab)
			: Recipe.INVALID;
		prefabRef.SetPrefab(prefab, recipe);
		prefabRef.SetVisible(false);
		InputPrefabs.PrefabReferences.Add(prefabRef.PrefabHash, prefabRef);
		SyncInputPrefabsThumbnail(prefab.PrefabHash, effectiveThumb);
	}

	private static bool IsInputPrefabsReady() =>
		InputPrefabs.Instance != null
		&& InputPrefabs.Instance.PrefabReference != null
		&& InputPrefabs.Instance._transformLookup != null
		&& InputPrefabs.PrefabReferences != null
		&& InputPrefabs.PrefabReferences.Count > 0;

	internal static void SyncInputPrefabsThumbnail(int prefabHash, Sprite thumbnail) {
		if (PrefabRegistryHelper.IsHeadless || thumbnail == null || InputPrefabs.PrefabReferences == null) {
			return;
		}
		if (InputPrefabs.PrefabReferences.TryGetValue(prefabHash, out PrefabReference prefabRef)
			&& prefabRef != null
			&& prefabRef.Thumbnail != null) {
			prefabRef.Thumbnail.sprite = thumbnail;
		}
	}

	internal static bool AttachConstructable(MultiConstructor targetKit, Structure variant) {
		if (targetKit == null || variant == null) {
			return false;
		}
		if (variant.BuildStates != null && variant.BuildStates.Count > 0 && variant.BuildStates[0]?.Tool != null) {
			variant.BuildStates[0].Tool.ToolEntry = targetKit;
		}
		targetKit.Constructables ??= new List<Structure>();
		if (!targetKit.Constructables.Contains(variant)) {
			targetKit.Constructables.Add(variant);
			return true;
		}
		return false;
	}

	internal static bool DetachConstructable(MultiConstructor sourceKit, Structure variant) {
		if (sourceKit == null || sourceKit.Constructables == null || variant == null) {
			return false;
		}
		return sourceKit.Constructables.Remove(variant);
	}

	internal static int MergeConstructables(MultiConstructor sourceKit, MultiConstructor targetKit) {
		if (sourceKit == null || sourceKit.Constructables == null || targetKit == null) {
			return 0;
		}
		int merged = 0;
		for (int i = 0; i < sourceKit.Constructables.Count; i++) {
			if (AttachConstructable(targetKit, sourceKit.Constructables[i])) {
				merged++;
			}
		}
		return merged;
	}
}

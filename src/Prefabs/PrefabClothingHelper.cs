// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using CharacterCustomisation.Clothing;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Stationeers.PrefabKit;

/// <summary>
/// Helpers for re-texturing cloned equipment hierarchies and cloning worn
/// <see cref="ClothingItem"/> meshes without mutating vanilla clothing prefabs.
/// Tracked objects are automatically disposed by <see cref="PrefabCloneHelper.Reset"/>.
/// </summary>
public static class PrefabClothingHelper {
	private static GameObject _wornClothingHolder;
	private static readonly List<Object> TrackedAssets = new();

	/// <summary>Tracks a runtime Unity asset for disposal on <see cref="Reset"/>.</summary>
	public static void TrackAsset(Object asset) {
		if (asset != null) {
			TrackedAssets.Add(asset);
		}
	}

	/// <summary>
	/// Clones matching materials on all <see cref="Renderer"/> components under <paramref name="root"/>
	/// and assigns <paramref name="texture"/> to <c>mainTexture</c>.
	/// </summary>
	public static void ApplyTextureToHierarchy(
		GameObject root,
		Texture2D texture,
		string materialHint,
		bool fallbackIndexZero = false
	) {
		if (PrefabRegistryHelper.IsHeadless || root == null || texture == null) {
			return;
		}

		Renderer[] renderers = root.GetComponentsInChildren<Renderer>(includeInactive: true);
		for (int i = 0; i < renderers.Length; i++) {
			Renderer r = renderers[i];
			bool matched = ReplaceRendererMaterials(r, texture, (mat, _) => MatchesMaterialHint(mat, materialHint));
			if (!matched && fallbackIndexZero) {
				ReplaceRendererMaterials(r, texture, (_, idx) => idx == 0);
			}
		}
	}

	/// <summary>
	/// Clones and re-textures non-skin materials on a <see cref="ClothingItem"/>'s worn
	/// <see cref="SkinnedMeshRenderer"/> in place.
	/// </summary>
	public static void ReplaceClothingItemTextureInPlace(ClothingItem item, Texture2D texture) {
		if (PrefabRegistryHelper.IsHeadless || item == null || item.SkinnedMeshRenderer == null || texture == null) {
			return;
		}

		int skinIndex = item.SkinMaterialIndex;
		ReplaceRendererMaterials(item.SkinnedMeshRenderer, texture, (_, idx) => idx != skinIndex);
	}

	/// <summary>
	/// Clones <paramref name="sourceItem"/> and its worn <see cref="SkinnedMeshRenderer"/> under a
	/// hidden dormant root, applying <paramref name="texture"/> to matching non-skin materials so
	/// variant clothing never mutates the vanilla source item.
	/// </summary>
	public static ClothingItem CloneClothingItemWithTexture(
		ClothingItem sourceItem,
		string cloneName,
		Texture2D texture,
		params string[] materialHints
	) {
		if (sourceItem == null) {
			return null;
		}

		ClothingItem itemClone = Object.Instantiate(sourceItem);
		itemClone.name = cloneName;
		TrackedAssets.Add(itemClone);

		if (PrefabRegistryHelper.IsHeadless || sourceItem.SkinnedMeshRenderer == null || texture == null) {
			return itemClone;
		}

		Transform holder = EnsureWornClothingHolder();
		GameObject smrGo = Object.Instantiate(sourceItem.SkinnedMeshRenderer.gameObject, holder, false);
		smrGo.name = cloneName + "_Mesh";

		SkinnedMeshRenderer smr = smrGo.GetComponent<SkinnedMeshRenderer>();
		if (smr != null) {
			int skinIndex = itemClone.SkinMaterialIndex;
			bool matched = materialHints != null && materialHints.Length > 0
				&& ReplaceRendererMaterials(smr, texture, (mat, idx) => idx != skinIndex && MatchesAnyHint(mat, materialHints));
			if (!matched) {
				ReplaceRendererMaterials(smr, texture, (_, idx) => idx != skinIndex);
			}
			itemClone.SkinnedMeshRenderer = smr;
		}

		return itemClone;
	}

	/// <summary>Disposes all tracked runtime materials, cloned clothing items, and the worn-mesh holder.</summary>
	public static void Reset() {
		for (int i = 0; i < TrackedAssets.Count; i++) {
			if (TrackedAssets[i] != null) {
				Object.Destroy(TrackedAssets[i]);
			}
		}
		TrackedAssets.Clear();

		if (_wornClothingHolder != null) {
			Object.Destroy(_wornClothingHolder);
			_wornClothingHolder = null;
		}
	}

	private static Transform EnsureWornClothingHolder() {
		if (_wornClothingHolder != null) {
			return _wornClothingHolder.transform;
		}

		_wornClothingHolder = new GameObject("StationeersPrefabKit_WornClothingPrefabs");
		_wornClothingHolder.SetActive(false);
		Object.DontDestroyOnLoad(_wornClothingHolder);
		return _wornClothingHolder.transform;
	}

	private static bool ReplaceRendererMaterials(Renderer renderer, Texture2D texture, Func<Material, int, bool> predicate) {
		Material[] shared = renderer.sharedMaterials;
		if (shared == null || shared.Length == 0) {
			return false;
		}

		bool changed = false;
		Material[] updated = new Material[shared.Length];
		for (int i = 0; i < shared.Length; i++) {
			Material mat = shared[i];
			if (mat != null && predicate(mat, i)) {
				Material clone = new(mat) {
					name = $"{mat.name}_{texture.name}",
					hideFlags = HideFlags.HideAndDontSave,
					mainTexture = texture
				};
				TrackedAssets.Add(clone);
				updated[i] = clone;
				changed = true;
			} else {
				updated[i] = mat;
			}
		}

		if (changed) {
			renderer.sharedMaterials = updated;
		}
		return changed;
	}

	private static bool MatchesAnyHint(Material mat, string[] hints) {
		for (int i = 0; i < hints.Length; i++) {
			if (MatchesMaterialHint(mat, hints[i])) {
				return true;
			}
		}
		return false;
	}

	private static bool MatchesMaterialHint(Material mat, string hint) {
		if (mat == null || string.IsNullOrEmpty(hint)) {
			return false;
		}
		if (!string.IsNullOrEmpty(mat.name) && mat.name.IndexOf(hint, StringComparison.OrdinalIgnoreCase) >= 0) {
			return true;
		}
		Texture mainTex = mat.HasProperty("_MainTex") ? mat.mainTexture : null;
		return mainTex != null
			&& !string.IsNullOrEmpty(mainTex.name)
			&& mainTex.name.IndexOf(hint, StringComparison.OrdinalIgnoreCase) >= 0;
	}
}

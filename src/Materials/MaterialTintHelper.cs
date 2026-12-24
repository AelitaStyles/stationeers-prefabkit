// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using UnityEngine;

namespace Stationeers.PrefabKit;

/// <summary>
/// Helpers for applying cached, <see cref="HideFlags.HideAndDontSave"/> colour tints to cloned
/// prefab renderer hierarchies via <see cref="MaterialVariantCache{TKey}"/>.
/// </summary>
public static class MaterialTintHelper {
	/// <summary>
	/// Replaces each renderer's <c>sharedMaterials</c> under <paramref name="root"/> with a cached
	/// variant whose <c>_Color</c> is blended towards <paramref name="tint"/> by <paramref name="blend"/>.
	/// Note: <paramref name="cache"/> is keyed by <c>(Material, Color32)</c>, so callers using
	/// distinct <paramref name="blend"/> factors should use separate caches.
	/// </summary>
	public static void ApplyColorTint(
		GameObject root,
		Color tint,
		MaterialVariantCache<Color32> cache,
		float blend = 0.72f
	) {
		if (PrefabRegistryHelper.IsHeadless || root == null || cache == null) {
			return;
		}

		Color32 key = tint;
		Renderer[] renderers = root.GetComponentsInChildren<Renderer>(includeInactive: true);
		for (int i = 0; i < renderers.Length; i++) {
			Material[] mats = renderers[i].sharedMaterials;
			if (mats == null || mats.Length == 0) {
				continue;
			}
			Material[] tinted = new Material[mats.Length];
			for (int m = 0; m < mats.Length; m++) {
				Material src = mats[m];
				if (src == null) {
					continue;
				}
				tinted[m] = cache.GetOrCreate(src, key, $"{src.name}_Tint", copy => {
					if (copy.HasProperty("_Color")) {
						copy.color = Color.Lerp(copy.color, tint, blend);
					}
				});
			}
			renderers[i].sharedMaterials = tinted;
		}
	}
}

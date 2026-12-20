// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Stationeers.PrefabKit;

/// <summary>
/// Destruction helpers for mod-owned texture and sprite caches cleared on <c>Prefab.Clear</c> or shutdown.
/// </summary>
public static class PrefabCacheCleanup {
	/// <summary>
	/// Destroys all non-null <see cref="Texture2D"/> values in <paramref name="cache"/> and clears the dictionary.
	/// </summary>
	public static void DestroyAndClear<TKey>(Dictionary<TKey, Texture2D> cache) {
		if (cache == null) return;
		foreach (Texture2D tex in cache.Values.Where(static t => t != null)) {
			Object.Destroy(tex);
		}
		cache.Clear();
	}

	/// <summary>
	/// Destroys all non-null <see cref="Sprite"/> values (and optionally their backing textures) in <paramref name="cache"/>
	/// and clears the dictionary.
	/// </summary>
	public static void DestroyAndClear<TKey>(Dictionary<TKey, Sprite> cache, bool destroyTextures = true) {
		if (cache == null) return;
		foreach (Sprite sprite in cache.Values.Where(static s => s != null)) {
			if (destroyTextures && sprite.texture != null) {
				Object.Destroy(sprite.texture);
			}
			Object.Destroy(sprite);
		}
		cache.Clear();
	}

	/// <summary>
	/// Destroys all non-null <see cref="Texture2D"/> items in <paramref name="textures"/> and clears the collection.
	/// </summary>
	public static void DestroyAndClear(ICollection<Texture2D> textures) {
		if (textures == null) return;
		foreach (Texture2D tex in textures.Where(static t => t != null)) {
			Object.Destroy(tex);
		}
		textures.Clear();
	}
}

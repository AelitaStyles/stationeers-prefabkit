// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Stationeers.PrefabKit;

/// <summary>
/// Destruction helpers for mod-owned Unity asset caches cleared on <c>Prefab.Clear</c> or shutdown.
/// </summary>
public static class PrefabCacheCleanup {
	/// <summary>Destroys <paramref name="asset"/> if non-null and clears the reference.</summary>
	public static void DestroyAndNull<T>(ref T asset) where T : Object {
		if (asset != null) {
			Object.Destroy(asset);
			asset = null;
		}
	}

	/// <summary>
	/// Destroys all non-null <typeparamref name="TValue"/> entries in <paramref name="cache"/> and clears the dictionary.
	/// </summary>
	public static void DestroyAndClear<TKey, TValue>(Dictionary<TKey, TValue> cache) where TValue : Object {
		if (cache == null) return;
		foreach (TValue asset in cache.Values) {
			if (asset == null) continue;
			Object.Destroy(asset);
		}
		cache.Clear();
	}

	/// <summary>
	/// Destroys all non-null <see cref="Sprite"/> values (and optionally their backing textures) in <paramref name="cache"/>
	/// and clears the dictionary.
	/// </summary>
	public static void DestroyAndClear<TKey>(Dictionary<TKey, Sprite> cache, bool destroyTextures = true) {
		if (cache == null) return;
		foreach (Sprite sprite in cache.Values) {
			if (sprite == null) continue;
			if (destroyTextures && sprite.texture != null) {
				Object.Destroy(sprite.texture);
			}
			Object.Destroy(sprite);
		}
		cache.Clear();
	}

	/// <summary>
	/// Destroys all non-null <typeparamref name="T"/> assets in <paramref name="items"/> and clears the collection.
	/// </summary>
	public static void DestroyAndClear<T>(ICollection<T> items) where T : Object {
		if (items == null) return;
		foreach (T item in items) {
			if (item == null) continue;
			Object.Destroy(item);
		}
		items.Clear();
	}
}

// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Stationeers.PrefabKit;

/// <summary>
/// Caches cloned <see cref="Material"/> variants keyed by <c>(BaseMaterial, TKey)</c> along with
/// any paired owned <see cref="Texture2D"/> instances, marking each owned asset
/// <see cref="HideFlags.HideAndDontSave"/> and destroying all cached instances on
/// <see cref="Clear"/> (typically wired to <c>Prefab.Clear</c> and plugin shutdown).
/// </summary>
public sealed class MaterialVariantCache<TKey> {
	private readonly Dictionary<(Material BaseMaterial, TKey VariantKey), Material> _cache = new();
	private readonly List<Texture2D> _ownedTextures = new();

	/// <summary>
	/// Returns a cached variant for <c>(baseMaterial, variantKey)</c>, or clones
	/// <paramref name="baseMaterial"/>, invokes <paramref name="configure"/>, and caches the result.
	/// Returns <c>null</c> on headless servers or when <paramref name="baseMaterial"/> is <c>null</c>.
	/// </summary>
	public Material GetOrCreate(
		Material baseMaterial,
		TKey variantKey,
		string variantName,
		Action<Material> configure
	) {
		if (PrefabRegistryHelper.IsHeadless || baseMaterial == null) {
			return null;
		}

		var cacheKey = (baseMaterial, variantKey);
		if (_cache.TryGetValue(cacheKey, out Material cached) && cached != null) {
			return cached;
		}

		Material clone = new(baseMaterial) {
			name = string.IsNullOrEmpty(variantName) ? baseMaterial.name : variantName,
			hideFlags = HideFlags.HideAndDontSave
		};
		configure?.Invoke(clone);
		_cache[cacheKey] = clone;
		return clone;
	}

	/// <summary>
	/// Returns a cached variant for <c>(baseMaterial, variantKey)</c>, or clones
	/// <paramref name="baseMaterial"/>, invokes <paramref name="configure"/>, and tracks any
	/// returned <see cref="Texture2D"/> for disposal on <see cref="Clear"/>.
	/// Returns <c>null</c> on headless servers or when <paramref name="baseMaterial"/> is <c>null</c>.
	/// </summary>
	public Material GetOrCreateWithTexture(
		Material baseMaterial,
		TKey variantKey,
		string variantName,
		Func<Material, Texture2D> configure
	) => GetOrCreate(
		baseMaterial,
		variantKey,
		variantName,
		configure != null ? mat => TrackOwnedTexture(configure(mat)) : null
	);

	/// <summary>
	/// Registers an owned <see cref="Texture2D"/> created alongside a cached material so it is
	/// marked <see cref="HideFlags.HideAndDontSave"/> and destroyed on <see cref="Clear"/>.
	/// Returns <paramref name="texture"/> for fluent assignment, or <c>null</c> when <c>null</c>.
	/// </summary>
	public Texture2D TrackOwnedTexture(Texture2D texture) {
		if (texture == null) {
			return null;
		}

		texture.hideFlags = HideFlags.HideAndDontSave;
		if (!_ownedTextures.Contains(texture)) {
			_ownedTextures.Add(texture);
		}
		return texture;
	}

	/// <summary>Returns <c>true</c> if <paramref name="material"/> is a cached variant owned by this cache.</summary>
	public bool ContainsMaterial(Material material) {
		return material != null && _cache.Values.Any(cached => cached == material);
	}

	/// <summary>Destroys all cached material clones and tracked owned textures, then clears the cache.</summary>
	public void Clear() {
		foreach (Material mat in _cache.Values.Where(static mat => mat != null)) {
			Object.Destroy(mat);
		}
		_cache.Clear();

		foreach (Texture2D tex in _ownedTextures.Where(static tex => tex != null)) {
			Object.Destroy(tex);
		}
		_ownedTextures.Clear();
	}
}

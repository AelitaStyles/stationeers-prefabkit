// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using Assets.Scripts;
using Assets.Scripts.Objects;
using Reagents;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Stationeers.PrefabKit;

/// <summary>
/// High-level helper for cloning vanilla <see cref="DynamicThing"/> prefabs with optional
/// PCB HSV accent recolours, off-screen rendered thumbnails, and craftable prefab registration.
/// </summary>
public static class PrefabCloneHelper {
	/// <summary>
	/// Clones <paramref name="sourceName"/> into a new <typeparamref name="T"/> prefab under
	/// <see cref="Prefab.PrefabsGameObject"/>, recolours and renders a thumbnail on clients,
	/// and registers it as a craftable <see cref="DynamicThing"/>.
	/// </summary>
	public static T CloneAndRegister<T>(
		string sourceName,
		string prefabName,
		int prefabHash,
		string displayName,
		float targetAccentHue,
		string thumbnailName,
		out Sprite generatedThumbnail,
		Action<T> configure = null,
		MachineTier tier = MachineTier.TierOne
	) where T : DynamicThing {
		generatedThumbnail = null;

		T source = Prefab.Find<T>(sourceName);
		if (source == null || Prefab.PrefabsGameObject == null) {
			return null;
		}

		GameObject go = Object.Instantiate(source.gameObject, Prefab.PrefabsGameObject.transform);
		go.name = prefabName;

		T cloned = go.GetComponent<T>();
		if (cloned == null) {
			Object.DestroyImmediate(go);
			return null;
		}

		cloned.PrefabName = prefabName;
		cloned.PrefabHash = prefabHash;
		cloned.CustomName = displayName;

		configure?.Invoke(cloned);

		if (!PrefabRegistryHelper.IsHeadless) {
			PrefabTextureHelper.ApplyPcbAccentRecolour(go, targetAccentHue);
			Sprite thumb = PrefabThumbnailRenderer.RenderSprite(
				cloned,
				padRatio: 0.06f,
				renderSize: 256,
				spriteName: thumbnailName,
				trackForReset: true,
				softShadows: false,
				ambientLight: new Color(0.24f, 0.25f, 0.28f)
			) ?? source.Thumbnail;
			if (thumb != null) {
				generatedThumbnail = thumb;
				cloned.Thumbnail = thumb;
				cloned.Thumbnails = new[] { thumb };
			}
		}

		PrefabRegistryHelper.RegisterCraftableDynamicThing(cloned, tier, generatedThumbnail);
		return cloned;
	}

	/// <summary>
	/// Inserts a <see cref="Assets.Scripts.UI.PrefabReference"/> entry into the fabricator UI list if already built.
	/// </summary>
	public static void EnsureInputPrefabsEntry(DynamicThing prefab, Sprite thumbnail) =>
		PrefabRegistryHelper.EnsureInputPrefabsEntry(prefab, thumbnail);

	/// <summary>
	/// Copies <paramref name="thumbnail"/> onto an existing <see cref="Assets.Scripts.UI.InputPrefabs"/> entry.
	/// </summary>
	public static void SyncThumbnail(int prefabHash, Sprite thumbnail) =>
		PrefabRegistryHelper.SyncInputPrefabsThumbnail(prefabHash, thumbnail);

	/// <summary>
	/// Disposes tracked PrefabKit materials, textures, and thumbnail sprites on <see cref="Prefab.Clear"/>.
	/// </summary>
	public static void Reset() {
		PrefabThumbnailRenderer.Reset();
		PrefabTextureHelper.Reset();
	}
}

// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using Assets.Scripts.Objects;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Stationeers.PrefabKit;

/// <summary>
/// Renders alpha-cropped 3D inventory, fabricator, and Stationpedia thumbnails for custom prefabs
/// using an isolated off-screen camera on layer 30 with automatic scene-light masking and state restore.
/// </summary>
public static class PrefabThumbnailRenderer {
	private static readonly List<Texture2D> _createdTextures = new();
	private static readonly List<Sprite> _createdSprites = new();
	private static readonly List<Thing> _trackedPrefabs = new();

	/// <summary>
	/// Renders an alpha-cropped 3D thumbnail sprite from only <paramref name="target"/>'s enabled meshes.
	/// Returns <c>null</c> on headless servers or if rendering fails.
	/// </summary>
	public static Sprite RenderSprite(
		Thing target,
		Vector3? viewDir = null,
		float cameraRollDeg = 0f,
		float padRatio = 0.05f,
		int renderSize = 256,
		string spriteName = null,
		bool trackForReset = false,
		bool softShadows = false,
		Color? ambientLight = null,
		Func<Material, Material> materialOverride = null,
		float keyLightIntensity = 1.18f
	) {
		if (target == null || PrefabRegistryHelper.IsHeadless) return null;

		try {
			Texture2D tex = ThumbnailRenderPipeline.RenderThumbnailTexture(
				target,
				viewDir ?? new Vector3(-0.48f, 0.36f, 0.80f),
				cameraRollDeg,
				padRatio,
				renderSize,
				softShadows,
				ambientLight ?? new Color(0.20f, 0.21f, 0.24f),
				materialOverride,
				keyLightIntensity
			);
			if (tex == null) return null;

			Sprite sprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
			if (!string.IsNullOrEmpty(spriteName)) {
				sprite.name = spriteName;
			}
			if (trackForReset) {
				tex.hideFlags = HideFlags.HideAndDontSave;
				sprite.hideFlags = HideFlags.HideAndDontSave;
				_createdTextures.Add(tex);
				_createdSprites.Add(sprite);
			}
			return sprite;
		} catch (Exception) {
			return null;
		}
	}

	/// <summary>
	/// Renders and assigns a 3D thumbnail sprite to <paramref name="prefab"/> using declarative <paramref name="options"/>.
	/// </summary>
	public static Sprite AssignRenderedThumbnail(Thing prefab, ThumbnailRenderOptions options) {
		ThumbnailRenderOptions opts = options ?? new ThumbnailRenderOptions();
		return AssignRenderedThumbnailCore(
			prefab,
			opts.ViewDir,
			opts.CameraRollDeg,
			opts.PadRatio,
			opts.RenderSize,
			opts.SoftShadows,
			opts.AmbientLight,
			opts.FallbackSource,
			opts.MaterialOverride,
			opts.KeyLightIntensity
		);
	}

	/// <summary>
	/// Renders and assigns a 3D thumbnail sprite to <paramref name="prefab"/>, tracks it for
	/// <see cref="SyncAllInputPrefabsThumbnails"/>, and syncs any existing fabricator UI entry.
	/// </summary>
	public static Sprite AssignRenderedThumbnail(
		Thing prefab,
		Vector3? viewDir = null,
		float cameraRollDeg = 0f,
		float padRatio = 0.04f,
		int renderSize = 512,
		bool softShadows = true,
		Color? ambientLight = null,
		Thing fallbackSource = null,
		float keyLightIntensity = 1.18f
	) =>
		AssignRenderedThumbnailCore(
			prefab,
			viewDir,
			cameraRollDeg,
			padRatio,
			renderSize,
			softShadows,
			ambientLight,
			fallbackSource,
			materialOverride: null,
			keyLightIntensity
		);

	/// <summary>
	/// Renders and assigns a 3D thumbnail sprite to <paramref name="prefab"/> with a per-material
	/// render override callback, tracks it for <see cref="SyncAllInputPrefabsThumbnails"/>, and
	/// syncs any existing fabricator UI entry.
	/// </summary>
	public static Sprite AssignRenderedThumbnail(
		Thing prefab,
		Func<Material, Material> materialOverride,
		Vector3? viewDir = null,
		float cameraRollDeg = 0f,
		float padRatio = 0.04f,
		int renderSize = 512,
		bool softShadows = true,
		Color? ambientLight = null,
		Thing fallbackSource = null,
		float keyLightIntensity = 1.18f
	) =>
		AssignRenderedThumbnailCore(
			prefab,
			viewDir,
			cameraRollDeg,
			padRatio,
			renderSize,
			softShadows,
			ambientLight,
			fallbackSource,
			materialOverride,
			keyLightIntensity
		);

	private static Sprite AssignRenderedThumbnailCore(
		Thing prefab,
		Vector3? viewDir,
		float cameraRollDeg,
		float padRatio,
		int renderSize,
		bool softShadows,
		Color? ambientLight,
		Thing fallbackSource,
		Func<Material, Material> materialOverride,
		float keyLightIntensity
	) {
		if (prefab == null || PrefabRegistryHelper.IsHeadless) return null;
		if (!_trackedPrefabs.Contains(prefab)) {
			_trackedPrefabs.Add(prefab);
		}

		Sprite sprite = RenderSprite(
			prefab,
			viewDir,
			cameraRollDeg,
			padRatio,
			renderSize,
			spriteName: $"{prefab.PrefabName}_Thumb",
			trackForReset: true,
			softShadows: softShadows,
			ambientLight: ambientLight ?? new Color(0.14f, 0.14f, 0.16f),
			materialOverride: materialOverride,
			keyLightIntensity: keyLightIntensity
		);
		if (sprite != null) {
			prefab.Thumbnail = sprite;
			prefab.Thumbnails = new[] { sprite };
			PrefabRegistryHelper.SyncInputPrefabsThumbnail(prefab);
		} else if (fallbackSource != null && fallbackSource.Thumbnail != null) {
			prefab.Thumbnail = fallbackSource.Thumbnail;
			prefab.Thumbnails = new[] { fallbackSource.Thumbnail };
			PrefabRegistryHelper.SyncInputPrefabsThumbnail(prefab);
		}
		return sprite;
	}

	/// <summary>
	/// Re-applies rendered sprites for all tracked custom prefabs once fabricator UI entries exist.
	/// </summary>
	public static void SyncAllInputPrefabsThumbnails() {
		if (PrefabRegistryHelper.IsHeadless) return;
		for (int i = 0; i < _trackedPrefabs.Count; i++) {
			PrefabRegistryHelper.SyncInputPrefabsThumbnail(_trackedPrefabs[i]);
		}
	}

	/// <summary>
	/// Destroys all tracked thumbnail sprites and textures and clears tracked prefabs on <see cref="Prefab.Clear"/>.
	/// </summary>
	public static void Reset() {
		PrefabCacheCleanup.DestroyAndClear(_createdSprites);
		PrefabCacheCleanup.DestroyAndClear(_createdTextures);
		_trackedPrefabs.Clear();
	}
}

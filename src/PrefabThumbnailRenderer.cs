// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using Assets.Scripts.Objects;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Stationeers.PrefabKit;

/// <summary>
/// Renders alpha-cropped 3D inventory, fabricator, and Stationpedia thumbnails for custom prefabs
/// using an isolated off-screen camera on layer 30 with automatic scene-light masking and state restore.
/// </summary>
public static class PrefabThumbnailRenderer {
	private const int PreviewLayer = 30;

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
		Func<Material, Material> materialOverride = null
	) {
		if (target == null || PrefabRegistryHelper.IsHeadless) return null;

		try {
			Texture2D tex = RenderTextureInternal(
				target,
				viewDir ?? new Vector3(-0.48f, 0.36f, 0.80f),
				cameraRollDeg,
				padRatio,
				renderSize,
				softShadows,
				ambientLight ?? new Color(0.20f, 0.21f, 0.24f),
				materialOverride
			);
			if (tex == null) return null;

			Sprite sprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
			if (!string.IsNullOrEmpty(spriteName)) {
				sprite.name = spriteName;
			}
			if (trackForReset) {
				_createdTextures.Add(tex);
				_createdSprites.Add(sprite);
			}
			return sprite;
		} catch (Exception) {
			return null;
		}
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
		Color? ambientLight = null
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
			ambientLight: ambientLight ?? new Color(0.14f, 0.14f, 0.16f)
		);
		if (sprite != null) {
			prefab.Thumbnail = sprite;
			prefab.Thumbnails = new[] { sprite };
			PrefabRegistryHelper.SyncInputPrefabsThumbnail(prefab);
		}
		return sprite;
	}

	/// <summary>
	/// Re-applies rendered sprites for all tracked custom prefabs once fabricator UI entries exist.
	/// </summary>
	public static void SyncAllInputPrefabsThumbnails() {
		for (int i = 0; i < _trackedPrefabs.Count; i++) {
			PrefabRegistryHelper.SyncInputPrefabsThumbnail(_trackedPrefabs[i]);
		}
	}

	/// <summary>
	/// Destroys all tracked thumbnail sprites and textures and clears tracked prefabs on <see cref="Prefab.Clear"/>.
	/// </summary>
	public static void Reset() {
		for (int i = 0; i < _createdSprites.Count; i++) {
			if (_createdSprites[i] != null) {
				Object.Destroy(_createdSprites[i]);
			}
		}
		_createdSprites.Clear();

		for (int i = 0; i < _createdTextures.Count; i++) {
			if (_createdTextures[i] != null) {
				Object.Destroy(_createdTextures[i]);
			}
		}
		_createdTextures.Clear();
		_trackedPrefabs.Clear();
	}

	/// <summary>
	/// Renders <paramref name="prefab"/> on an isolated layer-30 stage and returns an alpha-cropped RGBA32 texture.
	/// </summary>
	private static Texture2D RenderTextureInternal(
		Thing prefab,
		Vector3 viewDir,
		float cameraRollDeg,
		float padRatio,
		int size,
		bool softShadows,
		Color ambientLight,
		Func<Material, Material> materialOverride
	) {
		if (!TryBuildMeshOnlyStage(prefab, PreviewLayer, materialOverride, out GameObject stage, out Bounds worldBounds)) {
			return null;
		}

		GameObject camGo = null;
		Camera cam = null;
		GameObject keyLightGo = null;
		List<(Light light, int prevMask)> maskedLights = new();
		RenderTexture rt = null;
		RenderTexture prevRt = RenderTexture.active;
		AmbientMode prevAmbientMode = RenderSettings.ambientMode;
		Color prevAmbientLight = RenderSettings.ambientLight;
		float prevReflectionIntensity = RenderSettings.reflectionIntensity;
		Texture2D rawTex = null;

		try {
			camGo = new GameObject("PrefabKit_ThumbCam");
			cam = camGo.AddComponent<Camera>();
			cam.enabled = false;
			cam.cullingMask = 1 << PreviewLayer;
			cam.clearFlags = CameraClearFlags.SolidColor;
			cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
			cam.orthographic = false;
			cam.fieldOfView = 32f;
			cam.allowMSAA = true;
			cam.allowHDR = false;
			cam.nearClipPlane = 0.01f;
			cam.farClipPlane = 20f;

			Vector3 dir = viewDir.sqrMagnitude > 0.001f ? viewDir.normalized : new Vector3(-0.48f, 0.36f, 0.80f).normalized;
			float radius = Mathf.Max(0.01f, worldBounds.extents.magnitude);
			float dist = radius / Mathf.Sin(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.18f;
			camGo.transform.position = worldBounds.center + dir * dist;
			camGo.transform.LookAt(worldBounds.center, Vector3.up);
			if (Mathf.Abs(cameraRollDeg) > 0.01f) {
				camGo.transform.Rotate(0f, 0f, cameraRollDeg, Space.Self);
			}

			keyLightGo = new GameObject("PrefabKit_ThumbKeyLight");
			Light keyLight = keyLightGo.AddComponent<Light>();
			keyLight.type = LightType.Directional;
			keyLight.color = new Color(1f, 0.98f, 0.95f);
			keyLight.intensity = 1.18f;
			keyLight.shadows = softShadows ? LightShadows.Soft : LightShadows.None;
			keyLight.shadowStrength = 0.85f;
			keyLight.cullingMask = 1 << PreviewLayer;
			keyLightGo.transform.rotation = Quaternion.LookRotation(
				(worldBounds.center - camGo.transform.position + new Vector3(0.4f, -0.5f, 0.1f)).normalized);

			int layerBit = 1 << PreviewLayer;
			foreach (Light other in Object.FindObjectsOfType<Light>()) {
				if (other != null && other != keyLight && (other.cullingMask & layerBit) != 0) {
					maskedLights.Add((other, other.cullingMask));
					other.cullingMask &= ~layerBit;
				}
			}

			rt = RenderTexture.GetTemporary(size, size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4);

			RenderSettings.ambientMode = AmbientMode.Flat;
			RenderSettings.ambientLight = ambientLight;
			RenderSettings.reflectionIntensity = 0.22f;

			cam.targetTexture = rt;
			RenderTexture.active = rt;
			cam.Render();

			rawTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
			rawTex.ReadPixels(new Rect(0f, 0f, size, size), 0, 0);
			rawTex.Apply(false);

			Rect crop = ComputeAlphaCropRect(rawTex, padRatio);
			int cropW = Mathf.Max(1, (int)crop.width);
			int cropH = Mathf.Max(1, (int)crop.height);
			Texture2D croppedTex = new(cropW, cropH, TextureFormat.RGBA32, mipChain: true);
			croppedTex.SetPixels(rawTex.GetPixels((int)crop.x, (int)crop.y, cropW, cropH));
			croppedTex.Apply(updateMipmaps: true, makeNoLongerReadable: true);
			return croppedTex;
		} finally {
			if (rawTex != null) {
				Object.DestroyImmediate(rawTex);
			}
			for (int i = 0; i < maskedLights.Count; i++) {
				var (light, prevMask) = maskedLights[i];
				if (light != null) {
					light.cullingMask = prevMask;
				}
			}
			RenderSettings.ambientMode = prevAmbientMode;
			RenderSettings.ambientLight = prevAmbientLight;
			RenderSettings.reflectionIntensity = prevReflectionIntensity;
			if (cam != null) {
				cam.targetTexture = null;
			}
			RenderTexture.active = prevRt;
			if (rt != null) {
				RenderTexture.ReleaseTemporary(rt);
			}
			if (keyLightGo != null) {
				Object.DestroyImmediate(keyLightGo);
			}
			if (camGo != null) {
				Object.DestroyImmediate(camGo);
			}
			if (stage != null) {
				Object.DestroyImmediate(stage);
			}
		}
	}

	/// <summary>
	/// Builds a temporary off-screen stage containing only <paramref name="prefab"/>'s enabled meshes on <paramref name="previewLayer"/>.
	/// </summary>
	private static bool TryBuildMeshOnlyStage(
		Thing prefab,
		int previewLayer,
		Func<Material, Material> materialOverride,
		out GameObject stage,
		out Bounds worldBounds
	) {
		stage = new GameObject("PrefabKit_ThumbStage") { layer = previewLayer };
		stage.transform.position = new Vector3(-5200f, -5200f, -5200f);
		worldBounds = default;
		bool hasBounds = false;

		foreach (MeshFilter mf in prefab.GetComponentsInChildren<MeshFilter>(true)) {
			if (mf.sharedMesh == null) continue;
			MeshRenderer mr = mf.GetComponent<MeshRenderer>();
			if (mr == null || !mr.enabled) continue;

			GameObject copy = new("ThumbPart") { layer = previewLayer };
			copy.transform.SetParent(stage.transform, false);
			copy.transform.localPosition = prefab.transform.InverseTransformPoint(mf.transform.position);
			copy.transform.localRotation = Quaternion.Inverse(prefab.transform.rotation) * mf.transform.rotation;
			copy.transform.localScale = mf.transform.lossyScale;

			copy.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
			MeshRenderer copyMr = copy.AddComponent<MeshRenderer>();
			Material[] mats = mr.sharedMaterials;
			if (materialOverride != null && mats != null && mats.Length > 0) {
				Material[] overridden = new Material[mats.Length];
				for (int i = 0; i < mats.Length; i++) {
					overridden[i] = materialOverride(mats[i]) ?? mats[i];
				}
				copyMr.sharedMaterials = overridden;
			} else {
				copyMr.sharedMaterials = mats;
			}

			if (!hasBounds) {
				worldBounds = copyMr.bounds;
				hasBounds = true;
			} else {
				worldBounds.Encapsulate(copyMr.bounds);
			}
		}

		if (!hasBounds) {
			Object.DestroyImmediate(stage);
			stage = null;
			return false;
		}
		return true;
	}

	/// <summary>
	/// Computes a square bounding rectangle around non-transparent pixels in <paramref name="tex"/> with padding.
	/// </summary>
	private static Rect ComputeAlphaCropRect(Texture2D tex, float padRatio) {
		int w = tex.width;
		int h = tex.height;
		Color32[] pixels = tex.GetPixels32();

		int minX = w;
		int minY = h;
		int maxX = -1;
		int maxY = -1;

		for (int y = 0; y < h; y++) {
			int row = y * w;
			for (int x = 0; x < w; x++) {
				if (pixels[row + x].a > 12) {
					if (x < minX) minX = x;
					if (x > maxX) maxX = x;
					if (y < minY) minY = y;
					if (y > maxY) maxY = y;
				}
			}
		}

		if (maxX < minX || maxY < minY) {
			return new Rect(0f, 0f, w, h);
		}

		int contentW = maxX - minX + 1;
		int contentH = maxY - minY + 1;
		int side = Mathf.CeilToInt(Mathf.Max(contentW, contentH) * (1f + padRatio * 2f));
		side = Mathf.Clamp(side, 16, Mathf.Min(w, h));

		float cx = (minX + maxX) * 0.5f;
		float cy = (minY + maxY) * 0.5f;
		int rx = Mathf.Clamp(Mathf.RoundToInt(cx - side * 0.5f), 0, w - side);
		int ry = Mathf.Clamp(Mathf.RoundToInt(cy - side * 0.5f), 0, h - side);
		return new Rect(rx, ry, side, side);
	}
}

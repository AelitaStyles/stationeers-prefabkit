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
/// Internal off-screen layer-30 rendering stage, camera/lighting rig, and alpha-cropping pipeline
/// backing <see cref="PrefabThumbnailRenderer"/>.
/// </summary>
internal static class ThumbnailRenderPipeline {
	private const int PreviewLayer = 30;

	internal static Texture2D RenderThumbnailTexture(
		Thing prefab,
		Vector3 viewDir,
		float cameraRollDeg,
		float padRatio,
		int size,
		bool softShadows,
		Color ambientLight,
		Func<Material, Material> materialOverride
	) {
		if (!ThumbnailStageBuilder.TryBuildMeshOnlyStage(prefab, PreviewLayer, materialOverride, out GameObject stage, out Bounds worldBounds)) {
			return null;
		}

		size = Mathf.Max(16, size);
		GameObject camGo = null;
		Camera cam = null;
		GameObject keyLightGo = null;
		List<(Light light, int prevMask)> maskedLights = new();
		RenderTexture rt = null;
		RenderTexture prevRt = RenderTexture.active;
		AmbientMode prevAmbientMode = RenderSettings.ambientMode;
		Color prevAmbientLight = RenderSettings.ambientLight;
		float prevReflectionIntensity = RenderSettings.reflectionIntensity;

		try {
			camGo = CreatePreviewCamera(worldBounds, viewDir, cameraRollDeg, out cam);
			keyLightGo = CreateKeyLight(worldBounds.center, camGo.transform.position, softShadows, out Light keyLight);
			MaskOtherSceneLights(keyLight, maskedLights);

			rt = RenderTexture.GetTemporary(size, size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4);
			RenderSettings.ambientMode = AmbientMode.Flat;
			RenderSettings.ambientLight = ambientLight;
			RenderSettings.reflectionIntensity = 0.22f;

			return CaptureAndCrop(cam, rt, size, padRatio);
		} finally {
			RestoreSceneLights(maskedLights);
			RenderSettings.ambientMode = prevAmbientMode;
			RenderSettings.ambientLight = prevAmbientLight;
			RenderSettings.reflectionIntensity = prevReflectionIntensity;
			CleanupRig(cam, prevRt, rt, keyLightGo, camGo, stage);
		}
	}

	private static GameObject CreatePreviewCamera(Bounds worldBounds, Vector3 viewDir, float cameraRollDeg, out Camera cam) {
		GameObject camGo = new("PrefabKit_ThumbCam");
		cam = camGo.AddComponent<Camera>();
		cam.enabled = false;
		cam.cullingMask = 1 << PreviewLayer;
		cam.clearFlags = CameraClearFlags.SolidColor;
		cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
		cam.orthographic = false;
		cam.fieldOfView = 32f;
		cam.allowMSAA = true;
		cam.allowHDR = false;

		Vector3 dir = viewDir.sqrMagnitude > 0.001f ? viewDir.normalized : new Vector3(-0.48f, 0.36f, 0.80f).normalized;
		float radius = Mathf.Max(0.01f, worldBounds.extents.magnitude);
		float dist = radius / Mathf.Sin(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.18f;
		cam.nearClipPlane = 0.01f;
		cam.farClipPlane = Mathf.Max(20f, dist + radius * 2.5f);
		camGo.transform.position = worldBounds.center + dir * dist;
		camGo.transform.LookAt(worldBounds.center, Vector3.up);
		if (Mathf.Abs(cameraRollDeg) > 0.01f) {
			camGo.transform.Rotate(0f, 0f, cameraRollDeg, Space.Self);
		}
		return camGo;
	}

	private static GameObject CreateKeyLight(Vector3 boundsCenter, Vector3 camPos, bool softShadows, out Light keyLight) {
		GameObject keyLightGo = new("PrefabKit_ThumbKeyLight");
		keyLight = keyLightGo.AddComponent<Light>();
		keyLight.type = LightType.Directional;
		keyLight.color = new Color(1f, 0.98f, 0.95f);
		keyLight.intensity = 1.18f;
		keyLight.shadows = softShadows ? LightShadows.Soft : LightShadows.None;
		keyLight.shadowStrength = 0.85f;
		keyLight.cullingMask = 1 << PreviewLayer;
		keyLightGo.transform.rotation = Quaternion.LookRotation(
			(boundsCenter - camPos + new Vector3(0.4f, -0.5f, 0.1f)).normalized);
		return keyLightGo;
	}

	private static void MaskOtherSceneLights(Light keyLight, List<(Light light, int prevMask)> maskedLights) {
		int layerBit = 1 << PreviewLayer;
		foreach (Light other in Object.FindObjectsOfType<Light>()) {
			if (other != null && other != keyLight && (other.cullingMask & layerBit) != 0) {
				maskedLights.Add((other, other.cullingMask));
				other.cullingMask &= ~layerBit;
			}
		}
	}

	private static void RestoreSceneLights(List<(Light light, int prevMask)> maskedLights) {
		for (int i = 0; i < maskedLights.Count; i++) {
			var (light, prevMask) = maskedLights[i];
			if (light != null) {
				light.cullingMask = prevMask;
			}
		}
	}

	private static Texture2D CaptureAndCrop(Camera cam, RenderTexture rt, int size, float padRatio) {
		Texture2D rawTex = null;
		try {
			cam.targetTexture = rt;
			RenderTexture.active = rt;
			cam.Render();

			rawTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
			rawTex.ReadPixels(new Rect(0f, 0f, size, size), 0, 0);
			rawTex.Apply(false);

			Rect crop = ThumbnailStageBuilder.ComputeAlphaCropRect(rawTex, padRatio);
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
		}
	}

	private static void CleanupRig(
		Camera cam,
		RenderTexture prevRt,
		RenderTexture rt,
		GameObject keyLightGo,
		GameObject camGo,
		GameObject stage
	) {
		if (cam != null) {
			cam.targetTexture = null;
		}
		RenderTexture.active = prevRt;
		if (rt != null) {
			RenderTexture.ReleaseTemporary(rt);
		}
		DestroyIfNotNull(keyLightGo);
		DestroyIfNotNull(camGo);
		DestroyIfNotNull(stage);
	}

	private static void DestroyIfNotNull(Object obj) {
		if (obj != null) {
			Object.DestroyImmediate(obj);
		}
	}
}

/// <summary>
/// Internal off-screen mesh staging and alpha-crop helpers backing <see cref="ThumbnailRenderPipeline"/>.
/// </summary>
internal static class ThumbnailStageBuilder {
	internal static bool TryBuildMeshOnlyStage(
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
			if (!TryAddMeshPartToStage(prefab, mf, stage.transform, previewLayer, materialOverride, out Bounds partBounds)) {
				continue;
			}
			if (!hasBounds) {
				worldBounds = partBounds;
				hasBounds = true;
			} else {
				worldBounds.Encapsulate(partBounds);
			}
		}

		if (!hasBounds) {
			Object.DestroyImmediate(stage);
			stage = null;
			return false;
		}
		return true;
	}

	private static bool TryAddMeshPartToStage(
		Thing prefab,
		MeshFilter mf,
		Transform stageRoot,
		int previewLayer,
		Func<Material, Material> materialOverride,
		out Bounds partBounds
	) {
		partBounds = default;
		if (mf.sharedMesh == null) return false;
		MeshRenderer mr = mf.GetComponent<MeshRenderer>();
		if (mr == null || !mr.enabled) return false;

		GameObject copy = new("ThumbPart") { layer = previewLayer };
		copy.transform.SetParent(stageRoot, false);
		copy.transform.localPosition = prefab.transform.InverseTransformPoint(mf.transform.position);
		copy.transform.localRotation = Quaternion.Inverse(prefab.transform.rotation) * mf.transform.rotation;
		copy.transform.localScale = mf.transform.lossyScale;

		copy.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
		MeshRenderer copyMr = copy.AddComponent<MeshRenderer>();
		copyMr.sharedMaterials = ResolveStageMaterials(mr.sharedMaterials, materialOverride);
		partBounds = copyMr.bounds;
		return true;
	}

	private static Material[] ResolveStageMaterials(Material[] mats, Func<Material, Material> materialOverride) {
		if (materialOverride == null || mats == null || mats.Length == 0) {
			return mats;
		}
		Material[] overridden = new Material[mats.Length];
		for (int i = 0; i < mats.Length; i++) {
			overridden[i] = materialOverride(mats[i]) ?? mats[i];
		}
		return overridden;
	}

	internal static Rect ComputeAlphaCropRect(Texture2D tex, float padRatio) {
		int w = tex.width;
		int h = tex.height;
		Color32[] pixels = tex.GetPixels32();

		int minX = w;
		int minY = h;
		int maxX = -1;
		int maxY = -1;

		for (int y = 0; y < h; y++) {
			ScanAlphaRow(pixels, y, w, ref minX, ref minY, ref maxX, ref maxY);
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

	private static void ScanAlphaRow(
		Color32[] pixels,
		int y,
		int width,
		ref int minX,
		ref int minY,
		ref int maxX,
		ref int maxY
	) {
		int row = y * width;
		for (int x = 0; x < width; x++) {
			if (pixels[row + x].a <= 12) {
				continue;
			}
			if (x < minX) minX = x;
			if (x > maxX) maxX = x;
			if (y < minY) minY = y;
			if (y > maxY) maxY = y;
		}
	}
}

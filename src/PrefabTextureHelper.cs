// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using Assets.Scripts.Objects;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Stationeers.PrefabKit;

/// <summary>
/// Shared texture, HSV accent recolour, emission, UV tiling, and colour utilities for custom prefabs.
/// </summary>
public static partial class PrefabTextureHelper {
	/// <summary>Shader property ID for Standard <c>_EmissionColor</c>.</summary>
	public static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

	/// <summary>Shader property ID for Standard <c>_EmissionMap</c>.</summary>
	public static readonly int EmissionMapId = Shader.PropertyToID("_EmissionMap");

	private static readonly List<Material> _createdMaterials = new();
	private static readonly List<Texture2D> _createdTextures = new();

	/// <summary>
	/// Copies any GPU texture (including non-readable textures) into a new readable RGBA32 <see cref="Texture2D"/>.
	/// Caller owns the returned texture and must destroy it when finished.
	/// </summary>
	public static Texture2D CopyToReadable(Texture source) {
		if (source == null || source.width <= 0 || source.height <= 0) {
			return null;
		}
		return BlitToReadable(source, source.width, source.height, mipChain: false);
	}

	/// <summary>
	/// Downscales a texture so its largest dimension does not exceed <paramref name="maxDimension"/> while
	/// preserving aspect ratio. Returns <paramref name="source"/> unchanged if it already fits.
	/// </summary>
	public static Texture2D ResizeIfLarger(Texture2D source, int maxDimension, bool destroySource = false, bool mipChain = false) {
		if (PrefabRegistryHelper.IsHeadless || source == null || maxDimension <= 0) {
			return source;
		}
		int maxSide = Mathf.Max(source.width, source.height);
		if (maxSide <= maxDimension) {
			return source;
		}

		float scale = (float)maxDimension / maxSide;
		int newW = Mathf.Max(1, Mathf.RoundToInt(source.width * scale));
		int newH = Mathf.Max(1, Mathf.RoundToInt(source.height * scale));
		Texture2D resized = BlitToReadable(source, newW, newH, mipChain);

		if (destroySource && resized != null) {
			Object.Destroy(source);
		}
		return resized;
	}

	/// <summary>
	/// Blits any texture to an explicit pixel size on the GPU and reads back an RGBA32 <see cref="Texture2D"/>.
	/// </summary>
	public static Texture2D BlitToReadable(
		Texture source,
		int width,
		int height,
		bool mipChain = false,
		bool makeNoLongerReadable = false,
		RenderTextureReadWrite readWrite = RenderTextureReadWrite.sRGB
	) {
		if (PrefabRegistryHelper.IsHeadless || source == null || width <= 0 || height <= 0) {
			return null;
		}

		RenderTexture prev = RenderTexture.active;
		RenderTexture rt = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, readWrite);
		try {
			Graphics.Blit(source, rt);
			RenderTexture.active = rt;
			Texture2D copy = new(width, height, TextureFormat.RGBA32, mipChain);
			copy.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
			copy.Apply(updateMipmaps: mipChain, makeNoLongerReadable: makeNoLongerReadable);
			return copy;
		} finally {
			RenderTexture.active = prev;
			RenderTexture.ReleaseTemporary(rt);
		}
	}

	/// <summary>
	/// Remaps green/cyan/blue PCB accent pixels on <paramref name="root"/>'s <c>_MainTex</c> materials
	/// to <paramref name="targetHue"/>, tracking created assets for disposal via <see cref="Reset"/>.
	/// </summary>
	public static void ApplyPcbAccentRecolour(GameObject root, float targetHue) {
		if (root == null || PrefabRegistryHelper.IsHeadless) return;

		Dictionary<Material, Material> materialMap = new();
		Dictionary<Texture, Texture2D> textureMap = new();

		foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>(true)) {
			RecolourRendererMaterials(renderer, targetHue, materialMap, textureMap);
		}
	}

	private static void RecolourRendererMaterials(
		MeshRenderer renderer,
		float targetHue,
		Dictionary<Material, Material> materialMap,
		Dictionary<Texture, Texture2D> textureMap
	) {
		if (renderer == null) return;
		Material[] shared = renderer.sharedMaterials;
		if (shared == null || shared.Length == 0) return;

		Material[] cloned = new Material[shared.Length];
		bool changed = false;

		for (int i = 0; i < shared.Length; i++) {
			Material copy = GetOrCreateRecolouredMaterial(shared[i], targetHue, materialMap, textureMap);
			if (copy != null) {
				cloned[i] = copy;
				changed = true;
			} else {
				cloned[i] = shared[i];
			}
		}

		if (changed) {
			renderer.sharedMaterials = cloned;
		}
	}

	private static Material GetOrCreateRecolouredMaterial(
		Material mat,
		float targetHue,
		Dictionary<Material, Material> materialMap,
		Dictionary<Texture, Texture2D> textureMap
	) {
		if (mat == null || !mat.HasProperty("_MainTex") || mat.mainTexture == null) {
			return null;
		}
		if (materialMap.TryGetValue(mat, out Material copy)) {
			return copy;
		}

		if (!textureMap.TryGetValue(mat.mainTexture, out Texture2D remapped)) {
			remapped = RemapPcbAccentTexture(mat.mainTexture, targetHue);
			textureMap[mat.mainTexture] = remapped;
		}
		if (remapped != null) {
			copy = new Material(mat) { mainTexture = remapped };
			_createdMaterials.Add(copy);
		}
		materialMap[mat] = copy;
		return copy;
	}

	/// <summary>
	/// Applies centre-cropped cover UV tiling so <paramref name="texture"/> fills a surface of
	/// <paramref name="targetAspect"/> without stretching.
	/// </summary>
	public static void ApplyCoverTiling(Material material, Texture texture, float targetAspect) {
		if (material == null) return;
		if (texture == null || texture.width <= 0 || texture.height <= 0 || targetAspect <= 0f) {
			material.mainTextureScale = Vector2.one;
			material.mainTextureOffset = Vector2.zero;
			return;
		}

		float texAspect = (float)texture.width / texture.height;
		if (texAspect > targetAspect) {
			float scaleX = targetAspect / texAspect;
			material.mainTextureScale = new Vector2(scaleX, 1f);
			material.mainTextureOffset = new Vector2((1f - scaleX) * 0.5f, 0f);
		} else {
			float scaleY = texAspect / targetAspect;
			material.mainTextureScale = new Vector2(1f, scaleY);
			material.mainTextureOffset = new Vector2(0f, (1f - scaleY) * 0.5f);
		}
	}

	/// <summary>
	/// Returns perceived Rec.601 luminance in <c>[0..1]</c>.
	/// </summary>
	public static float GetLuminance(Color color) =>
		0.299f * color.r + 0.587f * color.g + 0.114f * color.b;

	/// <summary>
	/// Resolves the custom paint swatch index on <paramref name="thing"/>, or <c>-1</c> if unpainted.
	/// </summary>
	public static int GetCustomColorIndex(Thing thing) {
		if (thing == null) return -1;
		return thing.CustomColor != null && thing.CustomColor.IsSet ? thing.CustomColor.Index : -1;
	}

	/// <summary>
	/// Enables Standard-shader emission on <paramref name="material"/> with the given colour and optional mask.
	/// </summary>
	public static void SetEmission(Material material, Color color, Texture emissionMap = null, bool emissiveIsBlack = true) {
		if (material == null) return;
		material.EnableKeyword("_EMISSION");
		material.globalIlluminationFlags = emissiveIsBlack
			? MaterialGlobalIlluminationFlags.EmissiveIsBlack
			: MaterialGlobalIlluminationFlags.None;
		if (material.HasProperty(EmissionMapId)) {
			material.SetTexture(EmissionMapId, emissionMap);
		}
		if (material.HasProperty(EmissionColorId)) {
			material.SetColor(EmissionColorId, color);
		}
	}

	/// <summary>
	/// Disables Standard-shader emission and clears any bound emission colour and mask.
	/// </summary>
	public static void ClearEmission(Material material) {
		if (material == null) return;
		if (material.HasProperty(EmissionColorId)) {
			material.SetColor(EmissionColorId, Color.black);
		}
		if (material.HasProperty(EmissionMapId)) {
			material.SetTexture(EmissionMapId, null);
		}
		material.DisableKeyword("_EMISSION");
	}

	/// <summary>
	/// Destroys all materials and textures tracked by <see cref="ApplyPcbAccentRecolour"/> on <see cref="Prefab.Clear"/>.
	/// </summary>
	public static void Reset() {
		for (int i = 0; i < _createdMaterials.Count; i++) {
			if (_createdMaterials[i] != null) {
				Object.Destroy(_createdMaterials[i]);
			}
		}
		_createdMaterials.Clear();

		for (int i = 0; i < _createdTextures.Count; i++) {
			if (_createdTextures[i] != null) {
				Object.Destroy(_createdTextures[i]);
			}
		}
		_createdTextures.Clear();
	}

	/// <summary>
	/// Copies <paramref name="source"/> to a readable texture and shifts green/cyan/blue PCB pixels to <paramref name="targetHue"/>.
	/// </summary>
	private static Texture2D RemapPcbAccentTexture(Texture source, float targetHue) {
		if (source == null || source.width <= 0 || source.height <= 0) {
			return null;
		}

		Texture2D readable = null;
		try {
			readable = BlitToReadable(source, source.width, source.height, mipChain: true);
			if (readable == null) return null;

			Color32[] pixels = readable.GetPixels32();
			ShiftPcbAccentPixels(pixels, targetHue);

			readable.SetPixels32(pixels);
			readable.Apply(updateMipmaps: true, makeNoLongerReadable: true);
			_createdTextures.Add(readable);
			return readable;
		} catch (Exception) {
			if (readable != null) {
				Object.DestroyImmediate(readable);
			}
			return null;
		}
	}

	private static void ShiftPcbAccentPixels(Color32[] pixels, float targetHue) {
		for (int i = 0; i < pixels.Length; i++) {
			Color c = pixels[i];
			Color.RGBToHSV(c, out float h, out float s, out float v);
			// Shift only green/cyan/blue solder-mask pixels; leave gold contacts, dark ICs, and pins untouched.
			if (h > 0.20f && h < 0.72f && s > 0.22f && v > 0.08f) {
				float boostedV = Mathf.Clamp(v * 1.85f, 0.52f, 0.88f);
				Color shifted = Color.HSVToRGB(targetHue, Mathf.Clamp(s, 0.80f, 0.92f), boostedV);
				shifted.a = c.a;
				pixels[i] = shifted;
			}
		}
	}
}

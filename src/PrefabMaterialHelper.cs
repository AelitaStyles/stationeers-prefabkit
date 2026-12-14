// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using Assets.Scripts.Objects;
using Assets.Scripts.Objects.Items;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Stationeers.PrefabKit;

/// <summary>
/// Shared material, shader-rebinding, and CPU pixel-remapping helpers for custom prefabs and AssetBundle models.
/// </summary>
public static class PrefabMaterialHelper {
	private const string ErrorShaderName = "Hidden/InternalErrorShader";
	private static readonly int MetallicId = Shader.PropertyToID("_Metallic");
	private static readonly int GlossinessId = Shader.PropertyToID("_Glossiness");

	/// <summary>
	/// Creates a deferred-lit <c>Standard</c> Cutout material suitable for flush decals and icons so they
	/// receive room lighting and shadows while discarding transparent pixels cleanly.
	/// </summary>
	public static Material CreateCutoutDecalMaterial(
		Material sourceTemplate = null,
		float cutoff = 0.35f,
		float glossiness = 0.15f,
		float metallic = 0f,
		HideFlags hideFlags = HideFlags.None
	) {
		Material mat;
		if (sourceTemplate != null) {
			mat = new Material(sourceTemplate);
		} else {
			Shader shader = Shader.Find("Standard") ?? Shader.Find("Sprites/Default");
			if (shader == null) return null;
			mat = new Material(shader);
		}

		mat.hideFlags = hideFlags;
		mat.color = Color.white;
		mat.mainTexture = null;

		if (mat.shader != null && mat.shader.name == "Standard") {
			mat.SetFloat("_Mode", 1f);
			mat.SetFloat("_Cutoff", cutoff);
			mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
			mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
			mat.SetInt("_ZWrite", 1);
			mat.EnableKeyword("_ALPHATEST_ON");
			mat.DisableKeyword("_ALPHABLEND_ON");
			mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
			mat.renderQueue = 2450;
			mat.SetFloat(GlossinessId, glossiness);
			mat.SetFloat(MetallicId, metallic);
			PrefabTextureHelper.ClearEmission(mat);
		}
		return mat;
	}

	/// <summary>
	/// Resolves a valid Stationeers surface shader from <paramref name="vanillaTemplate"/>'s paintable
	/// material or renderers, falling back to vanilla <c>ItemSprayCanWhite</c> and then <c>Shader.Find("Standard")</c>.
	/// </summary>
	public static Shader ResolveStationeersShader(Thing vanillaTemplate = null) {
		if (vanillaTemplate != null) {
			Shader paintable = vanillaTemplate.PaintableMaterial?.shader;
			if (IsValidShader(paintable)) {
				return paintable;
			}

			foreach (MeshRenderer mr in vanillaTemplate.GetComponentsInChildren<MeshRenderer>(true)) {
				if (mr == null) continue;
				Material[] mats = mr.sharedMaterials;
				if (mats == null) continue;
				for (int i = 0; i < mats.Length; i++) {
					Shader candidate = mats[i]?.shader;
					if (IsValidShader(candidate)) {
						return candidate;
					}
				}
			}
		}

		Shader sprayCanShader = Prefab.Find<SprayCan>("ItemSprayCanWhite")?.PaintMaterial?.shader;
		if (IsValidShader(sprayCanShader)) {
			return sprayCanShader;
		}

		return Shader.Find("Standard");
	}

	/// <summary>
	/// Rebinds <c>"Standard"</c> (or null/error) shaders on all <see cref="MeshRenderer"/> materials
	/// beneath <paramref name="root"/> to <paramref name="targetShader"/> (or <c>Shader.Find("Standard")</c>),
	/// optionally normalising <c>_Metallic</c> and <c>_Glossiness</c>.
	/// </summary>
	public static void RebindBundleShaders(
		GameObject root,
		Shader targetShader = null,
		float? metallic = null,
		float? glossiness = null
	) {
		if (root == null || PrefabRegistryHelper.IsHeadless) {
			return;
		}

		Shader resolved = targetShader ?? Shader.Find("Standard");
		HashSet<Material> visited = new();

		foreach (MeshRenderer mr in root.GetComponentsInChildren<MeshRenderer>(true)) {
			if (mr == null) continue;
			Material[] mats = mr.sharedMaterials;
			if (mats == null) continue;

			for (int i = 0; i < mats.Length; i++) {
				Material mat = mats[i];
				if (mat == null || !visited.Add(mat)) continue;

				if (resolved != null && ShouldRebindShader(mat.shader)) {
					Texture preservedMain = mat.mainTexture;
					mat.shader = resolved;
					if (preservedMain != null && mat.mainTexture == null) {
						mat.mainTexture = preservedMain;
					}
				}

				if (metallic.HasValue && mat.HasProperty(MetallicId)) {
					mat.SetFloat(MetallicId, metallic.Value);
				}
				if (glossiness.HasValue && mat.HasProperty(GlossinessId)) {
					mat.SetFloat(GlossinessId, glossiness.Value);
				}
			}
		}
	}

	/// <summary>
	/// Reads <paramref name="source"/> (CPU-readable or GPU-only via <see cref="PrefabTextureHelper.CopyToReadable"/>),
	/// applies <paramref name="remap"/> to every pixel, and returns a new non-readable RGBA32 <see cref="Texture2D"/>.
	/// Caller owns the returned texture and must destroy it when finished.
	/// </summary>
	public static Texture2D RemapPixels(Texture source, Func<Color32, Color32> remap, bool mipChain = false) {
		if (source == null || remap == null || PrefabRegistryHelper.IsHeadless) {
			return null;
		}

		Color32[] pixels;
		int width;
		int height;

		if (source is Texture2D tex2D && tex2D.isReadable) {
			width = tex2D.width;
			height = tex2D.height;
			pixels = tex2D.GetPixels32();
		} else {
			Texture2D readable = PrefabTextureHelper.CopyToReadable(source);
			if (readable == null) {
				return null;
			}
			try {
				width = readable.width;
				height = readable.height;
				pixels = readable.GetPixels32();
			} finally {
				Object.DestroyImmediate(readable);
			}
		}

		for (int i = 0; i < pixels.Length; i++) {
			pixels[i] = remap(pixels[i]);
		}

		Texture2D output = new(width, height, TextureFormat.RGBA32, mipChain) {
			name = string.IsNullOrEmpty(source.name) ? "RemappedTexture" : source.name + "_Remapped",
			filterMode = source.filterMode,
			wrapMode = source.wrapMode
		};
		output.SetPixels32(pixels);
		output.Apply(updateMipmaps: mipChain, makeNoLongerReadable: true);
		return output;
	}

	/// <summary>
	/// Returns <c>true</c> when every RGB channel of <paramref name="pixel"/> lies within
	/// <paramref name="channelTolerance"/> of <paramref name="targetRgb"/> (alpha is ignored).
	/// </summary>
	public static bool IsWithinColorBand(Color32 pixel, Color32 targetRgb, int channelTolerance) {
		int tol = Mathf.Max(0, channelTolerance);
		return Mathf.Abs(pixel.r - targetRgb.r) <= tol
			&& Mathf.Abs(pixel.g - targetRgb.g) <= tol
			&& Mathf.Abs(pixel.b - targetRgb.b) <= tol;
	}

	/// <summary>
	/// Remaps every pixel in <paramref name="source"/> whose RGB channels lie within
	/// <paramref name="channelTolerance"/> of <paramref name="targetRgb"/> to <paramref name="replacementRgb"/>.
	/// Caller owns the returned texture and must destroy it when finished.
	/// </summary>
	public static Texture2D RemapColorBand(
		Texture source,
		Color32 targetRgb,
		int channelTolerance,
		Color32 replacementRgb,
		bool mipChain = false
	) {
		int tol = Mathf.Max(0, channelTolerance);
		return RemapPixels(
			source,
			p => IsWithinColorBand(p, targetRgb, tol) ? replacementRgb : p,
			mipChain
		);
	}

	private static bool IsValidShader(Shader shader) =>
		shader != null && !string.Equals(shader.name, ErrorShaderName, StringComparison.Ordinal);

	private static bool ShouldRebindShader(Shader shader) =>
		shader == null
		|| string.Equals(shader.name, "Standard", StringComparison.Ordinal)
		|| string.Equals(shader.name, ErrorShaderName, StringComparison.Ordinal);
}

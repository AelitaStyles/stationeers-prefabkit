// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using Assets.Scripts.Objects;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Stationeers.PrefabKit;

/// <summary>
/// Rendering blend modes supported by Unity's <c>Standard</c> shader.
/// </summary>
public enum StandardBlendMode {
	/// <summary>Alpha-tested cutout (<c>_Mode = 1</c>, queue 2450).</summary>
	Cutout = 1,
	/// <summary>Standard alpha fade (<c>_Mode = 2</c>, queue 3000).</summary>
	Fade = 2,
	/// <summary>Premultiplied alpha transparency (<c>_Mode = 3</c>, queue 3000).</summary>
	Transparent = 3
}

/// <summary>
/// Shared material, shader-rebinding, and CPU pixel-remapping helpers for custom prefabs and imported models.
/// </summary>
public static class PrefabMaterialHelper {
	private static Material _darkGlassMaterial;

	/// <summary>
	/// Returns a cached dark low-glare <c>Standard</c> material for unpowered CRT/LCD display glass.
	/// Returns <c>null</c> on headless servers.
	/// </summary>
	public static Material GetOrCreateDarkGlassMaterial() {
		if (PrefabRegistryHelper.IsHeadless) {
			return null;
		}
		if (_darkGlassMaterial != null) {
			return _darkGlassMaterial;
		}
		Shader shader = Shader.Find("Standard");
		if (shader == null) {
			return null;
		}
		_darkGlassMaterial = new Material(shader) {
			name = "StationeersPrefabKit_DarkDisplayGlass",
			hideFlags = HideFlags.HideAndDontSave,
			color = new Color(0.035f, 0.040f, 0.050f, 1f)
		};
		_darkGlassMaterial.SetFloat(PrefabShaderIds.Metallic, 0.15f);
		_darkGlassMaterial.SetFloat(PrefabShaderIds.Glossiness, 0.72f);
		return _darkGlassMaterial;
	}

	/// <summary>
	/// Creates an opaque matte material bound to the resolved Stationeers surface shader (or <c>Unlit/Texture</c>
	/// fallback), ready for dynamic decal or label textures. Returns <c>null</c> on headless servers.
	/// </summary>
	public static Material CreateMatteMaterial(
		Thing owner,
		string name = null,
		float glossiness = 0.15f,
		float metallic = 0f
	) {
		if (PrefabRegistryHelper.IsHeadless) {
			return null;
		}

		Shader shader = ResolveStationeersShader(owner);
		if (shader == null) {
			shader = Shader.Find("Unlit/Texture");
		}
		if (shader == null) {
			return null;
		}

		Material mat = new(shader) {
			color = Color.white
		};
		if (!string.IsNullOrEmpty(name)) {
			mat.name = name;
		}
		ConfigureMatteMaterial(mat, glossiness: glossiness, metallic: metallic, clearMapsAndKeywords: false);
		return mat;
	}

	/// <summary>
	/// Creates a glossy or metallic <c>Standard</c>/<c>StandardInstanced</c> material with specular
	/// highlights and glossy reflections enabled, optional albedo texture, and emission disabled.
	/// Returns <c>null</c> on headless servers or if no shader is available.
	/// </summary>
	public static Material CreateGlossyMaterial(
		string name,
		Color color,
		float metallic = 0.2f,
		float glossiness = 0.9f,
		Texture2D albedo = null,
		bool useStationeersTemplate = false,
		HideFlags hideFlags = HideFlags.HideAndDontSave
	) =>
		PrefabGlossyMaterialHelper.CreateGlossyMaterial(
			name,
			color,
			metallic,
			glossiness,
			albedo,
			useStationeersTemplate,
			hideFlags
		);

	/// <summary>
	/// Creates a glossy emissive <c>Standard</c>/<c>StandardInstanced</c> material with
	/// <c>_EMISSION</c> enabled and <c>_EmissionColor</c> set to <paramref name="emissionColor"/>
	/// (defaulting to <paramref name="color"/> scaled by <paramref name="emissionIntensity"/>).
	/// Returns <c>null</c> on headless servers or if no shader is available.
	/// </summary>
	public static Material CreateEmissiveMaterial(
		string name,
		Color color,
		float emissionIntensity = 1.45f,
		float metallic = 0.05f,
		float glossiness = 0.86f,
		Color? emissionColor = null,
		bool useStationeersTemplate = false,
		HideFlags hideFlags = HideFlags.HideAndDontSave
	) =>
		PrefabGlossyMaterialHelper.CreateEmissiveMaterial(
			name,
			color,
			emissionIntensity,
			metallic,
			glossiness,
			emissionColor,
			useStationeersTemplate,
			hideFlags
		);

	/// <summary>
	/// Creates a glossy translucent emissive <c>Standard</c> glass material (premultiplied alpha with
	/// depth write and <c>_EMISSION</c> enabled) suitable for indicator lenses and beacon housings.
	/// Returns <c>null</c> on headless servers or if no shader is available.
	/// </summary>
	public static Material CreateEmissiveGlassMaterial(
		string name,
		Color tint,
		float albedoScale = 0.36f,
		float alpha = 0.78f,
		float metallic = 0.05f,
		float glossiness = 0.90f,
		HideFlags hideFlags = HideFlags.HideAndDontSave
	) =>
		PrefabGlossyMaterialHelper.CreateEmissiveGlassMaterial(
			name,
			tint,
			albedoScale,
			alpha,
			metallic,
			glossiness,
			hideFlags
		);

	/// <summary>
	/// Creates a deferred-lit <c>Standard</c> Cutout material suitable for flush decals and icons so they
	/// receive room lighting and shadows while discarding transparent pixels cleanly.
	/// Returns <c>null</c> on headless servers or if no shader is available.
	/// </summary>
	public static Material CreateCutoutDecalMaterial(
		Material sourceTemplate = null,
		float cutoff = 0.35f,
		float glossiness = 0.15f,
		float metallic = 0f,
		HideFlags hideFlags = HideFlags.None
	) {
		if (PrefabRegistryHelper.IsHeadless) {
			return null;
		}

		Material mat;
		if (sourceTemplate != null) {
			mat = new Material(sourceTemplate);
		} else {
			Shader shader = PrefabShaderIds.FindStandardShaderFallback();
			if (shader == null) return null;
			mat = new Material(shader);
		}

		mat.hideFlags = hideFlags;
		mat.color = Color.white;
		mat.mainTexture = null;

		if (mat.shader != null && mat.shader.name == "Standard") {
			ConfigureStandardBlendMode(mat, StandardBlendMode.Cutout, cutoff: cutoff);
			mat.SetFloat(PrefabShaderIds.Glossiness, glossiness);
			mat.SetFloat(PrefabShaderIds.Metallic, metallic);
			PrefabTextureHelper.ClearEmission(mat);
		}
		return mat;
	}

	/// <summary>
	/// Configures Unity's <c>Standard</c> shader blend mode, keywords, depth write, and render queue.
	/// </summary>
	public static void ConfigureStandardBlendMode(
		Material mat,
		StandardBlendMode mode,
		float cutoff = 0.35f,
		int? renderQueueOverride = null
	) {
		if (mat == null) return;
		mat.SetFloat("_Mode", (float)mode);
		if (mode == StandardBlendMode.Cutout) {
			mat.SetFloat("_Cutoff", cutoff);
			mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
			mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
			mat.SetInt("_ZWrite", 1);
			mat.EnableKeyword("_ALPHATEST_ON");
			mat.DisableKeyword("_ALPHABLEND_ON");
			mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
			mat.renderQueue = renderQueueOverride ?? 2450;
			return;
		}
		bool isFade = mode == StandardBlendMode.Fade;
		mat.SetInt("_SrcBlend", (int)(isFade ? UnityEngine.Rendering.BlendMode.SrcAlpha : UnityEngine.Rendering.BlendMode.One));
		mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
		mat.SetInt("_ZWrite", 0);
		mat.DisableKeyword("_ALPHATEST_ON");
		if (isFade) {
			mat.EnableKeyword("_ALPHABLEND_ON");
			mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
		} else {
			mat.DisableKeyword("_ALPHABLEND_ON");
			mat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
		}
		mat.renderQueue = renderQueueOverride ?? 3000;
	}

	/// <summary>
	/// Configures a lit matte surface on <paramref name="mat"/> with optional clearing of inherited
	/// detail/gloss/normal/occlusion maps, keywords, and emission.
	/// </summary>
	public static void ConfigureMatteMaterial(
		Material mat,
		float glossiness = 0.12f,
		float metallic = 0f,
		bool clearMapsAndKeywords = true
	) {
		if (mat == null) return;
		SetFloatIfPresent(mat, PrefabShaderIds.Metallic, metallic);
		SetFloatIfPresent(mat, PrefabShaderIds.Glossiness, glossiness);
		SetFloatIfPresent(mat, PrefabShaderIds.GlossMapScale, glossiness);
		if (!clearMapsAndKeywords) {
			return;
		}
		ClearTextureIfPresent(mat, PrefabShaderIds.BumpMap);
		ClearTextureIfPresent(mat, PrefabShaderIds.MetallicGlossMap);
		ClearTextureIfPresent(mat, PrefabShaderIds.SpecGlossMap);
		ClearTextureIfPresent(mat, PrefabShaderIds.OcclusionMap);
		mat.DisableKeyword("_NORMALMAP");
		mat.DisableKeyword("_METALLICGLOSSMAP");
		mat.DisableKeyword("_SPECGLOSSMAP");
		mat.DisableKeyword("_PARALLAXMAP");
		mat.DisableKeyword("_DETAIL_MULX2");
		PrefabTextureHelper.ClearEmission(mat);
	}

	internal static void SetFloatIfPresent(Material mat, int propertyId, float value) {
		if (mat.HasProperty(propertyId)) {
			mat.SetFloat(propertyId, value);
		}
	}

	private static void ClearTextureIfPresent(Material mat, int propertyId) {
		if (mat.HasProperty(propertyId)) {
			mat.SetTexture(propertyId, null);
		}
	}

	/// <summary>
	/// Resolves a valid Stationeers surface shader from <paramref name="vanillaTemplate"/>'s paintable
	/// material or renderers, falling back to vanilla <c>ItemSprayCanWhite</c> and then <c>Shader.Find("Standard")</c>.
	/// </summary>
	public static Shader ResolveStationeersShader(Thing vanillaTemplate = null) =>
		BundleShaderHelper.ResolveStationeersShader(vanillaTemplate);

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
	) =>
		BundleShaderHelper.RebindBundleShaders(root, targetShader, metallic, glossiness);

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
			wrapMode = source.wrapMode,
			hideFlags = HideFlags.HideAndDontSave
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

	/// <summary>
	/// Instantiates <paramref name="bundleModel"/> as a child of <paramref name="target"/>,
	/// strips the cloned vanilla meshes, maps untextured FBX materials back onto
	/// <paramref name="vanillaTemplate"/>'s real Stationeers materials by name, optionally preserves
	/// the bundle root's exported transform or aligns scale and centre to the vanilla mesh bounds,
	/// and clears <c>Renderers</c>/<c>RocketRenderers</c> caches.
	/// </summary>
	public static GameObject InstantiateBundleModel(
		Thing target,
		GameObject bundleModel,
		Thing vanillaTemplate = null,
		Vector3? eulerCorrection = null,
		bool alignToVanillaBounds = true,
		bool trackForReset = true,
		bool preserveBundleTransform = false
	) =>
		BundleModelHelper.InstantiateBundleModel(
			target,
			bundleModel,
			vanillaTemplate,
			eulerCorrection,
			alignToVanillaBounds,
			trackForReset,
			preserveBundleTransform
		);

	/// <summary>
	/// Destroys tracked runtime materials (typically on <c>Prefab.Clear</c>).
	/// </summary>
	public static void Reset() {
		PrefabCacheCleanup.DestroyAndNull(ref _darkGlassMaterial);
		BundleModelHelper.Reset();
	}
}

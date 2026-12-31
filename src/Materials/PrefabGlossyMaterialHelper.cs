// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using UnityEngine;

namespace Stationeers.PrefabKit;

/// <summary>
/// Internal glossy, metallic, and emissive <c>Standard</c>/<c>StandardInstanced</c> material
/// preset builders backing <see cref="PrefabMaterialHelper"/>.
/// </summary>
internal static class PrefabGlossyMaterialHelper {
	internal static Material CreateGlossyMaterial(
		string name,
		Color color,
		float metallic,
		float glossiness,
		Texture2D albedo,
		bool useStationeersTemplate,
		HideFlags hideFlags
	) {
		Material mat = CreateBaseMaterial(name, color, useStationeersTemplate, hideFlags);
		if (mat == null) {
			return null;
		}

		if (albedo != null) {
			mat.mainTexture = albedo;
			mat.mainTextureOffset = Vector2.zero;
			mat.mainTextureScale = Vector2.one;
		}

		PrefabMaterialHelper.SetFloatIfPresent(mat, PrefabShaderIds.Metallic, metallic);
		PrefabMaterialHelper.SetFloatIfPresent(mat, PrefabShaderIds.Glossiness, glossiness);
		PrefabMaterialHelper.SetFloatIfPresent(mat, PrefabShaderIds.GlossyReflections, 1f);
		PrefabMaterialHelper.SetFloatIfPresent(mat, PrefabShaderIds.SpecularHighlights, 1f);
		mat.DisableKeyword("_GLOSSYREFLECTIONS_OFF");
		mat.DisableKeyword("_SPECULARHIGHLIGHTS_OFF");
		PrefabTextureHelper.ClearEmission(mat);

		return mat;
	}

	internal static Material CreateEmissiveMaterial(
		string name,
		Color color,
		float emissionIntensity,
		float metallic,
		float glossiness,
		Color? emissionColor,
		bool useStationeersTemplate,
		HideFlags hideFlags
	) {
		Material mat = CreateBaseMaterial(name, color, useStationeersTemplate, hideFlags);
		if (mat == null) {
			return null;
		}

		PrefabMaterialHelper.SetFloatIfPresent(mat, PrefabShaderIds.Metallic, metallic);
		PrefabMaterialHelper.SetFloatIfPresent(mat, PrefabShaderIds.Glossiness, glossiness);
		PrefabTextureHelper.SetEmission(
			mat,
			emissionColor ?? color * emissionIntensity,
			emissionMap: null,
			emissiveIsBlack: false
		);
		mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;

		return mat;
	}

	internal static Material CreateEmissiveGlassMaterial(
		string name,
		Color tint,
		float albedoScale,
		float alpha,
		float metallic,
		float glossiness,
		HideFlags hideFlags
	) {
		if (PrefabRegistryHelper.IsHeadless) {
			return null;
		}
		Shader shader = PrefabShaderIds.FindStandardShaderFallback();
		if (shader == null) {
			return null;
		}

		Material mat = new(shader) {
			name = name ?? string.Empty,
			color = new Color(tint.r * albedoScale, tint.g * albedoScale, tint.b * albedoScale, alpha),
			hideFlags = hideFlags
		};
		PrefabMaterialHelper.ConfigureStandardBlendMode(mat, StandardBlendMode.Transparent, renderQueueOverride: 3000);
		mat.SetInt("_ZWrite", 1);
		PrefabMaterialHelper.SetFloatIfPresent(mat, PrefabShaderIds.Metallic, metallic);
		PrefabMaterialHelper.SetFloatIfPresent(mat, PrefabShaderIds.Glossiness, glossiness);
		PrefabTextureHelper.SetEmission(mat, Color.black, emissionMap: null, emissiveIsBlack: false);
		return mat;
	}

	private static Material CreateBaseMaterial(
		string name,
		Color color,
		bool useStationeersTemplate,
		HideFlags hideFlags
	) {
		if (PrefabRegistryHelper.IsHeadless) {
			return null;
		}

		Material mat = InstantiateMaterial(useStationeersTemplate);
		if (mat == null) {
			return null;
		}

		if (!string.IsNullOrEmpty(name)) {
			mat.name = name;
		}
		mat.hideFlags = hideFlags;
		mat.color = color;
		mat.enableInstancing = true;
		return mat;
	}

	private static Material InstantiateMaterial(bool useStationeersTemplate) {
		if (useStationeersTemplate) {
			Material template = PrefabShaderIds.FindWhiteSprayCanPaintMaterial();
			if (template != null) {
				return new Material(template);
			}
		}

		Shader shader = PrefabShaderIds.FindStandardShaderFallback(allowUrp: true, allowSpritesDefault: false);
		return shader != null ? new Material(shader) : null;
	}
}

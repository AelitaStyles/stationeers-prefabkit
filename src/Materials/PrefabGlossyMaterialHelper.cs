// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using Assets.Scripts.Objects;
using Assets.Scripts.Objects.Items;
using UnityEngine;

namespace Stationeers.PrefabKit;

/// <summary>
/// Internal glossy, metallic, and emissive <c>Standard</c>/<c>StandardInstanced</c> material
/// preset builders backing <see cref="PrefabMaterialHelper"/>.
/// </summary>
internal static class PrefabGlossyMaterialHelper {
	private static readonly int MetallicId = Shader.PropertyToID("_Metallic");
	private static readonly int GlossinessId = Shader.PropertyToID("_Glossiness");
	private static readonly int GlossyReflectionsId = Shader.PropertyToID("_GlossyReflections");
	private static readonly int SpecularHighlightsId = Shader.PropertyToID("_SpecularHighlights");
	private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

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

		PrefabMaterialHelper.SetFloatIfPresent(mat, MetallicId, metallic);
		PrefabMaterialHelper.SetFloatIfPresent(mat, GlossinessId, glossiness);
		PrefabMaterialHelper.SetFloatIfPresent(mat, GlossyReflectionsId, 1f);
		PrefabMaterialHelper.SetFloatIfPresent(mat, SpecularHighlightsId, 1f);
		mat.DisableKeyword("_GLOSSYREFLECTIONS_OFF");
		mat.DisableKeyword("_SPECULARHIGHLIGHTS_OFF");
		mat.DisableKeyword("_EMISSION");
		if (mat.HasProperty(EmissionColorId)) {
			mat.SetColor(EmissionColorId, Color.black);
		}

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

		PrefabMaterialHelper.SetFloatIfPresent(mat, MetallicId, metallic);
		PrefabMaterialHelper.SetFloatIfPresent(mat, GlossinessId, glossiness);
		mat.EnableKeyword("_EMISSION");
		if (mat.HasProperty(EmissionColorId)) {
			mat.SetColor(EmissionColorId, emissionColor ?? color * emissionIntensity);
		}
		mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;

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
		return mat;
	}

	private static Material InstantiateMaterial(bool useStationeersTemplate) {
		if (useStationeersTemplate) {
			SprayCan sprayCan = Prefab.Find<SprayCan>("ItemSprayCanWhite");
			Material template = sprayCan != null ? sprayCan.PaintMaterial : null;
			if (template != null) {
				return new Material(template);
			}
		}

		Shader shader = Shader.Find("Standard");
		if (shader == null) {
			shader = Shader.Find("Universal Render Pipeline/Lit");
		}
		return shader != null ? new Material(shader) : null;
	}
}

// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using Assets.Scripts.Objects;
using Assets.Scripts.Objects.Items;
using UnityEngine;

namespace Stationeers.PrefabKit;

/// <summary>
/// Centralised Unity shader property IDs and common vanilla shader/template lookups shared
/// across <see cref="Stationeers.PrefabKit"/> material and asset builders.
/// </summary>
internal static class PrefabShaderIds {
	internal static readonly int Metallic = Shader.PropertyToID("_Metallic");
	internal static readonly int Glossiness = Shader.PropertyToID("_Glossiness");
	internal static readonly int GlossMapScale = Shader.PropertyToID("_GlossMapScale");
	internal static readonly int BumpMap = Shader.PropertyToID("_BumpMap");
	internal static readonly int BumpScale = Shader.PropertyToID("_BumpScale");
	internal static readonly int MetallicGlossMap = Shader.PropertyToID("_MetallicGlossMap");
	internal static readonly int SpecGlossMap = Shader.PropertyToID("_SpecGlossMap");
	internal static readonly int OcclusionMap = Shader.PropertyToID("_OcclusionMap");
	internal static readonly int GlossyReflections = Shader.PropertyToID("_GlossyReflections");
	internal static readonly int SpecularHighlights = Shader.PropertyToID("_SpecularHighlights");
	internal static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
	internal static readonly int EmissionMap = Shader.PropertyToID("_EmissionMap");

	/// <summary>Returns vanilla <c>ItemSprayCanWhite</c>'s paint material template if loaded.</summary>
	internal static Material FindWhiteSprayCanPaintMaterial() {
		SprayCan sprayCan = Prefab.Find<SprayCan>("ItemSprayCanWhite");
		return sprayCan != null ? sprayCan.PaintMaterial : null;
	}

	/// <summary>Resolves Unity's <c>Standard</c> shader with optional URP or <c>Sprites/Default</c> fallbacks.</summary>
	internal static Shader FindStandardShaderFallback(bool allowUrp = false, bool allowSpritesDefault = true) {
		Shader shader = Shader.Find("Standard");
		if (shader != null) {
			return shader;
		}
		if (allowUrp) {
			shader = Shader.Find("Universal Render Pipeline/Lit");
			if (shader != null) {
				return shader;
			}
		}
		return allowSpritesDefault ? Shader.Find("Sprites/Default") : null;
	}
}

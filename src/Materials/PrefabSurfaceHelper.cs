// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.Globalization;
using Assets.Scripts.Objects;
using UnityEngine;

namespace Stationeers.PrefabKit;

/// <summary>
/// Helpers for creating Stationeers <c>StandardInstanced</c> textured/normal-mapped surface
/// materials, remapping Blender-suffixed materials from vanilla prefabs, and swapping renderer
/// materials while keeping <see cref="ThingRenderer"/> caches in sync.
/// </summary>
public static class PrefabSurfaceHelper {
	/// <summary>
	/// Creates a <c>StandardInstanced</c> surface material (cloned from <c>ItemSprayCanWhite.PaintMaterial</c>
	/// or resolved via <see cref="PrefabMaterialHelper.ResolveStationeersShader"/>), resets inherited maps and
	/// keywords, assigns <paramref name="albedo"/>, and optionally binds a DXT5nm <paramref name="normalMap"/>.
	/// Returns <c>null</c> on headless servers.
	/// </summary>
	public static Material CreateSurfaceMaterial(
		string materialName,
		Texture2D albedo,
		Texture2D normalMap = null,
		float glossiness = 0.15f,
		float bumpScale = 1f,
		Thing fallbackOwner = null
	) {
		if (PrefabRegistryHelper.IsHeadless) {
			return null;
		}

		Material template = PrefabShaderIds.FindWhiteSprayCanPaintMaterial();
		Material mat = template != null
			? new Material(template)
			: CreateFromResolvedShader(fallbackOwner);
		if (mat == null) {
			return null;
		}

		mat.name = materialName ?? "PrefabKitSurface";
		mat.mainTexture = albedo;
		mat.mainTextureOffset = Vector2.zero;
		mat.mainTextureScale = Vector2.one;
		mat.color = Color.white;
		mat.enableInstancing = true;
		mat.hideFlags = HideFlags.HideAndDontSave;

		PrefabMaterialHelper.ConfigureMatteMaterial(mat, glossiness: glossiness, metallic: 0f, clearMapsAndKeywords: true);
		mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;

		if (normalMap != null && mat.HasProperty(PrefabShaderIds.BumpMap)) {
			mat.SetTexture(PrefabShaderIds.BumpMap, normalMap);
			if (mat.HasProperty(PrefabShaderIds.BumpScale)) {
				mat.SetFloat(PrefabShaderIds.BumpScale, bumpScale);
			}
			mat.EnableKeyword("_NORMALMAP");
		}

		return mat;
	}

	/// <summary>
	/// Removes Unity's <c>" (Instance)"</c> tag and Blender's numeric <c>.001</c>–<c>.999</c>
	/// duplicate material suffix from <paramref name="rawName"/>.
	/// </summary>
	public static string StripBlenderSuffix(string rawName) {
		if (string.IsNullOrEmpty(rawName)) {
			return string.Empty;
		}

		string cleaned = rawName.Replace(" (Instance)", string.Empty).Trim();
		int dot = cleaned.LastIndexOf('.');
		if (dot > 0
			&& dot + 4 == cleaned.Length
			&& int.TryParse(cleaned.Substring(dot + 1), NumberStyles.None, CultureInfo.InvariantCulture, out _)) {
			return cleaned.Substring(0, dot);
		}
		return cleaned;
	}

	/// <summary>
	/// Remaps materials on all <see cref="MeshRenderer"/>s beneath <paramref name="modelRoot"/>
	/// onto matching vanilla materials collected from <paramref name="vanillaSources"/>,
	/// ignoring Blender numeric suffixes (<c>.001</c>, <c>.002</c>, etc.).
	/// </summary>
	public static void RemapModelMaterials(GameObject modelRoot, params Thing[] vanillaSources) {
		if (PrefabRegistryHelper.IsHeadless || modelRoot == null || vanillaSources == null || vanillaSources.Length == 0) {
			return;
		}

		Dictionary<string, Material> lookup = CollectVanillaMaterials(vanillaSources);
		if (lookup.Count == 0) {
			return;
		}

		foreach (MeshRenderer mr in modelRoot.GetComponentsInChildren<MeshRenderer>(includeInactive: true)) {
			RemapRendererMaterials(mr, lookup);
		}
	}

	/// <summary>
	/// Replaces every material slot on <paramref name="thing"/>'s <see cref="MeshRenderer"/>s
	/// whose cleaned name matches <paramref name="namePredicate"/> with <paramref name="replacement"/>,
	/// keeping <see cref="ThingRenderer.sharedMaterials"/> in sync.
	/// </summary>
	public static void ReplaceMatchingMaterials(Thing thing, Material replacement, Func<string, bool> namePredicate) {
		if (PrefabRegistryHelper.IsHeadless || thing == null || replacement == null || namePredicate == null) {
			return;
		}

		foreach (MeshRenderer mr in thing.GetComponentsInChildren<MeshRenderer>(includeInactive: true)) {
			ReplaceMatchingOnRenderer(thing, mr, replacement, namePredicate);
		}
	}

	private static Material CreateFromResolvedShader(Thing fallbackOwner) {
		Shader shader = PrefabMaterialHelper.ResolveStationeersShader(fallbackOwner);
		return shader != null ? new Material(shader) : null;
	}

	private static Dictionary<string, Material> CollectVanillaMaterials(Thing[] sources) {
		var lookup = new Dictionary<string, Material>(StringComparer.OrdinalIgnoreCase);
		for (int i = 0; i < sources.Length; i++) {
			AddSourceMaterials(sources[i], lookup);
		}
		return lookup;
	}

	/// <summary>
	/// Collects vanilla materials by cleaned name from <paramref name="vanillaTemplate"/> (or
	/// <paramref name="targetRenderer"/> when no template is supplied) and returns the first
	/// non-empty <see cref="Renderer.sharedMaterials"/> array encountered.
	/// </summary>
	internal static Material[] CollectVanillaMaterials(
		MeshRenderer targetRenderer,
		Thing vanillaTemplate,
		out Dictionary<string, Material> byName
	) {
		byName = new Dictionary<string, Material>(StringComparer.OrdinalIgnoreCase);
		MeshRenderer[] renderers = Array.Empty<MeshRenderer>();
		if (vanillaTemplate != null) {
			renderers = vanillaTemplate.GetComponentsInChildren<MeshRenderer>(includeInactive: true);
		} else if (targetRenderer != null) {
			renderers = new[] { targetRenderer };
		}

		Material[] firstMats = Array.Empty<Material>();
		for (int r = 0; r < renderers.Length; r++) {
			Material[] mats = renderers[r] != null ? renderers[r].sharedMaterials : null;
			if (mats == null || mats.Length == 0) {
				continue;
			}
			if (firstMats.Length == 0) {
				firstMats = mats;
			}
			RegisterMaterialsByName(mats, byName);
		}
		if (vanillaTemplate != null && vanillaTemplate.PaintableMaterial != null) {
			RegisterMaterialByName(vanillaTemplate.PaintableMaterial, byName);
		}
		return firstMats;
	}

	private static void AddSourceMaterials(Thing source, Dictionary<string, Material> lookup) {
		if (source == null) {
			return;
		}
		if (source.PaintableMaterial != null) {
			RegisterMaterialByName(source.PaintableMaterial, lookup);
		}

		foreach (MeshRenderer mr in source.GetComponentsInChildren<MeshRenderer>(includeInactive: true)) {
			if (mr == null || mr.sharedMaterials == null) {
				continue;
			}
			RegisterMaterialsByName(mr.sharedMaterials, lookup);
		}
	}

	private static void RegisterMaterialsByName(Material[] mats, Dictionary<string, Material> lookup) {
		for (int i = 0; i < mats.Length; i++) {
			RegisterMaterialByName(mats[i], lookup);
		}
	}

	private static void RegisterMaterialByName(Material mat, Dictionary<string, Material> lookup) {
		if (mat == null || string.IsNullOrEmpty(mat.name)) {
			return;
		}
		string key = StripBlenderSuffix(mat.name);
		if (!string.IsNullOrEmpty(key) && !lookup.ContainsKey(key)) {
			lookup[key] = mat;
		}
	}

	/// <summary>
	/// Clones <paramref name="renderer"/>'s <see cref="Renderer.sharedMaterials"/> array, applies
	/// <paramref name="selector"/> to each slot, and writes back (optionally syncing
	/// <see cref="ThingRenderer"/> when <paramref name="owner"/> is provided) only if any slot changed.
	/// </summary>
	internal static bool ReplaceRendererMaterialSlots(
		MeshRenderer renderer,
		Func<Material, int, Material> selector,
		Thing owner = null
	) {
		if (renderer == null || selector == null) {
			return false;
		}
		Material[] shared = renderer.sharedMaterials;
		if (shared == null || shared.Length == 0) {
			return false;
		}

		Material[] updated = new Material[shared.Length];
		bool changed = false;
		for (int i = 0; i < shared.Length; i++) {
			Material replacement = selector(shared[i], i);
			updated[i] = replacement;
			if (replacement != shared[i]) {
				changed = true;
			}
		}

		if (changed) {
			if (owner != null) {
				PrefabRegistryHelper.ApplySharedMaterials(owner, renderer, updated);
			} else {
				renderer.sharedMaterials = updated;
			}
		}
		return changed;
	}

	private static void RemapRendererMaterials(MeshRenderer mr, Dictionary<string, Material> lookup) {
		ReplaceRendererMaterialSlots(mr, (mat, _) => {
			if (mat == null) {
				return null;
			}
			string key = StripBlenderSuffix(mat.name);
			return lookup.TryGetValue(key, out Material vanillaMat) ? vanillaMat : mat;
		});
	}

	private static void ReplaceMatchingOnRenderer(
		Thing owner,
		MeshRenderer mr,
		Material replacement,
		Func<string, bool> namePredicate
	) {
		ReplaceRendererMaterialSlots(
			mr,
			(mat, _) => {
				string cleaned = mat != null && !string.IsNullOrEmpty(mat.name)
					? mat.name.Replace(" (Instance)", string.Empty).Trim()
					: string.Empty;
				return namePredicate(cleaned) ? replacement : mat;
			},
			owner
		);
	}

	/// <summary>
	/// Clones <paramref name="filter"/>'s mesh, projects world-space box-mapped UVs onto vertices
	/// belonging to submeshes whose material name matches <paramref name="slotPredicate"/>, assigns
	/// the clone to <paramref name="filter"/>, and returns it so the caller can destroy it on cleanup.
	/// Returns <c>null</c> on headless servers or when no submesh matches.
	/// </summary>
	public static Mesh ApplyWorldAlignedUvs(
		MeshFilter filter,
		MeshRenderer renderer,
		Func<string, bool> slotPredicate,
		float tileMeters = 2.0f
	) =>
		PrefabWorldUvHelper.ApplyWorldAlignedUvs(filter, renderer, slotPredicate, tileMeters);

	/// <summary>
	/// Finds <paramref name="childName"/> under <paramref name="root"/> and applies world-aligned
	/// UVs to submeshes matching <paramref name="slotPredicate"/>, returning the cloned mesh or <c>null</c>.
	/// </summary>
	public static Mesh ApplyWorldAlignedUvs(
		Transform root,
		string childName,
		Func<string, bool> slotPredicate,
		float tileMeters = 2.0f
	) {
		if (root == null || string.IsNullOrEmpty(childName)) {
			return null;
		}
		Transform child = PrefabRegistryHelper.FindChildByNames(root, childName);
		if (child == null) {
			return null;
		}
		return PrefabWorldUvHelper.ApplyWorldAlignedUvs(
			child.GetComponent<MeshFilter>(),
			child.GetComponent<MeshRenderer>(),
			slotPredicate,
			tileMeters
		);
	}
}

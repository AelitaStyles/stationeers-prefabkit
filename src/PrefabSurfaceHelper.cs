// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.Linq;
using Assets.Scripts.Objects;
using Assets.Scripts.Objects.Items;
using UnityEngine;

namespace Stationeers.PrefabKit;

/// <summary>
/// Helpers for creating Stationeers <c>StandardInstanced</c> textured/normal-mapped surface
/// materials, remapping Blender-suffixed materials from vanilla prefabs, and swapping renderer
/// materials while keeping <see cref="ThingRenderer"/> caches in sync.
/// </summary>
public static class PrefabSurfaceHelper {
	private static readonly int BumpMapId = Shader.PropertyToID("_BumpMap");
	private static readonly int BumpScaleId = Shader.PropertyToID("_BumpScale");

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

		Material template = Prefab.Find<SprayCan>("ItemSprayCanWhite")?.PaintMaterial;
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
		mat.hideFlags = HideFlags.HideAndDontSave;

		PrefabMaterialHelper.ConfigureMatteMaterial(mat, glossiness: glossiness, metallic: 0f, clearMapsAndKeywords: true);
		mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;

		if (normalMap != null && mat.HasProperty(BumpMapId)) {
			mat.SetTexture(BumpMapId, normalMap);
			if (mat.HasProperty(BumpScaleId)) {
				mat.SetFloat(BumpScaleId, bumpScale);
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
		if (dot > 0 && dot + 4 == cleaned.Length && int.TryParse(cleaned.Substring(dot + 1), out _)) {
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

	private static void AddSourceMaterials(Thing source, Dictionary<string, Material> lookup) {
		if (source == null) {
			return;
		}
		if (source.PaintableMaterial != null) {
			string paintKey = StripBlenderSuffix(source.PaintableMaterial.name);
			if (!lookup.ContainsKey(paintKey)) {
				lookup[paintKey] = source.PaintableMaterial;
			}
		}

		foreach (MeshRenderer mr in source.GetComponentsInChildren<MeshRenderer>(includeInactive: true)) {
			if (mr == null || mr.sharedMaterials == null) {
				continue;
			}
			foreach (Material mat in mr.sharedMaterials.Where(m => m != null && !string.IsNullOrEmpty(m.name))) {
				string key = StripBlenderSuffix(mat.name);
				if (!lookup.ContainsKey(key)) {
					lookup[key] = mat;
				}
			}
		}
	}

	private static void RemapRendererMaterials(MeshRenderer mr, Dictionary<string, Material> lookup) {
		if (mr == null || mr.sharedMaterials == null) {
			return;
		}

		Material[] mats = mr.sharedMaterials;
		bool changed = false;
		for (int i = 0; i < mats.Length; i++) {
			if (mats[i] == null) {
				continue;
			}
			string key = StripBlenderSuffix(mats[i].name);
			if (lookup.TryGetValue(key, out Material vanillaMat) && mats[i] != vanillaMat) {
				mats[i] = vanillaMat;
				changed = true;
			}
		}

		if (changed) {
			mr.sharedMaterials = mats;
		}
	}

	private static void ReplaceMatchingOnRenderer(
		Thing owner,
		MeshRenderer mr,
		Material replacement,
		Func<string, bool> namePredicate
	) {
		if (mr == null || mr.sharedMaterials == null || mr.sharedMaterials.Length == 0) {
			return;
		}

		Material[] mats = mr.sharedMaterials;
		bool changed = false;
		for (int i = 0; i < mats.Length; i++) {
			string cleaned = mats[i] != null && !string.IsNullOrEmpty(mats[i].name)
				? mats[i].name.Replace(" (Instance)", string.Empty).Trim()
				: string.Empty;
			if (namePredicate(cleaned) && mats[i] != replacement) {
				mats[i] = replacement;
				changed = true;
			}
		}

		if (changed) {
			PrefabRegistryHelper.ApplySharedMaterials(owner, mr, mats);
		}
	}
}

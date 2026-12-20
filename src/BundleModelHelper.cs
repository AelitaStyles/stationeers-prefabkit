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
/// Internal shader resolution and rebinding helpers backing <see cref="PrefabMaterialHelper"/>.
/// </summary>
internal static class BundleShaderHelper {
	private const string ErrorShaderName = "Hidden/InternalErrorShader";
	private static readonly int MetallicId = Shader.PropertyToID("_Metallic");
	private static readonly int GlossinessId = Shader.PropertyToID("_Glossiness");

	internal static Shader ResolveStationeersShader(Thing vanillaTemplate) {
		if (vanillaTemplate != null) {
			Shader fromTemplate = FindShaderOnTemplate(vanillaTemplate);
			if (fromTemplate != null) {
				return fromTemplate;
			}
		}

		Shader sprayCanShader = Prefab.Find<SprayCan>("ItemSprayCanWhite")?.PaintMaterial?.shader;
		return IsValidShader(sprayCanShader) ? sprayCanShader : Shader.Find("Standard");
	}

	private static Shader FindShaderOnTemplate(Thing vanillaTemplate) {
		Shader paintable = vanillaTemplate.PaintableMaterial?.shader;
		if (IsValidShader(paintable)) {
			return paintable;
		}

		foreach (MeshRenderer mr in vanillaTemplate.GetComponentsInChildren<MeshRenderer>(true)) {
			Shader candidate = FindValidRendererShader(mr);
			if (candidate != null) {
				return candidate;
			}
		}
		return null;
	}

	private static Shader FindValidRendererShader(MeshRenderer renderer) {
		if (renderer == null || renderer.sharedMaterials == null) {
			return null;
		}
		Material[] mats = renderer.sharedMaterials;
		for (int i = 0; i < mats.Length; i++) {
			Shader candidate = mats[i]?.shader;
			if (IsValidShader(candidate)) {
				return candidate;
			}
		}
		return null;
	}

	internal static void RebindBundleShaders(
		GameObject root,
		Shader targetShader,
		float? metallic,
		float? glossiness
	) {
		if (root == null || PrefabRegistryHelper.IsHeadless) {
			return;
		}

		Shader resolved = targetShader ?? Shader.Find("Standard");
		HashSet<Material> visited = new();

		foreach (MeshRenderer mr in root.GetComponentsInChildren<MeshRenderer>(true)) {
			RebindRendererShaders(mr, resolved, metallic, glossiness, visited);
		}
	}

	private static void RebindRendererShaders(
		MeshRenderer renderer,
		Shader resolved,
		float? metallic,
		float? glossiness,
		HashSet<Material> visited
	) {
		if (renderer == null || renderer.sharedMaterials == null) {
			return;
		}
		Material[] mats = renderer.sharedMaterials;
		for (int i = 0; i < mats.Length; i++) {
			Material mat = mats[i];
			if (mat == null || !visited.Add(mat)) {
				continue;
			}
			RebindSingleMaterial(mat, resolved, metallic, glossiness);
		}
	}

	private static void RebindSingleMaterial(Material mat, Shader resolved, float? metallic, float? glossiness) {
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

	private static bool IsValidShader(Shader shader) =>
		shader != null && !string.Equals(shader.name, ErrorShaderName, StringComparison.Ordinal);

	private static bool ShouldRebindShader(Shader shader) =>
		shader == null
		|| string.Equals(shader.name, "Standard", StringComparison.Ordinal)
		|| string.Equals(shader.name, ErrorShaderName, StringComparison.Ordinal);
}

/// <summary>
/// Internal implementation helpers for vanilla material mapping and bundle model instantiation
/// backing <see cref="PrefabMaterialHelper"/>.
/// </summary>
internal static class BundleModelHelper {
	private static readonly List<Material> TrackedMaterials = new();

	internal static bool ApplyBundleMeshAndMaterials(
		GameObject target,
		GameObject bundleModel,
		Thing vanillaTemplate,
		bool trackForReset
	) {
		if (target == null || bundleModel == null || PrefabRegistryHelper.IsHeadless) {
			return false;
		}

		bool applied = CopyFirstMesh(target, bundleModel);
		if (CopyFirstRendererMaterials(target, bundleModel, vanillaTemplate, trackForReset)) {
			applied = true;
		}

		if (applied) {
			BundleShaderHelper.RebindBundleShaders(target, BundleShaderHelper.ResolveStationeersShader(vanillaTemplate), null, null);
		}
		return applied;
	}

	private static bool CopyFirstMesh(GameObject target, GameObject bundleModel) {
		MeshFilter targetFilter = target.GetComponentInChildren<MeshFilter>(true);
		MeshFilter sourceFilter = bundleModel.GetComponentInChildren<MeshFilter>(true);
		if (targetFilter == null || sourceFilter == null || sourceFilter.sharedMesh == null) {
			return false;
		}
		targetFilter.sharedMesh = sourceFilter.sharedMesh;
		return true;
	}

	private static bool CopyFirstRendererMaterials(
		GameObject target,
		GameObject bundleModel,
		Thing vanillaTemplate,
		bool trackForReset
	) {
		MeshRenderer targetRenderer = target.GetComponentInChildren<MeshRenderer>(true);
		MeshRenderer sourceRenderer = bundleModel.GetComponentInChildren<MeshRenderer>(true);
		if (targetRenderer == null || sourceRenderer == null) {
			return false;
		}
		Material[] sourceMats = sourceRenderer.sharedMaterials;
		if (sourceMats == null || sourceMats.Length == 0) {
			return false;
		}

		Material[] vanillaMaterials = CollectVanillaMaterials(targetRenderer, vanillaTemplate, out Dictionary<string, Material> vanillaByName);
		targetRenderer.sharedMaterials = MapBundleMaterials(sourceMats, vanillaMaterials, vanillaByName, trackForReset);
		return true;
	}

	internal static GameObject InstantiateBundleModel(
		Thing target,
		GameObject bundleModel,
		Thing vanillaTemplate,
		Vector3? eulerCorrection,
		bool alignToVanillaBounds,
		bool trackForReset,
		bool preserveBundleTransform
	) {
		if (target == null || bundleModel == null || PrefabRegistryHelper.IsHeadless) {
			return null;
		}

		bool hasVanillaBounds = TryGetVanillaLocalBounds(target, alignToVanillaBounds, out Bounds vanillaLocalBounds);
		MeshRenderer vanillaRenderer = target.GetComponentInChildren<MeshRenderer>(true);
		Material[] vanillaMaterials = CollectVanillaMaterials(vanillaRenderer, vanillaTemplate, out Dictionary<string, Material> vanillaByName);

		GameObject modelRoot = CreateModelInstance(target, bundleModel, eulerCorrection, preserveBundleTransform);
		PrefabRegistryHelper.SetLayerRecursively(modelRoot, target.gameObject.layer);
		PrefabRegistryHelper.StripMeshComponents(
			target.gameObject,
			exclude: t => t != null && t.IsChildOf(modelRoot.transform)
		);

		if (hasVanillaBounds) {
			AlignModelToBounds(target.transform, modelRoot, vanillaLocalBounds);
		}

		ApplyMappedMaterialsToHierarchy(modelRoot, vanillaMaterials, vanillaByName, trackForReset);
		BundleShaderHelper.RebindBundleShaders(modelRoot, BundleShaderHelper.ResolveStationeersShader(vanillaTemplate ?? target), null, null);
		target.Renderers?.Clear();
		target.RocketRenderers?.Clear();
		return modelRoot;
	}

	private static bool TryGetVanillaLocalBounds(Thing target, bool alignToVanillaBounds, out Bounds bounds) {
		bounds = default;
		if (!alignToVanillaBounds) {
			return false;
		}
		MeshFilter vanillaFilter = target.GetComponentInChildren<MeshFilter>(true);
		if (vanillaFilter == null || vanillaFilter.sharedMesh == null) {
			return false;
		}
		bounds = ComputeLocalBounds(target.transform, vanillaFilter);
		return true;
	}

	private static GameObject CreateModelInstance(
		Thing target,
		GameObject bundleModel,
		Vector3? eulerCorrection,
		bool preserveBundleTransform
	) {
		GameObject modelRoot = Object.Instantiate(bundleModel, target.transform, false);
		modelRoot.name = $"{target.PrefabName}_Model";
		if (preserveBundleTransform) {
			modelRoot.transform.localPosition = bundleModel.transform.localPosition;
			modelRoot.transform.localRotation = eulerCorrection.HasValue
				? Quaternion.Euler(eulerCorrection.Value) * bundleModel.transform.localRotation
				: bundleModel.transform.localRotation;
			modelRoot.transform.localScale = bundleModel.transform.localScale;
		} else {
			modelRoot.transform.localPosition = Vector3.zero;
			modelRoot.transform.localRotation = eulerCorrection.HasValue
				? Quaternion.Euler(eulerCorrection.Value)
				: Quaternion.identity;
			modelRoot.transform.localScale = Vector3.one;
			ResetSingleGlbChildTransform(modelRoot);
		}
		return modelRoot;
	}

	/// <summary>
	/// When <c>preserveBundleTransform</c> is <c>false</c> on a GLB wrapper containing a single root
	/// mesh node, clears that child's Blender/glTF object transform so <c>eulerCorrection</c> and
	/// bounds alignment match legacy single-object FBX prefabs.
	/// </summary>
	private static void ResetSingleGlbChildTransform(GameObject modelRoot) {
		MeshFilter[] filters = modelRoot.GetComponentsInChildren<MeshFilter>(true);
		if (filters == null || filters.Length != 1 || filters[0] == null) {
			return;
		}
		Transform meshTf = filters[0].transform;
		if (meshTf != modelRoot.transform && meshTf.parent == modelRoot.transform) {
			meshTf.localPosition = Vector3.zero;
			meshTf.localRotation = Quaternion.identity;
			meshTf.localScale = Vector3.one;
		}
	}

	private static void AlignModelToBounds(Transform targetRoot, GameObject modelRoot, Bounds vanillaLocalBounds) {
		MeshFilter modelFilter = modelRoot.GetComponentInChildren<MeshFilter>(true);
		if (modelFilter == null || modelFilter.sharedMesh == null) {
			return;
		}

		Bounds modelLocalBounds = ComputeLocalBounds(targetRoot, modelFilter);
		if (modelLocalBounds.size.magnitude > 0.0001f && vanillaLocalBounds.size.magnitude > 0.0001f) {
			float scaleRatio = vanillaLocalBounds.size.magnitude / modelLocalBounds.size.magnitude;
			modelRoot.transform.localScale *= scaleRatio;
			modelLocalBounds = ComputeLocalBounds(targetRoot, modelFilter);
		}
		modelRoot.transform.localPosition += vanillaLocalBounds.center - modelLocalBounds.center;
	}

	private static void ApplyMappedMaterialsToHierarchy(
		GameObject modelRoot,
		Material[] vanillaMaterials,
		Dictionary<string, Material> vanillaByName,
		bool trackForReset
	) {
		foreach (MeshRenderer mr in modelRoot.GetComponentsInChildren<MeshRenderer>(true)) {
			if (mr.sharedMaterials == null || mr.sharedMaterials.Length == 0) {
				continue;
			}
			mr.sharedMaterials = MapBundleMaterials(mr.sharedMaterials, vanillaMaterials, vanillaByName, trackForReset);
		}
	}

	private static Material[] CollectVanillaMaterials(
		MeshRenderer targetRenderer,
		Thing vanillaTemplate,
		out Dictionary<string, Material> byName
	) {
		byName = new Dictionary<string, Material>(StringComparer.OrdinalIgnoreCase);
		MeshRenderer[] renderers = ResolveVanillaRenderers(targetRenderer, vanillaTemplate);
		Material[] firstMats = Array.Empty<Material>();
		for (int r = 0; r < renderers.Length; r++) {
			Material[] mats = renderers[r] != null ? renderers[r].sharedMaterials : null;
			if (mats == null || mats.Length == 0) {
				continue;
			}
			if (firstMats.Length == 0) {
				firstMats = mats;
			}
			RegisterVanillaMaterialsByName(mats, byName);
		}
		if (vanillaTemplate != null && vanillaTemplate.PaintableMaterial != null) {
			RegisterVanillaMaterialByName(vanillaTemplate.PaintableMaterial, byName);
		}
		return firstMats;
	}

	private static MeshRenderer[] ResolveVanillaRenderers(MeshRenderer targetRenderer, Thing vanillaTemplate) {
		if (vanillaTemplate != null) {
			return vanillaTemplate.GetComponentsInChildren<MeshRenderer>(true);
		}
		return targetRenderer != null ? new[] { targetRenderer } : Array.Empty<MeshRenderer>();
	}

	private static void RegisterVanillaMaterialsByName(Material[] mats, Dictionary<string, Material> byName) {
		for (int i = 0; i < mats.Length; i++) {
			RegisterVanillaMaterialByName(mats[i], byName);
		}
	}

	private static void RegisterVanillaMaterialByName(Material mat, Dictionary<string, Material> byName) {
		if (mat == null || string.IsNullOrEmpty(mat.name)) {
			return;
		}
		string cleanName = PrefabSurfaceHelper.StripBlenderSuffix(mat.name);
		if (!string.IsNullOrEmpty(cleanName) && !byName.ContainsKey(cleanName)) {
			byName[cleanName] = mat;
		}
	}

	private static Material[] MapBundleMaterials(
		Material[] sourceMats,
		Material[] vanillaMaterials,
		Dictionary<string, Material> vanillaByName,
		bool trackForReset
	) {
		Material[] result = new Material[sourceMats.Length];
		for (int i = 0; i < sourceMats.Length; i++) {
			result[i] = ResolveSingleBundleMaterial(sourceMats[i], i, vanillaMaterials, vanillaByName, trackForReset);
		}
		return result;
	}

	private static Material ResolveSingleBundleMaterial(
		Material src,
		int index,
		Material[] vanillaMaterials,
		Dictionary<string, Material> vanillaByName,
		bool trackForReset
	) {
		if (src == null) {
			return null;
		}

		bool hasTexture = src.HasProperty("_MainTex") && src.mainTexture != null;
		if (!hasTexture) {
			Material vanillaMatch = FindVanillaMaterialMatch(src, index, vanillaMaterials, vanillaByName);
			if (vanillaMatch != null) {
				return vanillaMatch;
			}
		}

		Material clone = new(src);
		if (trackForReset) {
			TrackedMaterials.Add(clone);
		}
		return clone;
	}

	private static Material FindVanillaMaterialMatch(
		Material src,
		int index,
		Material[] vanillaMaterials,
		Dictionary<string, Material> vanillaByName
	) {
		// When an FBX/GLB material has no texture packed, reuse the matching vanilla Stationeers material
		// by name (ignoring Blender .001 suffixes), or by index only for untextured default placeholders.
		string srcName = PrefabSurfaceHelper.StripBlenderSuffix(src.name);
		if (!string.IsNullOrEmpty(srcName) && vanillaByName.TryGetValue(srcName, out Material vanillaMat)) {
			return vanillaMat;
		}
		if (IsDefaultPlaceholderMaterial(src) && index < vanillaMaterials.Length && vanillaMaterials[index] != null) {
			return vanillaMaterials[index];
		}
		return null;
	}

	private static bool IsDefaultPlaceholderMaterial(Material mat) {
		if (mat == null || !mat.HasProperty("_Color")) {
			return true;
		}
		Color c = mat.color;
		// Unity/Blender untextured FBX defaults are neutral grey/white (R == G == B >= 0.75).
		return Mathf.Abs(c.r - c.g) < 0.02f && Mathf.Abs(c.g - c.b) < 0.02f && c.r >= 0.75f;
	}

	private static Bounds ComputeLocalBounds(Transform root, MeshFilter mf) {
		Bounds meshBounds = mf.sharedMesh.bounds;
		Vector3 min = meshBounds.min;
		Vector3 max = meshBounds.max;
		Matrix4x4 toRoot = root.worldToLocalMatrix * mf.transform.localToWorldMatrix;

		Bounds result = new(toRoot.MultiplyPoint3x4(min), Vector3.zero);
		result.Encapsulate(toRoot.MultiplyPoint3x4(new Vector3(min.x, min.y, max.z)));
		result.Encapsulate(toRoot.MultiplyPoint3x4(new Vector3(min.x, max.y, min.z)));
		result.Encapsulate(toRoot.MultiplyPoint3x4(new Vector3(min.x, max.y, max.z)));
		result.Encapsulate(toRoot.MultiplyPoint3x4(new Vector3(max.x, min.y, min.z)));
		result.Encapsulate(toRoot.MultiplyPoint3x4(new Vector3(max.x, min.y, max.z)));
		result.Encapsulate(toRoot.MultiplyPoint3x4(new Vector3(max.x, max.y, min.z)));
		result.Encapsulate(toRoot.MultiplyPoint3x4(max));
		return result;
	}

	internal static void Reset() {
		for (int i = 0; i < TrackedMaterials.Count; i++) {
			if (TrackedMaterials[i] != null) {
				Object.Destroy(TrackedMaterials[i]);
			}
		}
		TrackedMaterials.Clear();
	}
}

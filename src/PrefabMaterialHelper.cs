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
	private static readonly List<Material> TrackedMaterials = new();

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

	/// <summary>
	/// Copies the first <see cref="MeshFilter.sharedMesh"/> and cloned <see cref="MeshRenderer.sharedMaterials"/>
	/// from <paramref name="bundleModel"/> onto <paramref name="target"/>, rebinding bundle shaders to the
	/// resolved Stationeers surface shader and optionally tracking cloned materials for <see cref="Reset"/>.
	/// </summary>
	public static bool ApplyBundleMeshAndMaterials(
		GameObject target,
		GameObject bundleModel,
		Thing vanillaTemplate = null,
		bool trackForReset = true
	) {
		if (target == null || bundleModel == null || PrefabRegistryHelper.IsHeadless) {
			return false;
		}

		bool applied = false;
		MeshFilter targetFilter = target.GetComponentInChildren<MeshFilter>(true);
		MeshFilter sourceFilter = bundleModel.GetComponentInChildren<MeshFilter>(true);
		if (targetFilter != null && sourceFilter != null && sourceFilter.sharedMesh != null) {
			targetFilter.sharedMesh = sourceFilter.sharedMesh;
			applied = true;
		}

		MeshRenderer targetRenderer = target.GetComponentInChildren<MeshRenderer>(true);
		MeshRenderer sourceRenderer = bundleModel.GetComponentInChildren<MeshRenderer>(true);
		if (
			targetRenderer != null
			&& sourceRenderer != null
			&& sourceRenderer.sharedMaterials != null
			&& sourceRenderer.sharedMaterials.Length > 0
		) {
			Material[] vanillaMaterials = CollectVanillaMaterials(targetRenderer, vanillaTemplate, out Dictionary<string, Material> vanillaByName);
			targetRenderer.sharedMaterials = MapBundleMaterials(sourceRenderer.sharedMaterials, vanillaMaterials, vanillaByName, trackForReset);
			applied = true;
		}

		if (applied) {
			RebindBundleShaders(target, ResolveStationeersShader(vanillaTemplate));
		}

		return applied;
	}

	/// <summary>
	/// Instantiates <paramref name="bundleModel"/> as a child of <paramref name="target"/> (preserving
	/// FBX import transforms), strips the cloned vanilla meshes, maps untextured FBX materials back onto
	/// <paramref name="vanillaTemplate"/>'s real Stationeers materials by name, optionally aligns scale
	/// and centre to the vanilla mesh bounds, and clears <c>Renderers</c>/<c>RocketRenderers</c> caches.
	/// </summary>
	public static GameObject InstantiateBundleModel(
		Thing target,
		GameObject bundleModel,
		Thing vanillaTemplate = null,
		Vector3? eulerCorrection = null,
		bool alignToVanillaBounds = true,
		bool trackForReset = true
	) {
		if (target == null || bundleModel == null || PrefabRegistryHelper.IsHeadless) {
			return null;
		}

		MeshFilter vanillaFilter = target.GetComponentInChildren<MeshFilter>(true);
		bool hasVanillaBounds = alignToVanillaBounds && vanillaFilter != null && vanillaFilter.sharedMesh != null;
		Bounds vanillaLocalBounds = hasVanillaBounds
			? ComputeLocalBounds(target.transform, vanillaFilter)
			: default;

		MeshRenderer vanillaRenderer = target.GetComponentInChildren<MeshRenderer>(true);
		Material[] vanillaMaterials = CollectVanillaMaterials(vanillaRenderer, vanillaTemplate, out Dictionary<string, Material> vanillaByName);

		GameObject modelRoot = Object.Instantiate(bundleModel, target.transform, false);
		modelRoot.name = $"{target.PrefabName}_Model";
		modelRoot.transform.localPosition = Vector3.zero;
		modelRoot.transform.localRotation = eulerCorrection.HasValue
			? Quaternion.Euler(eulerCorrection.Value)
			: Quaternion.identity;
		modelRoot.transform.localScale = Vector3.one;
		PrefabRegistryHelper.SetLayerRecursively(modelRoot, target.gameObject.layer);

		PrefabRegistryHelper.StripMeshComponents(
			target.gameObject,
			exclude: t => t != null && t.IsChildOf(modelRoot.transform)
		);

		if (hasVanillaBounds) {
			MeshFilter modelFilter = modelRoot.GetComponentInChildren<MeshFilter>(true);
			if (modelFilter != null && modelFilter.sharedMesh != null) {
				Bounds modelLocalBounds = ComputeLocalBounds(target.transform, modelFilter);
				if (modelLocalBounds.size.magnitude > 0.0001f && vanillaLocalBounds.size.magnitude > 0.0001f) {
					float scaleRatio = vanillaLocalBounds.size.magnitude / modelLocalBounds.size.magnitude;
					modelRoot.transform.localScale = Vector3.one * scaleRatio;
					modelLocalBounds = ComputeLocalBounds(target.transform, modelFilter);
				}
				modelRoot.transform.localPosition += vanillaLocalBounds.center - modelLocalBounds.center;
			}
		}

		foreach (MeshRenderer mr in modelRoot.GetComponentsInChildren<MeshRenderer>(true)) {
			if (mr.sharedMaterials == null || mr.sharedMaterials.Length == 0) {
				continue;
			}
			mr.sharedMaterials = MapBundleMaterials(mr.sharedMaterials, vanillaMaterials, vanillaByName, trackForReset);
		}

		RebindBundleShaders(modelRoot, ResolveStationeersShader(vanillaTemplate ?? target));
		target.Renderers?.Clear();
		target.RocketRenderers?.Clear();
		return modelRoot;
	}

	private static Material[] CollectVanillaMaterials(
		MeshRenderer targetRenderer,
		Thing vanillaTemplate,
		out Dictionary<string, Material> byName
	) {
		byName = new Dictionary<string, Material>(StringComparer.OrdinalIgnoreCase);
		MeshRenderer sourceRenderer = vanillaTemplate != null
			? vanillaTemplate.GetComponentInChildren<MeshRenderer>(true)
			: targetRenderer;
		Material[] mats = sourceRenderer != null ? sourceRenderer.sharedMaterials : null;
		if (mats == null) {
			return null;
		}
		foreach (Material mat in mats) {
			if (mat != null && !string.IsNullOrEmpty(mat.name)) {
				string cleanName = mat.name.Replace(" (Instance)", string.Empty).Trim();
				byName[cleanName] = mat;
			}
		}
		return mats;
	}

	private static Material[] MapBundleMaterials(
		Material[] sourceMats,
		Material[] vanillaMaterials,
		Dictionary<string, Material> vanillaByName,
		bool trackForReset
	) {
		Material[] result = new Material[sourceMats.Length];
		for (int i = 0; i < sourceMats.Length; i++) {
			Material src = sourceMats[i];
			bool hasTexture = src != null && src.HasProperty("_MainTex") && src.mainTexture != null;
			string srcName = src != null
				? src.name.Replace(" (Instance)", string.Empty).Trim()
				: string.Empty;

			// When an FBX material has no texture packed, reuse the matching vanilla Stationeers material
			// by name, or by index only when the FBX material is an untextured default white/grey placeholder.
			if (!hasTexture && !string.IsNullOrEmpty(srcName) && vanillaByName.TryGetValue(srcName, out Material vanillaMat)) {
				result[i] = vanillaMat;
				continue;
			}
			if (!hasTexture && IsDefaultPlaceholderMaterial(src) && vanillaMaterials != null && i < vanillaMaterials.Length && vanillaMaterials[i] != null) {
				result[i] = vanillaMaterials[i];
				continue;
			}
			if (src == null) {
				continue;
			}

			Material clone = new(src);
			result[i] = clone;
			if (trackForReset) {
				TrackedMaterials.Add(clone);
			}
		}
		return result;
	}

	private static bool IsDefaultPlaceholderMaterial(Material mat) {
		if (mat == null) {
			return true;
		}
		if (!mat.HasProperty("_Color")) {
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

	/// <summary>
	/// Destroys cloned materials tracked by <see cref="ApplyBundleMeshAndMaterials"/> (typically on <c>Prefab.Clear</c>).
	/// </summary>
	public static void Reset() {
		for (int i = 0; i < TrackedMaterials.Count; i++) {
			if (TrackedMaterials[i] != null) {
				Object.Destroy(TrackedMaterials[i]);
			}
		}
		TrackedMaterials.Clear();
	}

	private static bool IsValidShader(Shader shader) =>
		shader != null && !string.Equals(shader.name, ErrorShaderName, StringComparison.Ordinal);

	private static bool ShouldRebindShader(Shader shader) =>
		shader == null
		|| string.Equals(shader.name, "Standard", StringComparison.Ordinal)
		|| string.Equals(shader.name, ErrorShaderName, StringComparison.Ordinal);
}

// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using Assets.Scripts;
using Assets.Scripts.Objects;
using Assets.Scripts.Objects.Motherboards;
using UnityEngine;

namespace Stationeers.PrefabKit;

/// <summary>
/// Helpers for applying vanilla <see cref="ColorType"/> swatches and binding single-material
/// item meshes with bounds fitting and 3D thumbnail rendering.
/// </summary>
public static class PrefabSwatchHelper {
	/// <summary>Applies a <see cref="ColorType"/> swatch and its paintable material onto <paramref name="prefab"/>.</summary>
	public static void ApplySwatch(Thing prefab, ColorType colorType, bool setInteractColor = false) {
		if (prefab == null) {
			return;
		}
		ColorSwatch swatch = GameManager.GetColorSwatch((int)colorType);
		if (swatch == null) {
			return;
		}
		prefab.CustomColor = swatch;
		if (swatch.Normal != null) {
			prefab.PaintableMaterial = swatch.Normal;
		}
		if (setInteractColor && prefab.InteractColor != null) {
			prefab.InteractColor.State = (int)colorType;
		}
	}

	/// <summary>
	/// Binds a single-material <paramref name="mesh"/> onto <paramref name="prefab"/>, applies
	/// <paramref name="colorType"/>, rebuilds <see cref="Thing.Renderers"/>, fits bounds, and renders a 3D thumbnail.
	/// </summary>
	public static Sprite ApplySingleMeshWithSwatch(
		Thing prefab,
		Mesh mesh,
		ColorType colorType,
		Vector3 viewDir,
		Thing fallbackSource = null,
		float cameraRollDeg = 0f
	) {
		if (PrefabRegistryHelper.IsHeadless || prefab == null || mesh == null) {
			return null;
		}
		if (!TryFindPrimaryMesh(prefab, out MeshFilter mf, out MeshRenderer mr)) {
			return null;
		}

		ApplySwatch(prefab, colorType);
		Material mat = ResolvePrimaryMaterial(prefab, mr);
		mf.sharedMesh = mesh;
		if (mat != null) {
			mr.sharedMaterials = new[] { mat };
		}

		PrefabRegistryHelper.RebuildThingRenderers(prefab, mr);
		PrefabRegistryHelper.FitBoundsToModel(
			prefab,
			mf.gameObject,
			stripMeshColliders: true,
			addBoxColliderIfMissing: true
		);
		return PrefabThumbnailRenderer.AssignRenderedThumbnail(
			prefab,
			viewDir: viewDir,
			cameraRollDeg: cameraRollDeg,
			fallbackSource: fallbackSource
		);
	}

	private static bool TryFindPrimaryMesh(Thing prefab, out MeshFilter mf, out MeshRenderer mr) {
		MeshFilter directFilter = prefab.GetComponent<MeshFilter>();
		mf = directFilter != null ? directFilter : prefab.GetComponentInChildren<MeshFilter>(includeInactive: true);
		MeshRenderer directRenderer = prefab.GetComponent<MeshRenderer>();
		mr = directRenderer != null ? directRenderer : prefab.GetComponentInChildren<MeshRenderer>(includeInactive: true);
		return mf != null && mr != null;
	}

	private static Material ResolvePrimaryMaterial(Thing prefab, MeshRenderer mr) {
		if (prefab.PaintableMaterial != null) {
			return prefab.PaintableMaterial;
		}
		Material[] shared = mr.sharedMaterials;
		return shared != null && shared.Length > 0 ? shared[0] : null;
	}
}

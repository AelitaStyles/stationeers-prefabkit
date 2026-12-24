// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using Assets.Scripts;
using Assets.Scripts.Objects;
using UnityEngine;

namespace Stationeers.PrefabKit;

/// <summary>
/// Helpers for swapping meshes on live <see cref="Thing"/> instances and registering
/// additional child <see cref="MeshRenderer"/>s for Stationeers spray-painting.
/// </summary>
public static class PrefabMeshOverrideHelper {
	/// <summary>
	/// Replaces <paramref name="target"/>'s <see cref="MeshFilter.sharedMesh"/> and keeps any matching
	/// <see cref="ThingRenderer.SharedMesh"/> on <paramref name="owner"/> in sync.
	/// </summary>
	public static void SwapRendererMesh(Thing owner, Transform target, Mesh mesh) {
		if (PrefabRegistryHelper.IsHeadless || owner == null || target == null || mesh == null) {
			return;
		}
		MeshFilter filter = target.GetComponent<MeshFilter>();
		if (filter != null) {
			filter.sharedMesh = mesh;
		}
		MeshRenderer mr = target.GetComponent<MeshRenderer>();
		ThingRenderer tr = mr != null ? PrefabRegistryHelper.FindThingRenderer(owner, mr) : null;
		if (tr != null) {
			tr.SharedMesh = mesh;
		}
	}

	/// <summary>
	/// Registers <paramref name="renderer"/> in <paramref name="owner"/>'s <see cref="Thing.Renderers"/>
	/// and appends <see cref="CustomColorMapping"/> entries to <see cref="Thing._customMaterials"/> for
	/// paintable submeshes matching <paramref name="isPaintableSubmesh"/> (skipping non-paintable glass, etc.).
	/// </summary>
	public static ThingRenderer RegisterPaintableRenderer(
		Thing owner,
		MeshRenderer renderer,
		Func<int, bool> isPaintableSubmesh = null
	) {
		if (PrefabRegistryHelper.IsHeadless || owner == null || renderer == null) {
			return null;
		}

		owner.Renderers ??= new List<ThingRenderer>();
		ThingRenderer tr = PrefabRegistryHelper.FindThingRenderer(owner, renderer);
		if (tr == null) {
			tr = new ThingRenderer(owner, renderer);
			owner.Renderers.Add(tr);
		}

		PrefabRegistryHelper.EnsureRendererPropertyDictionaries(owner);
		RegisterCustomColorMappings(owner, tr, renderer, isPaintableSubmesh);
		return tr;
	}

	private static void RegisterCustomColorMappings(
		Thing owner,
		ThingRenderer tr,
		MeshRenderer renderer,
		Func<int, bool> isPaintableSubmesh
	) {
		Material[] mats = renderer.sharedMaterials;
		if (mats == null || mats.Length == 0) {
			return;
		}

		owner._customMaterials ??= new List<CustomColorMapping>();
		int colorIndex = owner.CustomColor != null
			? owner.CustomColor.Index
			: GameManager.GetColorIndex(owner.PaintableMaterial);

		for (int i = 0; i < mats.Length; i++) {
			if ((isPaintableSubmesh == null || isPaintableSubmesh(i))
				&& IsPaintableMaterial(owner, mats[i])
				&& !HasCustomColorMapping(owner._customMaterials, tr, i)) {
				owner._customMaterials.Add(new CustomColorMapping(tr, i, colorIndex));
			}
		}
	}

	private static bool IsPaintableMaterial(Thing owner, Material mat) =>
		mat != null
		&& (mat == owner.PaintableMaterial || (mat.HasProperty("_MainTex") && mat.mainTexture is Texture2DArray));

	private static bool HasCustomColorMapping(List<CustomColorMapping> mappings, ThingRenderer tr, int submeshIndex) {
		for (int i = 0; i < mappings.Count; i++) {
			CustomColorMapping entry = mappings[i];
			if (entry != null && ReferenceEquals(entry.ThingRenderer, tr) && entry.MaterialIndex == submeshIndex) {
				return true;
			}
		}
		return false;
	}
}

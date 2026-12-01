// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using Assets.Scripts;
using Assets.Scripts.Objects;
using Assets.Scripts.Objects.Structures;
using Assets.Scripts.UI;
using Reagents;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Stationeers.PrefabKit;

/// <summary>
/// Shared helpers for cloning Stationeers prefabs, registering craftable <see cref="DynamicThing"/>
/// entries across <see cref="Prefab"/>, <see cref="WorldManager"/>, and <see cref="InputPrefabs"/>,
/// stripping vanilla meshes, rebuilding <see cref="ThingRenderer"/> lists, and fitting collider bounds.
/// </summary>
public static class PrefabRegistryHelper {
	/// <summary>
	/// <c>true</c> when running on a headless/dedicated server where visuals and thumbnail cameras must not run.
	/// </summary>
	public static bool IsHeadless => GameManager.IsBatchMode || Application.isBatchMode;

	/// <summary>
	/// Clones a vanilla <see cref="MultiConstructor"/> kit prefab with a new name, hash, and empty constructable list.
	/// </summary>
	public static MultiConstructor CloneKit(MultiConstructor source, string prefabName, string displayName) {
		GameObject go = Object.Instantiate(source.gameObject, Prefab.PrefabsGameObject.transform);
		go.name = prefabName;

		MultiConstructor kit = go.GetComponent<MultiConstructor>();
		kit.PrefabName = prefabName;
		kit.PrefabHash = Animator.StringToHash(prefabName);
		kit.CustomName = displayName;
		kit.Constructables = new List<Structure>();
		return kit;
	}

	/// <summary>
	/// Registers a cloned <see cref="DynamicThing"/> with <see cref="Prefab"/>, <see cref="WorldManager.SourcePrefabs"/>,
	/// <see cref="DynamicThing.DynamicThingPrefabs"/> (sorted), and <see cref="InputPrefabs"/>.
	/// </summary>
	public static void RegisterCraftableDynamicThing(DynamicThing prefab, MachineTier tier, Sprite thumbnail = null) {
		if (prefab == null) return;
		prefab._originalPrefab = prefab;
		prefab.RecipeTier = tier;
		Prefab.RegisterExisting(prefab);
		RegisterSourcePrefab(prefab);

		if (DynamicThing.DynamicThingPrefabs is { } dynamicPrefabs) {
			if (!dynamicPrefabs.Contains(prefab)) {
				dynamicPrefabs.Add(prefab);
			}
			dynamicPrefabs.Sort((x, y) => x.CompareTo(y));
		}

		EnsureInputPrefabsEntry(prefab, thumbnail ?? prefab.Thumbnail);
	}

	/// <summary>
	/// Adds <paramref name="prefab"/> to <see cref="WorldManager.SourcePrefabs"/> if not already present.
	/// </summary>
	public static void RegisterSourcePrefab(Thing prefab) {
		if (prefab == null || WorldManager.Instance?.SourcePrefabs == null) return;
		if (!WorldManager.Instance.SourcePrefabs.Contains(prefab)) {
			WorldManager.Instance.SourcePrefabs.Add(prefab);
		}
	}

	/// <summary>
	/// Inserts a <see cref="PrefabReference"/> entry into <see cref="InputPrefabs"/> if the fabricator UI list
	/// has already been built, and syncs its thumbnail sprite.
	/// </summary>
	public static void EnsureInputPrefabsEntry(DynamicThing prefab, Sprite thumbnail = null) {
		if (prefab == null
			|| InputPrefabs.Instance == null
			|| InputPrefabs.PrefabReferences == null
			|| InputPrefabs.PrefabReferences.Count == 0) {
			return;
		}

		Sprite effectiveThumb = thumbnail ?? prefab.Thumbnail;
		if (InputPrefabs.PrefabReferences.ContainsKey(prefab.PrefabHash)) {
			SyncInputPrefabsThumbnail(prefab.PrefabHash, effectiveThumb);
			return;
		}
		if (!InputPrefabs.Instance._transformLookup.TryGetValue(prefab.SortingClass, out RectTransform parent) || parent == null) {
			return;
		}

		PrefabReference prefabRef = Object.Instantiate(InputPrefabs.Instance.PrefabReference, parent);
		prefabRef.SetPrefab(prefab, InputPrefabs.Fabricator?.GetRecipeSafe(prefab) ?? Recipe.INVALID);
		prefabRef.SetVisible(false);
		InputPrefabs.PrefabReferences.Add(prefabRef.PrefabHash, prefabRef);
		SyncInputPrefabsThumbnail(prefab.PrefabHash, effectiveThumb);
	}

	/// <summary>
	/// Updates the matching <see cref="InputPrefabs"/> UI entry sprite for <paramref name="prefabHash"/> if present.
	/// </summary>
	public static void SyncInputPrefabsThumbnail(int prefabHash, Sprite thumbnail) {
		if (IsHeadless || thumbnail == null || InputPrefabs.PrefabReferences == null) {
			return;
		}
		if (InputPrefabs.PrefabReferences.TryGetValue(prefabHash, out PrefabReference prefabRef)
			&& prefabRef != null
			&& prefabRef.Thumbnail != null) {
			prefabRef.Thumbnail.sprite = thumbnail;
		}
	}

	/// <summary>
	/// Updates the matching <see cref="InputPrefabs"/> UI entry sprite for <paramref name="prefab"/> if present.
	/// </summary>
	public static void SyncInputPrefabsThumbnail(Thing prefab) {
		if (prefab == null) return;
		SyncInputPrefabsThumbnail(prefab.PrefabHash, prefab.Thumbnail);
	}

	/// <summary>
	/// Removes all <see cref="MeshRenderer"/> and <see cref="MeshFilter"/> components beneath <paramref name="root"/>.
	/// </summary>
	public static void StripMeshComponents(GameObject root) {
		if (root == null) return;
		foreach (MeshRenderer mr in root.GetComponentsInChildren<MeshRenderer>(true)) {
			MeshFilter mf = mr.GetComponent<MeshFilter>();
			Object.DestroyImmediate(mr);
			if (mf != null) {
				Object.DestroyImmediate(mf);
			}
		}
	}

	/// <summary>
	/// Clears vanilla <see cref="Structure"/> build-state meshes and links so custom renderers are never overwritten.
	/// </summary>
	public static void ClearVanillaBuildStateVisuals(Structure structure, MeshRenderer primaryVisualizer) {
		if (structure == null) return;
		structure.structureRenderMode = StructureRenderMode.Standard;

		if (structure.BuildStates == null) return;
		for (int i = 0; i < structure.BuildStates.Count; i++) {
			BuildState bs = structure.BuildStates[i];
			if (bs == null) continue;
			bs.initialDrawData = new Rendering.DrawData {
				mesh = null,
				materials = Array.Empty<Material>()
			};
			bs.RendererInstance = null;
			bs.Visualizer = i == 0 ? primaryVisualizer : null;
			bs.StateMeshes?.Clear();
			bs.LinkedGameObjects?.Clear();
		}
	}

	/// <summary>
	/// Rebuilds <see cref="Thing.Renderers"/> from the given <paramref name="renderers"/>.
	/// </summary>
	public static void RebuildThingRenderers(Thing thing, params MeshRenderer[] renderers) {
		thing.Renderers = new List<ThingRenderer>(renderers.Length);
		foreach (MeshRenderer mr in renderers) {
			if (mr == null) continue;
			thing.Renderers.Add(new ThingRenderer(thing, mr));
		}
	}

	/// <summary>
	/// Ensures <see cref="ThingRenderer"/> shader property dictionaries exist on cloned prefabs
	/// so vanilla shader property updates never throw <see cref="NullReferenceException"/>.
	/// </summary>
	public static void EnsureRendererPropertyDictionaries(Thing thing) {
		if (thing?.Renderers == null) return;
		foreach (ThingRenderer tr in thing.Renderers) {
			if (tr == null) continue;
			tr._vectorProperties ??= new Dictionary<int, Vector4>();
			tr._floatProperties ??= new Dictionary<int, float>();
		}
	}

	/// <summary>
	/// Sets the Unity layer recursively on <paramref name="root"/> and all descendants.
	/// </summary>
	public static void SetLayerRecursively(GameObject root, int layer) {
		root.layer = layer;
		foreach (Transform child in root.transform) {
			SetLayerRecursively(child.gameObject, layer);
		}
	}

	/// <summary>
	/// Transforms <paramref name="localBounds"/> from <paramref name="source"/>'s local space into <paramref name="targetSpace"/>'s local space.
	/// </summary>
	public static Bounds TransformBounds(Transform source, Transform targetSpace, Bounds localBounds) {
		Vector3 min = new(float.MaxValue, float.MaxValue, float.MaxValue);
		Vector3 max = new(float.MinValue, float.MinValue, float.MinValue);
		for (int ix = 0; ix < 2; ix++) {
			for (int iy = 0; iy < 2; iy++) {
				for (int iz = 0; iz < 2; iz++) {
					Vector3 corner = new(
						ix == 0 ? localBounds.min.x : localBounds.max.x,
						iy == 0 ? localBounds.min.y : localBounds.max.y,
						iz == 0 ? localBounds.min.z : localBounds.max.z
					);
					Vector3 pt = targetSpace.InverseTransformPoint(source.TransformPoint(corner));
					min = Vector3.Min(min, pt);
					max = Vector3.Max(max, pt);
				}
			}
		}
		Bounds result = new();
		result.SetMinMax(min, max);
		return result;
	}

	/// <summary>
	/// Computes combined local bounds for all <see cref="MeshFilter"/>s under <paramref name="modelRoot"/>
	/// and fits <paramref name="target"/>'s <see cref="BoxCollider"/> and <see cref="Thing.Bounds"/>.
	/// </summary>
	public static void FitBoundsToModel(Thing target, GameObject modelRoot) {
		Bounds combined = default;
		bool hasBounds = false;
		foreach (MeshFilter mf in modelRoot.GetComponentsInChildren<MeshFilter>(true)) {
			if (mf == null || mf.sharedMesh == null) continue;
			Bounds b = TransformBounds(mf.transform, target.transform, mf.sharedMesh.bounds);
			if (!hasBounds) {
				combined = b;
				hasBounds = true;
			} else {
				combined.Encapsulate(b);
			}
		}

		if (!hasBounds) return;

		BoxCollider col = target.GetComponent<BoxCollider>() ?? target.GetComponentInChildren<BoxCollider>(true);
		if (col != null) {
			col.center = col.transform == target.transform
				? combined.center
				: col.transform.InverseTransformPoint(target.transform.TransformPoint(combined.center));
			col.size = combined.size;
		}
		target.Bounds = combined;
	}
}

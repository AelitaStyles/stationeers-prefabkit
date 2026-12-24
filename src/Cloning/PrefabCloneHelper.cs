// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.Reflection;
using Assets.Scripts;
using Assets.Scripts.Objects;
using HarmonyLib;
using Reagents;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Stationeers.PrefabKit;

/// <summary>
/// High-level helper for cloning vanilla <see cref="DynamicThing"/> prefabs with optional
/// PCB HSV accent recolours, off-screen rendered thumbnails, and craftable prefab registration.
/// </summary>
public static class PrefabCloneHelper {
	/// <summary>
	/// Clones <paramref name="source"/> under an inactive temporary root so <c>Awake()</c> stays dormant
	/// while <paramref name="configure"/> mutates the clone, preserving <c>activeSelf</c> so spawned
	/// instances run <c>Awake()</c> normally before reparenting under <see cref="Prefab.PrefabsGameObject"/>.
	/// </summary>
	public static T CloneDormant<T>(T source, string prefabName, Action<T> configure = null) where T : Thing {
		if (source == null || string.IsNullOrEmpty(prefabName)) {
			return null;
		}

		GameObject tempRoot = new($"{prefabName}_TempCloneRoot");
		tempRoot.SetActive(false);

		try {
			GameObject cloneGo = Object.Instantiate(source.gameObject, tempRoot.transform);
			cloneGo.name = prefabName;
			cloneGo.SetActive(source.gameObject.activeSelf);

			T clone = cloneGo.GetComponent<T>();
			if (clone == null) {
				Object.DestroyImmediate(cloneGo);
				return null;
			}

			clone.PrefabName = prefabName;
			clone.PrefabHash = Animator.StringToHash(prefabName);
			clone._originalPrefab = clone;

			configure?.Invoke(clone);

			ReparentPrefab(cloneGo);
			return clone;
		} finally {
			Object.DestroyImmediate(tempRoot);
		}
	}

	/// <summary>
	/// Clones <paramref name="source"/> under an inactive temporary root, replaces its
	/// <typeparamref name="TSource"/> component with <typeparamref name="TTarget"/>, copies all
	/// shared instance fields up the common base hierarchy, rebinds <c>Interactables</c> and
	/// <c>Slots</c> parent references, and reparents under <see cref="Prefab.PrefabsGameObject"/>.
	/// </summary>
	public static TTarget CloneDormantWithSwap<TSource, TTarget>(
		TSource source,
		string prefabName,
		Action<TTarget> configure = null
	)
		where TSource : Thing
		where TTarget : Thing {
		if (source == null || string.IsNullOrEmpty(prefabName)) {
			return null;
		}

		GameObject tempRoot = new($"{prefabName}_TempCloneRoot");
		tempRoot.SetActive(false);

		try {
			GameObject cloneGo = Object.Instantiate(source.gameObject, tempRoot.transform);
			cloneGo.name = prefabName;
			cloneGo.SetActive(source.gameObject.activeSelf);

			TSource oldComp = cloneGo.GetComponent<TSource>();
			if (oldComp == null) {
				Object.DestroyImmediate(cloneGo);
				return null;
			}

			TTarget newComp = cloneGo.AddComponent<TTarget>();
			PrefabSwapHelper.CopySharedFields(oldComp, newComp);

			newComp.PrefabName = prefabName;
			newComp.PrefabHash = Animator.StringToHash(prefabName);
			newComp._originalPrefab = newComp;

			PrefabSwapHelper.RebindParentReferences(newComp);
			Object.DestroyImmediate(oldComp);

			configure?.Invoke(newComp);

			ReparentPrefab(cloneGo);
			return newComp;
		} finally {
			Object.DestroyImmediate(tempRoot);
		}
	}

	/// <summary>Moves a freshly cloned prefab under <see cref="Prefab.PrefabsGameObject"/>, or marks it persistent if unavailable.</summary>
	private static void ReparentPrefab(GameObject cloneGo) {
		if (Prefab.PrefabsGameObject != null) {
			cloneGo.transform.SetParent(Prefab.PrefabsGameObject.transform, false);
		} else {
			cloneGo.transform.SetParent(null, false);
			Object.DontDestroyOnLoad(cloneGo);
		}
	}

	/// <summary>
	/// Clones <paramref name="sourceName"/> into a new <typeparamref name="T"/> prefab under
	/// <see cref="Prefab.PrefabsGameObject"/>, optionally recolours its PCB accent hue and renders a
	/// thumbnail on clients, and registers it as a craftable <see cref="DynamicThing"/>.
	/// Pass <paramref name="targetAccentHue"/> = <c>null</c> to preserve the source prefab's default PCB texture.
	/// </summary>
	public static T CloneAndRegister<T>(
		string sourceName,
		string prefabName,
		int prefabHash,
		string displayName,
		float? targetAccentHue,
		string thumbnailName,
		out Sprite generatedThumbnail,
		Action<T> configure = null,
		MachineTier tier = MachineTier.TierOne,
		Vector3? thumbnailViewDir = null,
		float thumbnailRollDeg = 0f,
		int thumbnailSize = 256
	) where T : DynamicThing {
		generatedThumbnail = null;

		T source = Prefab.Find<T>(sourceName);
		if (source == null || Prefab.PrefabsGameObject == null) {
			return null;
		}

		T cloned = CloneDormant(source, prefabName, clone => {
			clone.PrefabHash = prefabHash;
			clone.CustomName = displayName;
			configure?.Invoke(clone);
		});
		return FinaliseCraftableClone(
			cloned,
			source,
			targetAccentHue,
			thumbnailName,
			out generatedThumbnail,
			tier,
			thumbnailViewDir,
			thumbnailRollDeg,
			thumbnailSize
		);
	}

	/// <summary>
	/// Clones <paramref name="sourceName"/> (<typeparamref name="TSource"/>) while swapping its
	/// component to <typeparamref name="TTarget"/>, optionally recolours its PCB accent hue and
	/// renders a thumbnail on clients, and registers it as a craftable <see cref="DynamicThing"/>.
	/// </summary>
	public static TTarget CloneAndRegisterWithSwap<TSource, TTarget>(
		string sourceName,
		string prefabName,
		int prefabHash,
		string displayName,
		float? targetAccentHue,
		string thumbnailName,
		out Sprite generatedThumbnail,
		Action<TTarget> configure = null,
		MachineTier tier = MachineTier.TierOne,
		Vector3? thumbnailViewDir = null,
		float thumbnailRollDeg = 0f,
		int thumbnailSize = 256
	)
		where TSource : DynamicThing
		where TTarget : DynamicThing {
		generatedThumbnail = null;

		TSource source = Prefab.Find<TSource>(sourceName);
		if (source == null || Prefab.PrefabsGameObject == null) {
			return null;
		}

		TTarget cloned = CloneDormantWithSwap<TSource, TTarget>(source, prefabName, clone => {
			clone.PrefabHash = prefabHash;
			clone.CustomName = displayName;
			configure?.Invoke(clone);
		});
		return FinaliseCraftableClone(
			cloned,
			source,
			targetAccentHue,
			thumbnailName,
			out generatedThumbnail,
			tier,
			thumbnailViewDir,
			thumbnailRollDeg,
			thumbnailSize
		);
	}

	private static T FinaliseCraftableClone<T>(
		T cloned,
		DynamicThing source,
		float? targetAccentHue,
		string thumbnailName,
		out Sprite generatedThumbnail,
		MachineTier tier,
		Vector3? thumbnailViewDir,
		float thumbnailRollDeg,
		int thumbnailSize
	) where T : DynamicThing {
		generatedThumbnail = null;
		if (cloned == null) {
			return null;
		}

		if (!PrefabRegistryHelper.IsHeadless) {
			if (targetAccentHue.HasValue) {
				PrefabTextureHelper.ApplyPcbAccentRecolour(cloned.gameObject, targetAccentHue.Value);
			}
			Sprite rendered = PrefabThumbnailRenderer.RenderSprite(
				cloned,
				viewDir: thumbnailViewDir,
				cameraRollDeg: thumbnailRollDeg,
				padRatio: 0.06f,
				renderSize: thumbnailSize,
				spriteName: thumbnailName,
				trackForReset: true,
				softShadows: false,
				ambientLight: new Color(0.24f, 0.25f, 0.28f)
			);
			Sprite thumb = rendered != null ? rendered : source.Thumbnail;
			if (thumb != null) {
				generatedThumbnail = thumb;
				cloned.Thumbnail = thumb;
				cloned.Thumbnails = new[] { thumb };
			}
		}

		PrefabRegistryHelper.RegisterCraftableDynamicThing(cloned, tier, generatedThumbnail);
		return cloned;
	}

	/// <summary>
	/// Inserts a <see cref="Assets.Scripts.UI.PrefabReference"/> entry into the fabricator UI list if already built.
	/// </summary>
	public static void EnsureInputPrefabsEntry(DynamicThing prefab, Sprite thumbnail) =>
		PrefabRegistryHelper.EnsureInputPrefabsEntry(prefab, thumbnail);

	/// <summary>
	/// Copies <paramref name="thumbnail"/> onto an existing <see cref="Assets.Scripts.UI.InputPrefabs"/> entry.
	/// </summary>
	public static void SyncThumbnail(int prefabHash, Sprite thumbnail) =>
		PrefabRegistryHelper.SyncInputPrefabsThumbnail(prefabHash, thumbnail);

	/// <summary>
	/// Disposes tracked PrefabKit materials, textures, thumbnail sprites, and mesh caches on <see cref="Prefab.Clear"/>.
	/// </summary>
	public static void Reset() {
		PrefabThumbnailRenderer.Reset();
		PrefabTextureHelper.Reset();
		SwatchPaletteSampler.Reset();
		PrefabMaterialHelper.Reset();
		PrefabClothingHelper.Reset();
		PrefabMeshNormalRepair.Reset();
		MeshPlaneSplitter.Reset();
		LogicUnitPrefabBuilder.Reset();
		PrefabStructureHelper.Reset();
		PrefabRegistryHelper.Reset();
	}
}

/// <summary>Field-copy and parent-reference rebinding helpers for <see cref="PrefabCloneHelper.CloneDormantWithSwap{TSource, TTarget}"/>.</summary>
internal static class PrefabSwapHelper {
	/// <summary>Rebinds parent references on cloned interactables, slots, and small-grid connections.</summary>
	internal static void RebindParentReferences(Thing target) {
		RebindInteractables(target);
		RebindSlots(target);
		RebindAudioEvents(target);
		if (target is SmallGrid grid) {
			RebindConnections(grid);
		}
	}

	/// <summary>Copies shared instance fields along the common base hierarchy between <paramref name="source"/> and <paramref name="target"/>.</summary>
	internal static void CopySharedFields(Component source, Component target) {
		Type commonBase = FindCommonBaseType(source.GetType(), target.GetType());
		if (commonBase == null) {
			return;
		}

		for (Type t = commonBase; t != null && t != typeof(MonoBehaviour) && t != typeof(Behaviour) && t != typeof(Component); t = t.BaseType) {
			CopyDeclaredFields(t, source, target);
		}
	}

	private static void RebindInteractables(Thing target) {
		if (target.Interactables == null) {
			return;
		}
		for (int i = 0; i < target.Interactables.Count; i++) {
			Interactable interactable = target.Interactables[i];
			if (interactable != null) {
				interactable.Parent = target;
				RebindAudioEventList(interactable.AssociatedAudioEvents, target);
			}
		}
	}

	private static void RebindAudioEvents(Thing target) =>
		RebindAudioEventList(target.AudioEvents, target);

	private static void RebindAudioEventList(List<Assets.Scripts.Sound.GameAudioEvent> events, Thing target) {
		if (events == null) {
			return;
		}
		for (int i = 0; i < events.Count; i++) {
			if (events[i] != null) {
				events[i].Parent = target;
			}
		}
	}

	private static void RebindSlots(Thing target) {
		if (target.Slots == null) {
			return;
		}
		for (int i = 0; i < target.Slots.Count; i++) {
			if (target.Slots[i] != null) {
				target.Slots[i].Parent = target;
			}
		}
	}

	private static void RebindConnections(SmallGrid grid) {
		if (grid.OpenEnds == null) {
			return;
		}
		for (int i = 0; i < grid.OpenEnds.Count; i++) {
			if (grid.OpenEnds[i] != null) {
				grid.OpenEnds[i].Parent = grid;
			}
		}
	}

	private static void CopyDeclaredFields(Type type, Component source, Component target) {
		List<FieldInfo> fields = AccessTools.GetDeclaredFields(type);
		for (int i = 0; i < fields.Count; i++) {
			FieldInfo field = fields[i];
			if (field.IsStatic || field.IsInitOnly || field.IsLiteral) {
				continue;
			}
			try {
				field.SetValue(target, field.GetValue(source));
			} catch {
				// Ignore non-copyable Unity internal backing fields.
			}
		}
	}

	private static Type FindCommonBaseType(Type a, Type b) {
		HashSet<Type> ancestors = new();
		for (Type t = a; t != null; t = t.BaseType) {
			ancestors.Add(t);
		}
		for (Type t = b; t != null; t = t.BaseType) {
			if (ancestors.Contains(t)) {
				return t;
			}
		}
		return null;
	}
}

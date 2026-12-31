// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using Assets.Scripts.Objects;
using UnityEngine;

namespace Stationeers.PrefabKit;

/// <summary>
/// Helpers for configuring item/weapon <see cref="Slot"/>s, adding trigger-backed storage
/// <see cref="Slot"/>s, and wrapping outer-edge hinged door pivots on custom <see cref="Thing"/> prefabs.
/// </summary>
public static class PrefabSlotHelper {
	/// <summary>
	/// Resolves an existing direct child transform named <paramref name="name"/> under <paramref name="parent"/>,
	/// or creates a new one at local origin with identity rotation and unit scale.
	/// </summary>
	public static bool TryGetOrCreateChild(Transform parent, string name, out Transform child) {
		if (parent == null || string.IsNullOrEmpty(name)) {
			child = null;
			return false;
		}
		Transform existing = parent.Find(name);
		if (existing != null) {
			child = existing;
			return true;
		}
		GameObject go = new(name);
		go.transform.SetParent(parent, worldPositionStays: false);
		go.transform.localPosition = Vector3.zero;
		go.transform.localRotation = Quaternion.identity;
		go.transform.localScale = Vector3.one;
		child = go.transform;
		return true;
	}

	/// <summary>
	/// Resizes <paramref name="target"/>'s <see cref="Thing.Slots"/> list to <paramref name="count"/> entries.
	/// </summary>
	public static void ResizeSlots(Thing target, int count) {
		if (target == null || count < 0) {
			return;
		}
		target.Slots ??= new List<Slot>();
		while (target.Slots.Count > count) {
			target.Slots.RemoveAt(target.Slots.Count - 1);
		}
		while (target.Slots.Count < count) {
			target.Slots.Add(new Slot());
		}
	}

	/// <summary>
	/// Configures <paramref name="slot"/> as an item/tool attachment slot mounted on a child transform
	/// under <paramref name="target"/> with optional prefab-hash filtering and occupant visibility.
	/// </summary>
	public static Slot ConfigureItemSlot(
		Thing target,
		Slot slot,
		string slotName,
		string mountObjectName,
		Slot.Class slotClass = Slot.Class.None,
		int[] allowedPrefabHashes = null,
		bool hidesOccupant = false,
		Vector3 localPosition = default,
		Quaternion? localRotation = null
	) {
		if (target == null || slot == null || string.IsNullOrEmpty(slotName)) {
			return slot;
		}

		string mountName = string.IsNullOrEmpty(mountObjectName) ? $"{slotName}SlotMount" : mountObjectName;
		if (!TryGetOrCreateChild(target.transform, mountName, out Transform mount)) {
			return slot;
		}
		mount.localPosition = localPosition;
		mount.localRotation = localRotation ?? Quaternion.identity;
		mount.localScale = Vector3.one;

		slot.Parent = target;
		slot.Type = slotClass;
		slot.StringKey = slotName;
		slot.StringHash = Animator.StringToHash(slotName);
		slot.SpecificTypePrefabHashes = allowedPrefabHashes ?? Array.Empty<int>();
		slot.HidesOccupant = hidesOccupant;
		slot.RealWorldScale = !hidesOccupant;
		slot.OccupantAlwaysVisible = !hidesOccupant;
		slot.IsInteractable = true;
		slot.IsSwappable = true;
		slot.Location = mount;
		return slot;
	}

	/// <summary>
	/// Creates a trigger-backed storage <see cref="Slot"/> and matching <see cref="Interactable"/>
	/// parented under <paramref name="target"/>.
	/// </summary>
	public static Slot AddStorageSlot(
		Thing target,
		string slotName,
		InteractableType action,
		Vector3 localPosition,
		Vector3 colliderSize,
		Slot.Class slotClass = Slot.Class.None,
		bool startInteractable = true
	) {
		if (target == null || string.IsNullOrEmpty(slotName)) {
			return null;
		}

		target.Slots ??= new List<Slot>();
		target.Interactables ??= new List<Interactable>();

		GameObject slotGo = new(slotName) { layer = target.gameObject.layer };
		slotGo.transform.SetParent(target.transform, worldPositionStays: false);
		slotGo.transform.localPosition = localPosition;

		BoxCollider col = slotGo.AddComponent<BoxCollider>();
		col.isTrigger = true;
		col.center = Vector3.zero;
		col.size = colliderSize;

		int hash = Animator.StringToHash(slotName);
		Slot slot = new() {
			StringKey = slotName,
			StringHash = hash,
			Type = slotClass,
			Location = slotGo.transform,
			Parent = target,
			Collider = col,
			ScaleMultiplier = 1f,
			OccupantCastsShadows = true,
			IsInteractable = startInteractable,
			IsSwappable = true
		};

		Interactable interactable = new() {
			Action = action,
			Parent = target,
			Collider = col,
			Slot = slot,
			StringKey = slotName,
			StringHash = hash,
			JoinInProgressSync = false
		};

		target.Slots.Add(slot);
		target.Interactables.Add(interactable);
		interactable.CacheBounds();
		return slot;
	}

	/// <summary>
	/// Wraps a named door child mesh under <paramref name="modelRoot"/> in an outer-edge hinge pivot
	/// parented to <paramref name="target"/>, attaches a trigger <see cref="BoxCollider"/>, and registers
	/// an <see cref="InteractableType.Open"/> interactable. Returns <c>true</c> if the door mesh was found
	/// and wrapped.
	/// </summary>
	public static bool WrapHingedDoor(
		Thing target,
		Transform modelRoot,
		string doorName,
		string pivotName
	) {
		if (target == null || modelRoot == null || string.IsNullOrEmpty(doorName) || string.IsNullOrEmpty(pivotName)) {
			return false;
		}

		Transform doorTf = PrefabRegistryHelper.FindChildByNames(modelRoot, doorName);
		MeshFilter mf = doorTf != null ? doorTf.GetComponent<MeshFilter>() : null;
		if (doorTf == null || mf == null || mf.sharedMesh == null) {
			return false;
		}

		Bounds localBounds = PrefabRegistryHelper.TransformBounds(doorTf, target.transform, mf.sharedMesh.bounds);
		float hingeX = localBounds.center.x >= 0f ? localBounds.max.x : localBounds.min.x;
		Vector3 hingeLocal = new(hingeX, localBounds.center.y, localBounds.max.z);

		GameObject pivotGo = new(pivotName) { layer = target.gameObject.layer };
		pivotGo.transform.SetParent(target.transform, worldPositionStays: false);
		pivotGo.transform.localPosition = hingeLocal;
		pivotGo.transform.localRotation = Quaternion.identity;
		pivotGo.transform.localScale = Vector3.one;

		doorTf.SetParent(pivotGo.transform, worldPositionStays: true);

		Bounds pivotBounds = PrefabRegistryHelper.TransformBounds(doorTf, pivotGo.transform, mf.sharedMesh.bounds);
		GameObject colGo = new($"{doorName}_Collider") { layer = target.gameObject.layer };
		colGo.transform.SetParent(pivotGo.transform, worldPositionStays: false);
		BoxCollider doorCol = colGo.AddComponent<BoxCollider>();
		doorCol.isTrigger = true;
		doorCol.center = pivotBounds.center;
		doorCol.size = new Vector3(
			Mathf.Max(pivotBounds.size.x, 0.05f),
			Mathf.Max(pivotBounds.size.y, 0.05f),
			Mathf.Max(pivotBounds.size.z, 0.05f)
		);
		AddDoorOpenInteractable(target, doorCol);
		return true;
	}

	/// <summary>
	/// Registers a colliderless <see cref="InteractableType.Open"/> door interactable on headless
	/// servers so the prefab's <see cref="Thing.Interactables"/> list matches clients in multiplayer.
	/// </summary>
	public static Interactable AddHeadlessDoorOpenInteractable(Thing target) =>
		AddDoorOpenInteractable(target, null);

	/// <summary>
	/// Registers an <see cref="InteractableType.Open"/> door interactable on <paramref name="target"/>
	/// backed by <paramref name="doorCollider"/> (which may be <c>null</c> on headless servers).
	/// </summary>
	public static Interactable AddDoorOpenInteractable(Thing target, BoxCollider doorCollider) {
		if (target == null) {
			return null;
		}

		target.Interactables ??= new List<Interactable>();
		Interactable interactable = new() {
			Action = InteractableType.Open,
			Parent = target,
			Collider = doorCollider,
			StringKey = "Open",
			StringHash = Animator.StringToHash("Open"),
			JoinInProgressSync = true,
			CanKeyInteract = false
		};
		target.Interactables.Add(interactable);
		interactable.CacheBounds();
		return interactable;
	}
}

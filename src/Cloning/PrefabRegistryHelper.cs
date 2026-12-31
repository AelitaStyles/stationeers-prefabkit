// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using Assets.Scripts;
using Assets.Scripts.Objects;
using Assets.Scripts.Objects.Structures;
using Assets.Scripts.UI;
using Reagents;
using UnityEngine;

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
	public static MultiConstructor CloneKit(MultiConstructor source, string prefabName, string displayName) =>
		PrefabRegistrationCore.CloneKit(source, prefabName, displayName);

	/// <summary>
	/// Registers a cloned non-craftable <see cref="DynamicThing"/> with <see cref="Prefab"/>,
	/// <see cref="WorldManager.SourcePrefabs"/>, <see cref="DynamicThing.DynamicThingPrefabs"/> (sorted),
	/// and <see cref="Assets.Scripts.Objects.Items.Cartridge.AllCartridgePrefabs"/> when applicable.
	/// </summary>
	public static void RegisterDynamicThing(DynamicThing prefab) =>
		PrefabRegistrationCore.RegisterDynamicThing(prefab);

	/// <summary>
	/// Registers a cloned <see cref="DynamicThing"/> with <see cref="Prefab"/>, <see cref="WorldManager.SourcePrefabs"/>,
	/// <see cref="DynamicThing.DynamicThingPrefabs"/> (sorted), and <see cref="InputPrefabs"/>.
	/// </summary>
	public static void RegisterCraftableDynamicThing(DynamicThing prefab, MachineTier tier, Sprite thumbnail = null) =>
		PrefabRegistrationCore.RegisterCraftableDynamicThing(prefab, tier, thumbnail);

	/// <summary>
	/// Adds <paramref name="prefab"/> to <see cref="WorldManager.SourcePrefabs"/> if not already present.
	/// </summary>
	public static void RegisterSourcePrefab(Thing prefab) =>
		PrefabRegistrationCore.RegisterSourcePrefab(prefab);

	/// <summary>
	/// Registers a custom <see cref="Structure"/> prefab with both <see cref="Prefab.RegisterExisting"/>
	/// and <see cref="WorldManager.SourcePrefabs"/>.
	/// </summary>
	public static void RegisterStructurePrefab(Structure structure) =>
		PrefabRegistrationCore.RegisterStructurePrefab(structure);

	/// <summary>
	/// Inserts a <see cref="PrefabReference"/> entry into <see cref="InputPrefabs"/> if the fabricator UI list
	/// has already been built, and syncs its thumbnail sprite.
	/// </summary>
	public static void EnsureInputPrefabsEntry(DynamicThing prefab, Sprite thumbnail = null) =>
		PrefabRegistrationCore.EnsureInputPrefabsEntry(prefab, thumbnail);

	/// <summary>
	/// Updates the matching <see cref="InputPrefabs"/> UI entry sprite for <paramref name="prefabHash"/> if present.
	/// </summary>
	public static void SyncInputPrefabsThumbnail(int prefabHash, Sprite thumbnail) =>
		PrefabRegistrationCore.SyncInputPrefabsThumbnail(prefabHash, thumbnail);

	/// <summary>
	/// Updates the matching <see cref="InputPrefabs"/> UI entry sprite for <paramref name="prefab"/> if present.
	/// </summary>
	public static void SyncInputPrefabsThumbnail(Thing prefab) {
		if (prefab == null) return;
		PrefabRegistrationCore.SyncInputPrefabsThumbnail(prefab.PrefabHash, prefab.Thumbnail);
	}

	/// <summary>
	/// Removes <see cref="MeshRenderer"/>, <see cref="MeshFilter"/>, and optionally
	/// <see cref="LODGroup"/> components beneath <paramref name="root"/>, skipping any transform
	/// matched by <paramref name="exclude"/>.
	/// </summary>
	public static void StripMeshComponents(
		GameObject root,
		Func<Transform, bool> exclude = null,
		bool stripLodGroups = false
	) =>
		PrefabStructureHelper.StripMeshComponents(root, exclude, stripLodGroups);

	/// <summary>
	/// Strips all vanilla visual components (<see cref="TMPro.TMP_Text"/>, <see cref="Canvas"/>,
	/// <see cref="SpriteRenderer"/>, meshes, LOD groups), colliders, interactables, and
	/// <c>*ConnectionTrigger*</c> children from a cloned structure before attaching a custom GLB model.
	/// </summary>
	public static void StripVanillaVisualsAndTriggers(Thing prefab) =>
		PrefabStructureHelper.StripVanillaVisualsAndTriggers(prefab);

	/// <summary>
	/// Destroys all inherited <see cref="Animator"/> components on <paramref name="prefab"/> and clears
	/// <see cref="Thing.BaseAnimator"/> so cloned vanilla tools/structures do not fight procedural motion.
	/// </summary>
	public static void StripInheritedAnimators(Thing prefab) =>
		PrefabStructureHelper.StripInheritedAnimators(prefab);

	/// <summary>
	/// Collapses a cloned multi-stage <see cref="Structure"/> down to a single completed build state.
	/// </summary>
	public static void CollapseToSingleBuildState(Structure structure, bool canManufacture = true, bool blockAir = false) =>
		PrefabStructureHelper.CollapseToSingleBuildState(structure, canManufacture, blockAir);

	/// <summary>
	/// Updates an existing <see cref="Interactable"/> matching <paramref name="action"/> or appends a
	/// new join-synced entry on <paramref name="prefab"/>.
	/// </summary>
	public static Interactable EnsureStateInteractable(
		Thing prefab,
		InteractableType action,
		string name,
		int defaultState = 0,
		bool canKeyInteract = false
	) =>
		PrefabStructureHelper.EnsureStateInteractable(prefab, action, name, defaultState, canKeyInteract);

	/// <summary>
	/// Rebinds <see cref="Interactable.Parent"/> on every entry in <paramref name="prefab"/>'s
	/// <see cref="Thing.Interactables"/> list after a component swap.
	/// </summary>
	public static void ReindexInteractables(Thing prefab) =>
		PrefabStructureHelper.ReindexInteractables(prefab);

	/// <summary>
	/// Clears vanilla <see cref="Structure"/> build-state batch draw data and state meshes so custom renderers are
	/// rendered directly. Optionally preserves <see cref="BuildState.LinkedGameObjects"/>, applies
	/// <paramref name="primaryVisualizer"/> across every build state, and clears cached blueprint/wireframe refs.
	/// </summary>
	public static void ClearVanillaBuildStateVisuals(
		Structure structure,
		MeshRenderer primaryVisualizer,
		bool preserveLinkedObjects = false,
		bool visualizerOnAllStates = false,
		bool clearBlueprint = false
	) =>
		PrefabStructureHelper.ClearVanillaBuildStateVisuals(
			structure,
			primaryVisualizer,
			preserveLinkedObjects,
			visualizerOnAllStates,
			clearBlueprint
		);

	/// <summary>
	/// Creates a <see cref="SmallGrid"/> connection transform positioned just outside the cell face along
	/// <paramref name="outwardDirection"/> with <c>+Z</c> pointing back into the device, and appends a fresh
	/// <see cref="Connection"/> to <see cref="SmallGrid.OpenEnds"/>.
	/// </summary>
	public static Connection AddFaceConnection(
		SmallGrid target,
		Vector3 outwardDirection,
		NetworkType connectionType = NetworkType.Power,
		ConnectionRole role = ConnectionRole.None,
		float cellHalfSize = 0.25f,
		float outsideOffset = 0.06f,
		string objectName = "PowerConnection"
	) =>
		PrefabConnectionHelper.AddFaceConnection(
			target,
			outwardDirection,
			connectionType,
			role,
			cellHalfSize,
			outsideOffset,
			objectName
		);

	/// <summary>
	/// Replaces <paramref name="target"/>'s <see cref="SmallGrid.OpenEnds"/> with a fresh <see cref="Connection"/>
	/// bound to the named trigger child under <paramref name="target"/>, preserving <paramref name="source"/>'s
	/// connection type and role when available.
	/// </summary>
	public static bool RebindOpenEnd(
		SmallGrid target,
		SmallGrid source,
		string triggerChildName,
		NetworkType fallbackType = NetworkType.PowerAndData,
		ConnectionRole fallbackRole = ConnectionRole.None
	) =>
		PrefabConnectionHelper.RebindOpenEnd(target, source, triggerChildName, fallbackType, fallbackRole);

	/// <summary>
	/// Appends a <see cref="Connection"/> to <paramref name="target"/>'s <see cref="SmallGrid.OpenEnds"/>
	/// bound to the named trigger child under <paramref name="target"/>, adding a trigger
	/// <see cref="SphereCollider"/> when none is present.
	/// </summary>
	public static bool AddOpenEnd(
		SmallGrid target,
		string triggerChildName,
		NetworkType connectionType,
		ConnectionRole role = ConnectionRole.None,
		float fallbackTriggerRadius = 0.15f
	) =>
		PrefabConnectionHelper.AddOpenEnd(target, triggerChildName, connectionType, role, fallbackTriggerRadius);

	/// <summary>
	/// Rebuilds <see cref="Thing.Renderers"/> from the given <paramref name="renderers"/> and ensures
	/// each entry's shader property dictionaries are initialised.
	/// </summary>
	public static void RebuildThingRenderers(Thing thing, params MeshRenderer[] renderers) =>
		PrefabStructureHelper.RebuildThingRenderers(thing, renderers);

	/// <summary>
	/// Finds the <see cref="ThingRenderer"/> in <paramref name="thing"/>'s renderer list wrapping <paramref name="target"/>.
	/// </summary>
	public static ThingRenderer FindThingRenderer(Thing thing, Renderer target) =>
		PrefabStructureHelper.FindThingRenderer(thing, target);

	/// <summary>
	/// Assigns <paramref name="materials"/> to <paramref name="renderer"/> and synchronises the matching
	/// <see cref="ThingRenderer"/> on <paramref name="thing"/>, optionally signalling <c>RenderStateChanged</c>.
	/// </summary>
	public static void ApplySharedMaterials(Thing thing, Renderer renderer, Material[] materials, bool notifyRenderStateChanged = false) =>
		PrefabStructureHelper.ApplySharedMaterials(thing, renderer, materials, notifyRenderStateChanged);

	/// <summary>
	/// Binds each <see cref="Structure.BuildStates"/> entry's <see cref="BuildState.Visualizer"/> and
	/// <see cref="BuildState.RendererInstance"/> to the corresponding renderer in <paramref name="stateRenderers"/>
	/// (falling back to the last non-null renderer) so <c>Structure.UpdateStateVisualizer</c> runs per-state
	/// visibility, colliders, and interactables cleanly.
	/// </summary>
	public static void BindBuildStateRenderers(Structure structure, params Renderer[] stateRenderers) =>
		PrefabStructureHelper.BindBuildStateRenderers(structure, stateRenderers);

	/// <summary>
	/// Initialises missing <see cref="ThingRenderer"/> shader property dictionaries on cloned prefabs
	/// so vanilla shader property updates never throw <see cref="NullReferenceException"/>.
	/// </summary>
	public static void EnsureRendererPropertyDictionaries(Thing thing) =>
		PrefabStructureHelper.EnsureRendererPropertyDictionaries(thing);

	/// <summary>
	/// Sets the Unity layer recursively on <paramref name="root"/> and all descendants.
	/// </summary>
	public static void SetLayerRecursively(GameObject root, int layer) =>
		PrefabStructureHelper.SetLayerRecursively(root, layer);

	/// <summary>
	/// Transforms <paramref name="localBounds"/> from <paramref name="source"/>'s local space into <paramref name="targetSpace"/>'s local space.
	/// </summary>
	public static Bounds TransformBounds(Transform source, Transform targetSpace, Bounds localBounds) =>
		PrefabGeometryHelper.TransformBounds(source, targetSpace, localBounds);

	/// <summary>
	/// Computes combined local bounds for all <see cref="MeshFilter"/>s under <paramref name="modelRoot"/>
	/// and fits <paramref name="target"/>'s non-trigger <see cref="BoxCollider"/> and <see cref="Thing.Bounds"/>.
	/// Returns <c>true</c> if at least one mesh contributed bounds.
	/// </summary>
	public static bool FitBoundsToModel(
		Thing target,
		GameObject modelRoot,
		bool stripMeshColliders = false,
		bool addBoxColliderIfMissing = false
	) =>
		PrefabGeometryHelper.FitBoundsToModel(target, modelRoot, stripMeshColliders, addBoxColliderIfMissing);

	/// <summary>
	/// Refreshes cached world/local interaction bounds for all <see cref="Thing.Interactables"/>
	/// on <paramref name="target"/> after modifying any interactable collider.
	/// </summary>
	public static void RefreshInteractableBounds(Thing target) =>
		PrefabGeometryHelper.RefreshInteractableBounds(target);

	/// <summary>
	/// Clones <paramref name="source"/>'s <see cref="Thing.Blueprint"/>, keeps it inactive under
	/// <see cref="Prefab.PrefabsGameObject"/>, and swaps its mesh to the first <see cref="MeshFilter"/>
	/// found under <paramref name="modelRoot"/> (or <paramref name="target"/>).
	/// </summary>
	public static void ReplaceBlueprintMesh(Thing target, Thing source, GameObject modelRoot = null) =>
		PrefabStructureHelper.ReplaceBlueprintMesh(target, source, modelRoot);

	/// <summary>
	/// Attaches <paramref name="variant"/> to <paramref name="targetKit"/>, updating its BuildState 0
	/// <c>ToolEntry</c> and adding it to <c>Constructables</c> if not already present.
	/// Returns <c>true</c> if added.
	/// </summary>
	public static bool AttachConstructable(MultiConstructor targetKit, Structure variant) =>
		PrefabRegistrationCore.AttachConstructable(targetKit, variant);

	/// <summary>
	/// Removes <paramref name="variant"/> from <paramref name="sourceKit"/>'s <c>Constructables</c> list.
	/// </summary>
	public static bool DetachConstructable(MultiConstructor sourceKit, Structure variant) =>
		PrefabRegistrationCore.DetachConstructable(sourceKit, variant);

	/// <summary>
	/// Attaches all constructable variants from <paramref name="sourceKit"/> onto <paramref name="targetKit"/>
	/// without removing them from <paramref name="sourceKit"/>. Returns the number of newly added variants.
	/// </summary>
	public static int MergeConstructables(MultiConstructor sourceKit, MultiConstructor targetKit) =>
		PrefabRegistrationCore.MergeConstructables(sourceKit, targetKit);

	/// <summary>
	/// Clears static mesh inspection caches on <see cref="Prefab.Clear"/>.
	/// </summary>
	public static void Reset() =>
		PrefabGeometryHelper.Reset();

	/// <summary>
	/// Finds the first descendant transform under <paramref name="root"/> (excluding <paramref name="root"/>
	/// itself) whose name matches any entry in <paramref name="names"/> case-insensitively.
	/// </summary>
	public static Transform FindChildByNames(Transform root, params string[] names) {
		PrefabGeometryHelper.TryFindChildByNames(root, names, out Transform matched);
		return matched;
	}

	/// <summary>
	/// Finds the first <see cref="MeshRenderer"/> on or under a descendant transform matching
	/// <paramref name="names"/> case-insensitively.
	/// </summary>
	public static MeshRenderer FindRendererByChildNames(Transform root, params string[] names) =>
		PrefabGeometryHelper.FindRendererByChildNames(root, names);

	/// <summary>
	/// Measures the physical UV aspect ratio (|dP/du| / |dP/dv|) of a readable submesh,
	/// returning <paramref name="defaultAspect"/> if the mesh is unreadable or degenerate.
	/// </summary>
	public static float MeasureSubmeshUvAspect(
		MeshRenderer renderer,
		int submeshIndex,
		float minAspect,
		float maxAspect,
		float defaultAspect
	) =>
		PrefabGeometryHelper.MeasureSubmeshUvAspect(renderer, submeshIndex, minAspect, maxAspect, defaultAspect);
}

// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using Assets.Scripts.Objects;
using Assets.Scripts.Objects.Structures;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Stationeers.PrefabKit;

/// <summary>
/// Internal helpers for stripping meshes, configuring build states, rebuilding <see cref="ThingRenderer"/>
/// lists, wiring <see cref="SmallGrid"/> connections, and replacing blueprint meshes.
/// </summary>
internal static class PrefabStructureHelper {
	internal static void Reset() => DormantCloneHelper.Reset();
	internal static void StripMeshComponents(
		GameObject root,
		Func<Transform, bool> exclude,
		bool stripLodGroups
	) {
		if (root == null) return;
		if (stripLodGroups) {
			StripLodGroups(root, exclude);
		}
		StripMeshRenderers(root, exclude);
	}

	internal static void StripVanillaVisualsAndTriggers(Thing prefab) {
		if (prefab == null) return;
		GameObject root = prefab.gameObject;
		StripComponents<TMP_Text>(root);
		StripComponents<Canvas>(root);
		StripComponents<SpriteRenderer>(root);
		StripMeshComponents(root, exclude: null, stripLodGroups: true);
		StripComponents<Collider>(root);

		prefab.Interactables?.Clear();

		List<GameObject> staleTriggers = new();
		foreach (Transform tf in root.GetComponentsInChildren<Transform>(includeInactive: true)) {
			if (tf != root.transform && tf.name.IndexOf("ConnectionTrigger", StringComparison.OrdinalIgnoreCase) >= 0) {
				staleTriggers.Add(tf.gameObject);
			}
		}
		for (int i = 0; i < staleTriggers.Count; i++) {
			if (staleTriggers[i] != null) {
				Object.DestroyImmediate(staleTriggers[i]);
			}
		}
	}

	internal static void StripInheritedAnimators(Thing prefab) {
		if (prefab == null) return;
		StripComponents<Animator>(prefab.gameObject);
		prefab.BaseAnimator = null;
	}

	internal static void CollapseToSingleBuildState(Structure structure, bool canManufacture, bool blockAir) {
		if (structure?.BuildStates == null || structure.BuildStates.Count == 0) {
			return;
		}
		while (structure.BuildStates.Count > 1) {
			structure.BuildStates.RemoveAt(structure.BuildStates.Count - 1);
		}
		BuildState state = structure.BuildStates[0];
		if (state != null) {
			state.CanManufacture = canManufacture;
			state.BlockAir = blockAir;
		}
	}

	internal static Interactable EnsureStateInteractable(
		Thing prefab,
		InteractableType action,
		string name,
		int defaultState,
		bool canKeyInteract
	) {
		if (prefab == null) return null;
		prefab.Interactables ??= new List<Interactable>();
		for (int i = 0; i < prefab.Interactables.Count; i++) {
			Interactable existing = prefab.Interactables[i];
			if (existing != null && existing.Action == action) {
				existing.Parent = prefab;
				existing.State = defaultState;
				existing.CanKeyInteract = canKeyInteract;
				existing.JoinInProgressSync = true;
				return existing;
			}
		}
		Interactable created = new() {
			Parent = prefab,
			Action = action,
			StringKey = name,
			StringHash = Animator.StringToHash(name),
			State = defaultState,
			CanKeyInteract = canKeyInteract,
			JoinInProgressSync = true
		};
		prefab.Interactables.Add(created);
		return created;
	}

	internal static void ReindexInteractables(Thing prefab, bool includeAudioEvents = false) {
		if (prefab?.Interactables == null) return;
		for (int i = 0; i < prefab.Interactables.Count; i++) {
			Interactable inter = prefab.Interactables[i];
			if (inter != null) {
				inter.Parent = prefab;
				if (includeAudioEvents) {
					RebindAudioEventList(inter.AssociatedAudioEvents, prefab);
				}
			}
		}
	}

	internal static void RebindAudioEventList(List<Assets.Scripts.Sound.GameAudioEvent> events, Thing target) {
		if (events == null) {
			return;
		}
		for (int i = 0; i < events.Count; i++) {
			if (events[i] != null) {
				events[i].Parent = target;
			}
		}
	}

	private static void StripComponents<T>(GameObject root) where T : Component {
		T[] items = root.GetComponentsInChildren<T>(includeInactive: true);
		for (int i = 0; i < items.Length; i++) {
			if (items[i] != null) {
				Object.DestroyImmediate(items[i]);
			}
		}
	}

	private static void StripLodGroups(GameObject root, Func<Transform, bool> exclude) {
		foreach (LODGroup lod in root.GetComponentsInChildren<LODGroup>(true)) {
			if (lod == null || (exclude != null && exclude(lod.transform))) continue;
			Object.DestroyImmediate(lod);
		}
	}

	private static void StripMeshRenderers(GameObject root, Func<Transform, bool> exclude) {
		foreach (MeshRenderer mr in root.GetComponentsInChildren<MeshRenderer>(true)) {
			if (mr == null || (exclude != null && exclude(mr.transform))) continue;
			TextMesh tm = mr.GetComponent<TextMesh>();
			if (tm != null) {
				Object.DestroyImmediate(tm);
			}
			MeshFilter mf = mr.GetComponent<MeshFilter>();
			Object.DestroyImmediate(mr);
			if (mf != null) {
				Object.DestroyImmediate(mf);
			}
		}
	}

	internal static void ClearVanillaBuildStateVisuals(
		Structure structure,
		MeshRenderer primaryVisualizer,
		bool preserveLinkedObjects,
		bool visualizerOnAllStates,
		bool clearBlueprint
	) {
		if (structure == null) return;
		structure.structureRenderMode = StructureRenderMode.Standard;

		if (clearBlueprint) {
			structure.Blueprint = null;
			structure.Wireframe = null;
		}

		if (structure.BuildStates == null) return;
		for (int i = 0; i < structure.BuildStates.Count; i++) {
			ResetBuildStateVisual(
				structure.BuildStates[i],
				(visualizerOnAllStates || i == 0) ? primaryVisualizer : null,
				preserveLinkedObjects
			);
		}
	}

	private static void ResetBuildStateVisual(BuildState bs, MeshRenderer visualizer, bool preserveLinkedObjects) {
		if (bs == null) return;
		bs.initialDrawData = new Rendering.DrawData {
			mesh = null,
			materials = Array.Empty<Material>()
		};
		bs.RendererInstance = null;
		bs.Visualizer = visualizer;
		bs.StateMeshes?.Clear();
		if (!preserveLinkedObjects) {
			bs.LinkedGameObjects?.Clear();
		}
	}

	internal static void RebuildThingRenderers(Thing thing, MeshRenderer[] renderers) {
		if (thing == null) return;

		// Vanilla Stationeers prefabs leave Thing.Renderers empty because Thing.Awake() appends a
		// ThingRenderer for every child MeshRenderer without clearing first. Populating Renderers on
		// a dormant prefab causes every spawned instance to carry duplicate entries and forces hidden
		// BuildState 0 meshes back on during OnStartRender().
		if (!thing.gameObject.activeInHierarchy) {
			thing.Renderers = new List<ThingRenderer>();
			return;
		}

		int count = renderers?.Length ?? 0;
		thing.Renderers = new List<ThingRenderer>(count);
		if (renderers != null) {
			for (int i = 0; i < renderers.Length; i++) {
				if (renderers[i] != null) {
					thing.Renderers.Add(new ThingRenderer(thing, renderers[i]));
				}
			}
		}
		EnsureRendererPropertyDictionaries(thing);
	}

	internal static ThingRenderer FindThingRenderer(Thing thing, Renderer target) {
		if (thing == null || thing.Renderers == null || target == null) return null;
		for (int i = 0; i < thing.Renderers.Count; i++) {
			ThingRenderer tr = thing.Renderers[i];
			if (tr != null && tr.GetRenderer() == target) {
				return tr;
			}
		}
		return null;
	}

	internal static void ApplySharedMaterials(Thing thing, Renderer renderer, Material[] materials, bool notifyRenderStateChanged) {
		if (renderer == null || materials == null) return;
		renderer.sharedMaterials = materials;
		ThingRenderer tr = FindThingRenderer(thing, renderer);
		if (tr == null) return;
		tr.sharedMaterials = materials;
		if (notifyRenderStateChanged) {
			tr.RenderStateChanged();
		}
	}

	internal static void BindBuildStateRenderers(Structure structure, Renderer[] stateRenderers) {
		if (structure == null || structure.BuildStates == null || stateRenderers == null || stateRenderers.Length == 0) return;

		Renderer fallback = null;
		for (int i = 0; i < structure.BuildStates.Count; i++) {
			BuildState bs = structure.BuildStates[i];
			if (bs == null) continue;

			Renderer candidate = i < stateRenderers.Length ? stateRenderers[i] : null;
			Renderer chosen = candidate != null ? candidate : fallback;
			if (chosen == null) continue;

			fallback = chosen;
			bs.Visualizer = chosen;
			bs.RendererInstance = FindThingRenderer(structure, chosen);
		}
	}

	internal static void EnsureRendererPropertyDictionaries(Thing thing) {
		if (thing == null || thing.Renderers == null) return;
		for (int i = 0; i < thing.Renderers.Count; i++) {
			ThingRenderer tr = thing.Renderers[i];
			if (tr == null) continue;
			tr._vectorProperties ??= new Dictionary<int, Vector4>();
			tr._floatProperties ??= new Dictionary<int, float>();
		}
	}

	internal static void SetLayerRecursively(GameObject root, int layer) {
		if (root == null) return;
		root.layer = layer;
		foreach (Transform child in root.transform) {
			SetLayerRecursively(child.gameObject, layer);
		}
	}

	internal static void ReplaceBlueprintMesh(Thing target, Thing source, GameObject modelRoot) =>
		DormantCloneHelper.ReplaceBlueprintMesh(target, source, modelRoot);
}

/// <summary>
/// Internal helpers for wiring <see cref="SmallGrid"/> power/data connection open ends.
/// </summary>
internal static class PrefabConnectionHelper {
	internal static Connection AddFaceConnection(
		SmallGrid target,
		Vector3 outwardDirection,
		NetworkType connectionType,
		ConnectionRole role,
		float cellHalfSize,
		float outsideOffset,
		string objectName
	) {
		if (target == null) return null;

		Vector3 outward = outwardDirection.sqrMagnitude > 1e-6f ? outwardDirection.normalized : Vector3.down;
		Vector3 up = Mathf.Abs(Vector3.Dot(outward, Vector3.up)) < 0.9f ? Vector3.up : Vector3.forward;

		GameObject connGo = new(string.IsNullOrEmpty(objectName) ? "PowerConnection" : objectName);
		connGo.transform.SetParent(target.transform, worldPositionStays: false);
		connGo.transform.localPosition = outward * (cellHalfSize + outsideOffset);
		connGo.transform.localRotation = Quaternion.LookRotation(-outward, up);

		Connection connection = new(target) {
			ConnectionType = connectionType,
			ConnectionRole = role,
			Transform = connGo.transform
		};
		target.OpenEnds ??= new List<Connection>();
		target.OpenEnds.Add(connection);
		return connection;
	}

	internal static bool RebindOpenEnd(
		SmallGrid target,
		SmallGrid source,
		string triggerChildName,
		NetworkType fallbackType,
		ConnectionRole fallbackRole
	) {
		if (target == null || string.IsNullOrEmpty(triggerChildName)) return false;

		Transform connTf = target.transform.Find(triggerChildName);
		if (connTf == null) return false;

		connTf.gameObject.SetActive(true);
		Collider connCol = connTf.GetComponent<Collider>();
		NetworkType connType = source != null && source.OpenEnds != null && source.OpenEnds.Count > 0
			? source.OpenEnds[0].ConnectionType
			: fallbackType;
		ConnectionRole connRole = source != null && source.OpenEnds != null && source.OpenEnds.Count > 0
			? source.OpenEnds[0].ConnectionRole
			: fallbackRole;

		target.OpenEnds = new List<Connection> {
			new(target) {
				ConnectionType = connType,
				ConnectionRole = connRole,
				Transform = connTf,
				Collider = connCol
			}
		};
		return true;
	}

	internal static bool AddOpenEnd(
		SmallGrid target,
		string triggerChildName,
		NetworkType connectionType,
		ConnectionRole role,
		float fallbackTriggerRadius
	) {
		if (target == null || string.IsNullOrEmpty(triggerChildName)) return false;

		Transform connTf = PrefabRegistryHelper.FindChildByNames(target.transform, triggerChildName);
		if (connTf == null) return false;

		connTf.gameObject.SetActive(true);
		Collider connCol = connTf.GetComponent<Collider>();
		if (connCol == null && fallbackTriggerRadius > 0f) {
			SphereCollider sc = connTf.gameObject.AddComponent<SphereCollider>();
			sc.radius = fallbackTriggerRadius;
			sc.isTrigger = true;
			connCol = sc;
		}

		target.OpenEnds ??= new List<Connection>();
		target.OpenEnds.Add(new Connection(target) {
			ConnectionType = connectionType,
			ConnectionRole = role,
			Transform = connTf,
			Collider = connCol
		});
		return true;
	}
}

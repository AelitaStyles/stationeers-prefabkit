// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using Assets.Scripts;
using Assets.Scripts.Objects;
using Assets.Scripts.Objects.Items;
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
		if (!string.IsNullOrEmpty(prefab.CustomName)) {
			PrefabLocalization.EnsureThingRegistered(prefab.PrefabHash, prefab.CustomName);
		}
		Prefab.RegisterExisting(prefab);
		RegisterSourcePrefab(prefab);

		if (DynamicThing.DynamicThingPrefabs is { } dynamicPrefabs) {
			if (!dynamicPrefabs.Contains(prefab)) {
				dynamicPrefabs.Add(prefab);
			}
			dynamicPrefabs.Sort((x, y) => x.CompareTo(y));
		}

		if (prefab is Cartridge cartridge
			&& Cartridge.AllCartridgePrefabs is { } cartridgePrefabs
			&& !cartridgePrefabs.Contains(cartridge)) {
			cartridgePrefabs.Add(cartridge);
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
	/// Registers a custom <see cref="Structure"/> prefab with both <see cref="Prefab.RegisterExisting"/>
	/// and <see cref="WorldManager.SourcePrefabs"/>.
	/// </summary>
	public static void RegisterStructurePrefab(Structure structure) {
		if (structure == null) return;
		if (!string.IsNullOrEmpty(structure.CustomName)) {
			PrefabLocalization.EnsureThingRegistered(structure.PrefabHash, structure.CustomName);
		}
		Prefab.RegisterExisting(structure);
		RegisterSourcePrefab(structure);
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
	/// Removes <see cref="MeshRenderer"/>, <see cref="MeshFilter"/>, and optionally
	/// <see cref="LODGroup"/> components beneath <paramref name="root"/>, skipping any transform
	/// matched by <paramref name="exclude"/>.
	/// </summary>
	public static void StripMeshComponents(
		GameObject root,
		Func<Transform, bool> exclude = null,
		bool stripLodGroups = false
	) {
		if (root == null) return;
		if (stripLodGroups) {
			foreach (LODGroup lod in root.GetComponentsInChildren<LODGroup>(true)) {
				if (lod == null || (exclude != null && exclude(lod.transform))) continue;
				Object.DestroyImmediate(lod);
			}
		}
		foreach (MeshRenderer mr in root.GetComponentsInChildren<MeshRenderer>(true)) {
			if (mr == null || (exclude != null && exclude(mr.transform))) continue;
			MeshFilter mf = mr.GetComponent<MeshFilter>();
			Object.DestroyImmediate(mr);
			if (mf != null) {
				Object.DestroyImmediate(mf);
			}
		}
	}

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
	) {
		if (structure == null) return;
		structure.structureRenderMode = StructureRenderMode.Standard;

		if (clearBlueprint) {
			structure.Blueprint = null;
			structure.Wireframe = null;
		}

		if (structure.BuildStates == null) return;
		for (int i = 0; i < structure.BuildStates.Count; i++) {
			BuildState bs = structure.BuildStates[i];
			if (bs == null) continue;
			bs.initialDrawData = new Rendering.DrawData {
				mesh = null,
				materials = Array.Empty<Material>()
			};
			bs.RendererInstance = null;
			bs.Visualizer = (visualizerOnAllStates || i == 0) ? primaryVisualizer : null;
			bs.StateMeshes?.Clear();
			if (!preserveLinkedObjects) {
				bs.LinkedGameObjects?.Clear();
			}
		}
	}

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
	) {
		if (target == null || string.IsNullOrEmpty(triggerChildName)) return false;

		Transform connTf = target.transform.Find(triggerChildName);
		if (connTf == null) return false;

		connTf.gameObject.SetActive(true);
		Collider connCol = connTf.GetComponent<Collider>();
		NetworkType connType = source?.OpenEnds != null && source.OpenEnds.Count > 0
			? source.OpenEnds[0].ConnectionType
			: fallbackType;
		ConnectionRole connRole = source?.OpenEnds != null && source.OpenEnds.Count > 0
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
	/// Finds the <see cref="ThingRenderer"/> in <paramref name="thing"/>'s renderer list wrapping <paramref name="target"/>.
	/// </summary>
	public static ThingRenderer FindThingRenderer(Thing thing, Renderer target) {
		if (thing?.Renderers == null || target == null) return null;
		for (int i = 0; i < thing.Renderers.Count; i++) {
			ThingRenderer tr = thing.Renderers[i];
			if (tr != null && tr.GetRenderer() == target) {
				return tr;
			}
		}
		return null;
	}

	/// <summary>
	/// Binds each <see cref="Structure.BuildStates"/> entry's <see cref="BuildState.Visualizer"/> and
	/// <see cref="BuildState.RendererInstance"/> to the corresponding renderer in <paramref name="stateRenderers"/>
	/// (falling back to the last non-null renderer) so <c>Structure.UpdateStateVisualizer</c> runs per-state
	/// visibility, colliders, and interactables cleanly.
	/// </summary>
	public static void BindBuildStateRenderers(Structure structure, params Renderer[] stateRenderers) {
		if (structure?.BuildStates == null || stateRenderers == null || stateRenderers.Length == 0) return;

		Renderer fallback = null;
		for (int i = 0; i < structure.BuildStates.Count; i++) {
			BuildState bs = structure.BuildStates[i];
			if (bs == null) continue;

			Renderer candidate = i < stateRenderers.Length ? stateRenderers[i] : null;
			Renderer chosen = candidate ?? fallback;
			if (chosen == null) continue;

			fallback = chosen;
			bs.Visualizer = chosen;
			bs.RendererInstance = FindThingRenderer(structure, chosen);
		}
	}

	/// <summary>
	/// Initialises missing <see cref="ThingRenderer"/> shader property dictionaries on cloned prefabs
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
	/// and fits <paramref name="target"/>'s non-trigger <see cref="BoxCollider"/> and <see cref="Thing.Bounds"/>.
	/// Returns <c>true</c> if at least one mesh contributed bounds.
	/// </summary>
	public static bool FitBoundsToModel(
		Thing target,
		GameObject modelRoot,
		bool stripMeshColliders = false,
		bool addBoxColliderIfMissing = false
	) {
		if (target == null || modelRoot == null) return false;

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

		if (!hasBounds) return false;

		if (stripMeshColliders) {
			foreach (MeshCollider mc in target.GetComponentsInChildren<MeshCollider>(true)) {
				if (mc != null && !mc.isTrigger) {
					Object.DestroyImmediate(mc);
				}
			}
		}

		BoxCollider col = null;
		BoxCollider rootCol = target.GetComponent<BoxCollider>();
		if (rootCol != null && !rootCol.isTrigger) {
			col = rootCol;
		} else {
			foreach (BoxCollider candidate in target.GetComponentsInChildren<BoxCollider>(true)) {
				if (candidate != null && !candidate.isTrigger) {
					col = candidate;
					break;
				}
			}
		}

		if (col == null && addBoxColliderIfMissing) {
			col = target.gameObject.AddComponent<BoxCollider>();
		}

		if (col != null) {
			col.center = col.transform == target.transform
				? combined.center
				: col.transform.InverseTransformPoint(target.transform.TransformPoint(combined.center));
			col.size = combined.size;
		}

		target.Bounds = combined;
		return true;
	}

	/// <summary>
	/// Clones <paramref name="source"/>'s <see cref="Thing.Blueprint"/>, keeps it inactive under
	/// <see cref="Prefab.PrefabsGameObject"/>, and swaps its mesh to the first <see cref="MeshFilter"/>
	/// found under <paramref name="modelRoot"/> (or <paramref name="target"/>).
	/// </summary>
	public static void ReplaceBlueprintMesh(Thing target, Thing source, GameObject modelRoot = null) {
		if (target == null || source?.Blueprint == null) return;

		Mesh bodyMesh = (modelRoot != null
			? modelRoot.GetComponentInChildren<MeshFilter>(true)
			: target.GetComponentInChildren<MeshFilter>(true))?.sharedMesh;
		if (bodyMesh == null) return;

		GameObject bp = Object.Instantiate(source.Blueprint);
		bp.name = $"{target.PrefabName}_Blueprint";
		bp.SetActive(false);

		if (Prefab.PrefabsGameObject != null) {
			bp.transform.SetParent(Prefab.PrefabsGameObject.transform, false);
		}

		MeshFilter filter = bp.GetComponentInChildren<MeshFilter>(true);
		if (filter != null) {
			filter.sharedMesh = bodyMesh;
		}

		target.Blueprint = bp;
	}

	/// <summary>
	/// Attaches <paramref name="variant"/> to <paramref name="targetKit"/>, updating its BuildState 0
	/// <c>ToolEntry</c> and adding it to <c>Constructables</c> if not already present.
	/// Returns <c>true</c> if added.
	/// </summary>
	public static bool AttachConstructable(MultiConstructor targetKit, Structure variant) {
		if (targetKit == null || variant == null) {
			return false;
		}
		if (variant.BuildStates != null && variant.BuildStates.Count > 0 && variant.BuildStates[0]?.Tool != null) {
			variant.BuildStates[0].Tool.ToolEntry = targetKit;
		}
		targetKit.Constructables ??= new List<Structure>();
		if (!targetKit.Constructables.Contains(variant)) {
			targetKit.Constructables.Add(variant);
			return true;
		}
		return false;
	}

	/// <summary>
	/// Removes <paramref name="variant"/> from <paramref name="sourceKit"/>'s <c>Constructables</c> list.
	/// </summary>
	public static bool DetachConstructable(MultiConstructor sourceKit, Structure variant) {
		if (sourceKit?.Constructables == null || variant == null) {
			return false;
		}
		return sourceKit.Constructables.Remove(variant);
	}

	/// <summary>
	/// Attaches all constructable variants from <paramref name="sourceKit"/> onto <paramref name="targetKit"/>
	/// without removing them from <paramref name="sourceKit"/>. Returns the number of newly added variants.
	/// </summary>
	public static int MergeConstructables(MultiConstructor sourceKit, MultiConstructor targetKit) {
		if (sourceKit?.Constructables == null || targetKit == null) {
			return 0;
		}
		int merged = 0;
		foreach (Structure variant in sourceKit.Constructables) {
			if (AttachConstructable(targetKit, variant)) {
				merged++;
			}
		}
		return merged;
	}

	private static readonly Dictionary<(Mesh, int), float> SubmeshAspectCache = new();

	/// <summary>
	/// Clears static mesh inspection caches on <see cref="Prefab.Clear"/>.
	/// </summary>
	public static void Reset() {
		SubmeshAspectCache.Clear();
	}

	/// <summary>
	/// Finds the first descendant transform under <paramref name="root"/> (excluding <paramref name="root"/>
	/// itself) whose name matches any entry in <paramref name="names"/> case-insensitively.
	/// </summary>
	public static Transform FindChildByNames(Transform root, params string[] names) {
		if (root == null || names == null || names.Length == 0) return null;
		foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) {
			if (t == root) continue;
			for (int i = 0; i < names.Length; i++) {
				if (string.Equals(t.name, names[i], StringComparison.OrdinalIgnoreCase)) {
					return t;
				}
			}
		}
		return null;
	}

	/// <summary>
	/// Finds the first <see cref="MeshRenderer"/> on or under a descendant transform matching
	/// <paramref name="names"/> case-insensitively.
	/// </summary>
	public static MeshRenderer FindRendererByChildNames(Transform root, params string[] names) {
		Transform tf = FindChildByNames(root, names);
		return tf != null ? (tf.GetComponent<MeshRenderer>() ?? tf.GetComponentInChildren<MeshRenderer>(true)) : null;
	}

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
	) {
		if (renderer == null || submeshIndex < 0) return defaultAspect;
		MeshFilter mf = renderer.GetComponent<MeshFilter>();
		Mesh mesh = mf != null ? mf.sharedMesh : null;
		if (mesh == null || !mesh.isReadable || submeshIndex >= mesh.subMeshCount) return defaultAspect;

		var key = (mesh, submeshIndex);
		if (SubmeshAspectCache.TryGetValue(key, out float cached)) return cached;

		Vector3[] verts = mesh.vertices;
		Vector2[] uvs = mesh.uv;
		int[] tris = mesh.GetTriangles(submeshIndex);
		if (verts == null || uvs == null || uvs.Length != verts.Length || tris == null || tris.Length < 3) {
			SubmeshAspectCache[key] = defaultAspect;
			return defaultAspect;
		}

		double sumDu = 0.0;
		double sumDv = 0.0;
		double totalWeight = 0.0;
		for (int i = 0; i + 2 < tris.Length; i += 3) {
			int i0 = tris[i];
			int i1 = tris[i + 1];
			int i2 = tris[i + 2];
			Vector3 dp1 = verts[i1] - verts[i0];
			Vector3 dp2 = verts[i2] - verts[i0];
			Vector2 duv1 = uvs[i1] - uvs[i0];
			Vector2 duv2 = uvs[i2] - uvs[i0];
			float det = duv1.x * duv2.y - duv2.x * duv1.y;
			float absDet = Mathf.Abs(det);
			if (absDet < 1e-7f) continue;

			float invDet = 1f / det;
			Vector3 dPdu = (dp1 * duv2.y - dp2 * duv1.y) * invDet;
			Vector3 dPdv = (dp2 * duv1.x - dp1 * duv2.x) * invDet;
			sumDu += dPdu.magnitude * absDet;
			sumDv += dPdv.magnitude * absDet;
			totalWeight += absDet;
		}

		float aspect = (totalWeight > 1e-7 && sumDv > 1e-7)
			? Mathf.Clamp((float)(sumDu / sumDv), minAspect, maxAspect)
			: defaultAspect;
		SubmeshAspectCache[key] = aspect;
		return aspect;
	}
}

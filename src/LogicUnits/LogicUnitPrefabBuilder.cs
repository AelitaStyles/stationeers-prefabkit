// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using Assets.Scripts.Objects;
using Assets.Scripts.Objects.Electrical;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Stationeers.PrefabKit;

/// <summary>
/// Declarative descriptor for a single screwdriver-configurable terminal on a programmatic logic unit.
/// </summary>
public readonly struct LogicScrewSpec {
	/// <summary>Interactable action slot (e.g. <see cref="InteractableType.Button1"/> through <see cref="InteractableType.Button17"/>).</summary>
	public readonly InteractableType Action;

	/// <summary>Child GameObject suffix and fallback contextual tooltip name.</summary>
	public readonly string Name;

	/// <summary>Short PCB silkscreen legend rendered beside the screw terminal.</summary>
	public readonly string Label;

	/// <summary>Optional explicit <c>(x, y)</c> position on the front faceplate; when <c>null</c>, laid out automatically.</summary>
	public readonly Vector2? FacePosition;

	/// <summary>Optional screw mesh/collider scale override; when <c>&lt;= 0</c>, uses <see cref="LogicUnitFaceLayout.RecommendedScrewScale"/>.</summary>
	public readonly float ScrewScale;

	/// <summary>Creates a screw terminal specification.</summary>
	public LogicScrewSpec(
		InteractableType action,
		string name,
		string label,
		Vector2? facePosition = null,
		float screwScale = 0f
	) {
		Action = action;
		Name = name ?? string.Empty;
		Label = label ?? string.Empty;
		FacePosition = facePosition;
		ScrewScale = screwScale;
	}
}

/// <summary>
/// Declarative specification for programmatically building a custom <see cref="LogicUnitBase"/> prefab
/// with 3D vector silkscreen title, labelled screw terminals, and localisation.
/// </summary>
public sealed class LogicUnitSpec {
	/// <summary>Unique Stationeers prefab name (e.g. <c>StructureLogicAirlockController</c>).</summary>
	public string PrefabName { get; set; }

	/// <summary>Localised display name shown in build menus, tooltips, and Stationpedia.</summary>
	public string DisplayName { get; set; }

	/// <summary>Optional Stationpedia / tooltip description.</summary>
	public string Description { get; set; }

	/// <summary>Short header text printed on the front faceplate.</summary>
	public string FaceplateTitle { get; set; }

	/// <summary>Vanilla logic unit prefab name cloned as the physical housing (defaults to <c>StructureLogicReader</c>).</summary>
	public string SourcePrefabName { get; set; } = "StructureLogicReader";

	/// <summary>Cable port topology (defaults to <see cref="LogicConnectionMode.SplitPowerAndData"/>: 1 Power + 1 Data).</summary>
	public LogicConnectionMode ConnectionMode { get; set; } = LogicConnectionMode.SplitPowerAndData;

	/// <summary>Maximum screw columns when auto-laying out terminals without explicit positions.</summary>
	public int MaxColumns { get; set; } = 3;

	/// <summary>Optional explicit <c>(x, y)</c> faceplate position for the title (defaults to centre of the chip).</summary>
	public Vector2? TitlePosition { get; set; }

	/// <summary>Screw terminals mounted on the unit's front faceplate.</summary>
	public IReadOnlyList<LogicScrewSpec> Screws { get; set; } = Array.Empty<LogicScrewSpec>();
}

/// <summary>
/// Programmatically builds custom <see cref="LogicUnitBase"/> prefabs by cloning a vanilla logic housing,
/// replacing its top silkscreen with native 3D vector block-font geometry, and mounting screw terminals.
/// </summary>
public static class LogicUnitPrefabBuilder {
	static LogicUnitPrefabBuilder() => PrefabResetRegistry.Register(Reset);

	/// <summary>
	/// Clones a vanilla logic unit housing, swaps to <typeparamref name="TTarget"/>, mounts all declared
	/// screw terminals and 3D vector faceplate lettering, registers the prefab, and renders its 3D thumbnail.
	/// </summary>
	public static TTarget Build<TTarget>(LogicUnitSpec spec, Action<TTarget> configure = null) where TTarget : LogicUnitBase {
		if (spec == null || string.IsNullOrEmpty(spec.PrefabName)) {
			return null;
		}

		TTarget existing = Prefab.Find<TTarget>(spec.PrefabName);
		if (existing != null) {
			return existing;
		}

		string sourceName = string.IsNullOrEmpty(spec.SourcePrefabName) ? "StructureLogicReader" : spec.SourcePrefabName;
		LogicUnitBase source = Prefab.Find<LogicUnitBase>(sourceName);
		if (source == null) {
			return null;
		}

		TTarget built = PrefabCloneHelper.CloneDormantWithSwap<LogicUnitBase, TTarget>(
			source,
			spec.PrefabName,
			clone => ConfigureClone(clone, source, spec, configure)
		);
		if (built == null) {
			return null;
		}

		RegisterLogicPrefab(built);
		return built;
	}

	/// <summary>Disposes generated housing meshes and cloned blueprint prefabs on <c>Prefab.Clear</c> or shutdown.</summary>
	public static void Reset() {
		LogicUnitHousingMeshBuilder.Reset();
		LogicUnitBlueprintBuilder.Reset();
	}

	private static void ConfigureClone<TTarget>(
		TTarget clone,
		LogicUnitBase source,
		LogicUnitSpec spec,
		Action<TTarget> configure
	) where TTarget : LogicUnitBase {
		string displayName = spec.DisplayName ?? spec.PrefabName;
		clone.CustomName = displayName;
		PrefabLocalization.RegisterThing(clone.PrefabHash, displayName, spec.Description);

		LogicUnitConnectionWiring.Apply(clone, spec.ConnectionMode);
		RebindOnOffButton(clone);
		LogicUnitScrewTemplate template = LogicUnitScrewMount.ExtractAndClearVanillaScrews(clone);
		Vector2[] screwPositions = LogicUnitScrewMount.MountAll(clone, spec, template);
		Mesh housingMesh = LogicUnitHousingMeshBuilder.ApplyFaceplateMesh(clone, spec, screwPositions);
		LogicUnitScrewMount.RebuildHousingRenderers(clone);
		LogicUnitBlueprintBuilder.Apply(clone, source, spec, housingMesh, screwPositions, template.FaceZ);

		configure?.Invoke(clone);
	}

	private static void RebindOnOffButton(LogicUnitBase clone) {
		Objects.Electrical.LogicOnOffButton button = clone.GetComponentInChildren<Objects.Electrical.LogicOnOffButton>(includeInactive: true);
		if (button == null) {
			return;
		}
		button.parentLogicUnit = clone;
		clone.OnOffButton = button;
	}

	private static void RegisterLogicPrefab(LogicUnitBase built) {
		PrefabRegistryHelper.RegisterStructurePrefab(built);
		if (LogicUnitBase.AllLogicPrefabs != null && !LogicUnitBase.AllLogicPrefabs.Contains(built)) {
			LogicUnitBase.AllLogicPrefabs.Add(built);
		}
		if (!PrefabRegistryHelper.IsHeadless) {
			PrefabThumbnailRenderer.AssignRenderedThumbnail(
				built,
				viewDir: new Vector3(-0.32f, 0.30f, 0.90f),
				padRatio: 0.05f,
				renderSize: 512,
				softShadows: false,
				ambientLight: new Color(0.28f, 0.28f, 0.30f)
			);
		}
	}
}

/// <summary>Captured geometry and material template from a vanilla logic unit screw terminal.</summary>
internal struct LogicUnitScrewTemplate {
	public Mesh Mesh;
	public Material[] Materials;
	public float ColliderRadius;
	public Vector3 ColliderCenter;
	public float FaceZ;
	public Quaternion Rotation;
	public int Layer;
}

/// <summary>Extracts vanilla screw terminal geometry and mounts declarative screw terminals onto a cloned logic unit.</summary>
internal static class LogicUnitScrewMount {
	internal static LogicUnitScrewTemplate ExtractAndClearVanillaScrews(LogicUnitBase clone) {
		LogicUnitScrewTemplate template = new() {
			ColliderRadius = 0.045f,
			FaceZ = 0.09445f,
			Rotation = Quaternion.identity,
			Layer = clone.gameObject.layer
		};
		if (clone.Interactables == null) {
			return template;
		}

		bool captured = false;
		for (int i = clone.Interactables.Count - 1; i >= 0; i--) {
			Interactable inter = clone.Interactables[i];
			if (inter == null || !IsScrewAction(inter.Action)) {
				continue;
			}
			RemoveVanillaScrew(clone, inter, ref template, ref captured);
			clone.Interactables.RemoveAt(i);
		}
		return template;
	}

	internal static Vector2[] MountAll(LogicUnitBase clone, LogicUnitSpec spec, LogicUnitScrewTemplate template) {
		IReadOnlyList<LogicScrewSpec> screws = spec.Screws;
		if (screws == null || screws.Count == 0) {
			return Array.Empty<Vector2>();
		}

		// On a vanilla logic housing facing +Z, +X is visual left and -X is visual right.
		Vector2[] autoPositions = LogicUnitFaceLayout.ComputeScrewGrid(
			screws.Count,
			minX: 0.144f,
			maxX: -0.144f,
			topY: 0.035f,
			bottomY: -0.145f,
			maxColumns: spec.MaxColumns
		);
		float defaultScale = LogicUnitFaceLayout.RecommendedScrewScale(screws.Count);
		clone.Interactables ??= new List<Interactable>();

		Vector2[] resolved = new Vector2[screws.Count];
		for (int i = 0; i < screws.Count; i++) {
			LogicScrewSpec screw = screws[i];
			Vector2 pos = screw.FacePosition ?? autoPositions[i];
			float scale = screw.ScrewScale > 0f ? screw.ScrewScale : defaultScale;
			resolved[i] = pos;
			CreateScrewTerminal(clone, screw, pos, scale, template);
		}
		return resolved;
	}

	internal static void RebuildHousingRenderers(LogicUnitBase clone) {
		MeshRenderer[] allRenderers = clone.GetComponentsInChildren<MeshRenderer>(includeInactive: true);
		PrefabRegistryHelper.RebuildThingRenderers(clone, allRenderers);
	}

	private static void RemoveVanillaScrew(
		LogicUnitBase clone,
		Interactable inter,
		ref LogicUnitScrewTemplate template,
		ref bool captured
	) {
		if (inter.Collider == null) {
			return;
		}
		GameObject screwGo = inter.Collider.gameObject;
		if (!captured) {
			captured = TryCaptureTemplate(screwGo, ref template);
		}
		if (screwGo != clone.gameObject) {
			Object.DestroyImmediate(screwGo);
		}
	}

	private static bool TryCaptureTemplate(GameObject screwGo, ref LogicUnitScrewTemplate template) {
		if (screwGo == null) {
			return false;
		}
		MeshFilter mf = screwGo.GetComponent<MeshFilter>();
		MeshRenderer mr = screwGo.GetComponent<MeshRenderer>();
		SphereCollider sc = screwGo.GetComponent<SphereCollider>();
		template.Mesh = mf != null ? mf.sharedMesh : null;
		template.Materials = mr != null ? mr.sharedMaterials : null;
		template.ColliderRadius = sc != null ? sc.radius : 0.045f;
		template.ColliderCenter = sc != null ? sc.center : Vector3.zero;
		template.FaceZ = screwGo.transform.localPosition.z;
		template.Rotation = screwGo.transform.localRotation;
		template.Layer = screwGo.layer;
		return template.Mesh != null;
	}

	private static bool IsScrewAction(InteractableType action) {
		return action is InteractableType.Button1
			or InteractableType.Button2
			or InteractableType.Button3
			or InteractableType.Button4
			or InteractableType.Button5
			or InteractableType.Button6
			or InteractableType.Button7
			or InteractableType.Button8
			or InteractableType.Button9
			or InteractableType.Button10
			or InteractableType.Button11
			or InteractableType.Button12
			or InteractableType.Button13
			or InteractableType.Button14
			or InteractableType.Button15
			or InteractableType.Button16
			or InteractableType.Button17
			or InteractableType.Mode;
	}

	private static void CreateScrewTerminal(
		LogicUnitBase clone,
		LogicScrewSpec screw,
		Vector2 pos,
		float scale,
		LogicUnitScrewTemplate template
	) {
		string childName = string.IsNullOrEmpty(screw.Name)
			? $"Screw_{screw.Action}"
			: $"Screw_{screw.Name.Replace(" ", string.Empty)}";
		GameObject screwGo = new(childName);
		screwGo.transform.SetParent(clone.transform, worldPositionStays: false);
		screwGo.transform.localPosition = new Vector3(pos.x, pos.y, template.FaceZ);
		screwGo.transform.localRotation = template.Rotation;
		screwGo.transform.localScale = Vector3.one * scale;
		screwGo.layer = template.Layer;

		AttachScrewVisuals(screwGo, template);

		SphereCollider col = screwGo.AddComponent<SphereCollider>();
		col.center = template.ColliderCenter;
		col.radius = template.ColliderRadius;
		col.isTrigger = true;

		Interactable inter = new() {
			Parent = clone,
			Action = screw.Action,
			Collider = col,
			StringKey = string.IsNullOrEmpty(screw.Name) ? screw.Label : screw.Name,
			CanKeyInteract = true,
			JoinInProgressSync = false
		};
		inter.CacheBounds();
		clone.Interactables.Add(inter);
	}

	private static void AttachScrewVisuals(GameObject screwGo, LogicUnitScrewTemplate template) {
		if (PrefabRegistryHelper.IsHeadless || template.Mesh == null) {
			return;
		}
		MeshFilter mf = screwGo.AddComponent<MeshFilter>();
		mf.sharedMesh = template.Mesh;
		MeshRenderer mr = screwGo.AddComponent<MeshRenderer>();
		if (template.Materials != null && template.Materials.Length > 0) {
			mr.sharedMaterials = template.Materials;
		}
		mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
	}
}

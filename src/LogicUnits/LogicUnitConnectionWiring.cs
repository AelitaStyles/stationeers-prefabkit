// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System.Collections.Generic;
using Assets.Scripts.Objects;
using Assets.Scripts.Objects.Electrical;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Stationeers.PrefabKit;

/// <summary>
/// Cable port layout for programmatic <see cref="LogicUnitBase"/> prefabs.
/// </summary>
public enum LogicConnectionMode : byte {
	/// <summary>Separate Power input (top) and Data input (bottom), matching vanilla <c>StructureCircuitHousing</c>.</summary>
	SplitPowerAndData = 0,

	/// <summary>Single joined Power and Data port (top), matching vanilla <c>StructureCircuitHousingCompact</c>.</summary>
	JoinedPowerAndData = 1,

	/// <summary>Directional Data Input (left), Data Output (right), and Power input (top), matching vanilla <c>StructureLogicReader</c>.</summary>
	DirectionalData = 2,

	/// <summary>Preserves the cloned source prefab's original cable ports unchanged.</summary>
	PreserveSource = 3
}

/// <summary>
/// Rewires <see cref="SmallGrid.OpenEnds"/> and <see cref="LogicUnitBase"/> network indices on cloned logic units
/// using vanilla <c>StructureCircuitHousing</c>, <c>StructureCircuitHousingCompact</c>, and <c>StructureLogicReader</c> port templates.
/// </summary>
internal static class LogicUnitConnectionWiring {
	private const string SplitTemplatePrefab = "StructureCircuitHousing";
	private const string JoinedTemplatePrefab = "StructureCircuitHousingCompact";
	private const string DirectionalTemplatePrefab = "StructureLogicReader";

	/// <summary>Applies <paramref name="mode"/>'s cable port triggers and <see cref="SmallGrid.OpenEnds"/> onto <paramref name="clone"/>.</summary>
	internal static void Apply(LogicUnitBase clone, LogicConnectionMode mode) {
		if (clone == null || mode == LogicConnectionMode.PreserveSource) {
			return;
		}

		string templateName = ResolveTemplateName(mode);
		SmallGrid template = Prefab.Find<SmallGrid>(templateName);
		if (template == null || template.OpenEnds == null || template.OpenEnds.Count == 0) {
			return;
		}

		ClearExistingConnections(clone);
		CopyTemplateConnections(clone, template);
		BindLogicNetworkIndices(clone);
	}

	private static string ResolveTemplateName(LogicConnectionMode mode) {
		return mode switch {
			LogicConnectionMode.JoinedPowerAndData => JoinedTemplatePrefab,
			LogicConnectionMode.DirectionalData => DirectionalTemplatePrefab,
			_ => SplitTemplatePrefab
		};
	}

	private static void ClearExistingConnections(LogicUnitBase clone) {
		if (clone.OpenEnds == null) {
			clone.OpenEnds = new List<Connection>();
			return;
		}

		for (int i = 0; i < clone.OpenEnds.Count; i++) {
			Transform tf = clone.OpenEnds[i]?.Transform;
			if (tf != null && tf != clone.transform) {
				Object.DestroyImmediate(tf.gameObject);
			}
		}
		clone.OpenEnds.Clear();
	}

	private static void CopyTemplateConnections(LogicUnitBase clone, SmallGrid template) {
		for (int i = 0; i < template.OpenEnds.Count; i++) {
			Connection src = template.OpenEnds[i];
			if (src?.Transform == null) {
				continue;
			}

			GameObject triggerClone = Object.Instantiate(src.Transform.gameObject, clone.transform, worldPositionStays: false);
			triggerClone.name = src.Transform.gameObject.name;

			clone.OpenEnds.Add(new Connection(clone) {
				ConnectionType = src.ConnectionType,
				ConnectionRole = src.ConnectionRole,
				LocalGrid = src.LocalGrid,
				FacingGrid = src.FacingGrid,
				Transform = triggerClone.transform,
				Collider = triggerClone.GetComponent<Collider>()
			});
		}
	}

	private static void BindLogicNetworkIndices(LogicUnitBase clone) {
		int inputIdx = -1;
		int outputIdx = -1;
		int fallbackDataIdx = -1;

		for (int i = 0; i < clone.OpenEnds.Count; i++) {
			Connection conn = clone.OpenEnds[i];
			if ((conn.ConnectionType & NetworkType.Data) == 0) {
				continue;
			}
			if (fallbackDataIdx < 0) {
				fallbackDataIdx = i;
			}
			if (conn.ConnectionRole == ConnectionRole.Input && inputIdx < 0) {
				inputIdx = i;
			} else if (conn.ConnectionRole == ConnectionRole.Output && outputIdx < 0) {
				outputIdx = i;
			}
		}

		clone.Input1Index = inputIdx >= 0 ? inputIdx : fallbackDataIdx;
		clone.OutputIndex = outputIdx;
	}
}

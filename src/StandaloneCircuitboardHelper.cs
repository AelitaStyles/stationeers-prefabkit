// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Concurrent;
using Assets.Scripts.Objects.Electrical;
using Assets.Scripts.Objects.Items;
using Assets.Scripts.Objects.Motherboards;
using Cysharp.Threading.Tasks;
using HarmonyLib;
using Console = Assets.Scripts.Objects.Electrical.Console;

namespace Stationeers.PrefabKit;

/// <summary>
/// Thread-safe registry and Harmony patches for custom standalone console circuitboards cloned from
/// vanilla <c>CircuitboardGasDisplay</c>. Suppresses cloned <see cref="GasDisplay"/> polling, linking,
/// enslaving, and error-light checks without touching unrelated vanilla or third-party boards.
/// </summary>
[HarmonyPatch]
public static class StandaloneCircuitboardHelper {
	private static readonly ConcurrentDictionary<string, bool> Registered = new(StringComparer.Ordinal);

	/// <summary>
	/// Registers a cloned <c>CircuitboardGasDisplay</c> prefab name as a standalone circuitboard.
	/// Set <paramref name="blockConfigMode"/> to <c>true</c> for boards with no configuration screen.
	/// </summary>
	public static void Register(string prefabName, bool blockConfigMode = false) {
		if (!string.IsNullOrEmpty(prefabName)) {
			Registered[prefabName] = blockConfigMode;
		}
	}

	/// <summary>
	/// Thread-safe check returning <c>true</c> if <paramref name="board"/> is a registered standalone board.
	/// </summary>
	public static bool IsRegistered(Motherboard board) =>
		!ReferenceEquals(board, null)
		&& !string.IsNullOrEmpty(board.PrefabName)
		&& Registered.ContainsKey(board.PrefabName);

	private static bool ShouldBlockConfigMode(Motherboard board) =>
		!ReferenceEquals(board, null)
		&& !string.IsNullOrEmpty(board.PrefabName)
		&& Registered.TryGetValue(board.PrefabName, out bool blockConfig)
		&& blockConfig;

	[HarmonyPatch(typeof(GasDisplay), nameof(GasDisplay.OnThreadUpdate))]
	[HarmonyPrefix]
	private static bool GasDisplayOnThreadUpdatePrefix(GasDisplay __instance) =>
		!IsRegistered(__instance);

	[HarmonyPatch(typeof(GasDisplay), nameof(GasDisplay.UpdateEachFrame))]
	[HarmonyPrefix]
	private static bool GasDisplayUpdateEachFramePrefix(GasDisplay __instance) =>
		!IsRegistered(__instance);

	[HarmonyPatch(typeof(GasDisplay), nameof(GasDisplay.OnDeviceListChanged))]
	[HarmonyPrefix]
	private static bool GasDisplayOnDeviceListChangedPrefix(GasDisplay __instance) =>
		!IsRegistered(__instance);

	[HarmonyPatch(typeof(GasDisplay), nameof(GasDisplay.SetFlag))]
	[HarmonyPrefix]
	private static bool GasDisplaySetFlagPrefix(GasDisplay __instance) =>
		!IsRegistered(__instance);

	[HarmonyPatch(typeof(GasDisplay), nameof(GasDisplay.ButtonToggleMode))]
	[HarmonyPrefix]
	private static bool GasDisplayButtonToggleModePrefix(GasDisplay __instance) =>
		!IsRegistered(__instance);

	private static bool ReturnFalseIfRegistered(Motherboard board, ref bool result) {
		if (IsRegistered(board)) {
			result = false;
			return false;
		}
		return true;
	}

	[HarmonyPatch(typeof(GasDisplay), nameof(GasDisplay.CanDeviceLink))]
	[HarmonyPrefix]
	private static bool GasDisplayCanDeviceLinkPrefix(GasDisplay __instance, ref bool __result) =>
		ReturnFalseIfRegistered(__instance, ref __result);

	[HarmonyPatch(typeof(Circuitboard), nameof(Circuitboard.DeviceListChangeTask))]
	[HarmonyPrefix]
	private static bool CircuitboardDeviceListChangeTaskPrefix(Circuitboard __instance, ref UniTask __result) {
		if (IsRegistered(__instance)) {
			__result = UniTask.CompletedTask;
			return false;
		}
		return true;
	}

	[HarmonyPatch(typeof(Circuitboard), nameof(Circuitboard.SetMode))]
	[HarmonyPrefix]
	private static bool CircuitboardSetModePrefix(Circuitboard __instance, ref bool isNormal) {
		if (ShouldBlockConfigMode(__instance)) {
			// Force normal (live) mode rather than returning false, so vanilla still hides
			// cloned Screens[1] ("GAS DISPLAY SETUP") on insert, load, or screwdriver toggle.
			isNormal = true;
			HideExtraScreens(__instance);
		}
		return true;
	}

	[HarmonyPatch(typeof(Circuitboard), nameof(Circuitboard.IsEnslaveable))]
	[HarmonyPrefix]
	private static bool CircuitboardIsEnslaveablePrefix(Circuitboard __instance, Console console, ref bool __result) {
		if (IsRegistered(__instance)
			|| (console != null && IsRegistered(console.CurrentMotherboard))) {
			__result = false;
			return false;
		}
		return true;
	}

	[HarmonyPatch(typeof(Motherboard), nameof(Motherboard.IsOperable), MethodType.Getter)]
	[HarmonyPrefix]
	private static bool MotherboardIsOperablePrefix(Motherboard __instance, ref bool __result) {
		if (IsRegistered(__instance)) {
			__result = true;
			return false;
		}
		return true;
	}

	[HarmonyPatch(typeof(Motherboard), nameof(Motherboard.IsError), MethodType.Getter)]
	[HarmonyPrefix]
	private static bool MotherboardIsErrorPrefix(Motherboard __instance, ref bool __result) =>
		ReturnFalseIfRegistered(__instance, ref __result);

	[HarmonyPatch(typeof(GasDisplay), nameof(GasDisplay.IsError), MethodType.Getter)]
	[HarmonyPrefix]
	private static bool GasDisplayIsErrorPrefix(GasDisplay __instance, ref bool __result) =>
		ReturnFalseIfRegistered(__instance, ref __result);

	[HarmonyPatch(typeof(Motherboard), nameof(Motherboard.OnInsertedToComputer))]
	[HarmonyPostfix]
	private static void OnInsertedToComputerPostfix(Motherboard __instance, IComputer computer) {
		if (computer != null && IsRegistered(__instance)) {
			if (ShouldBlockConfigMode(__instance)) {
				HideExtraScreens(__instance);
			}
			computer.CheckStatus();
		}
	}

	[HarmonyPatch(typeof(Motherboard), nameof(Motherboard.OnFinishedLoad))]
	[HarmonyPostfix]
	private static void OnFinishedLoadPostfix(Motherboard __instance) {
		if (__instance?.ParentComputer != null && IsRegistered(__instance)) {
			if (ShouldBlockConfigMode(__instance)) {
				HideExtraScreens(__instance);
			}
			__instance.ParentComputer.CheckStatus();
		}
	}

	private static void HideExtraScreens(Motherboard board) {
		if (board?.Screens == null) {
			return;
		}
		for (int i = 1; i < board.Screens.Count; i++) {
			if (board.Screens[i] != null && board.Screens[i].activeSelf) {
				board.Screens[i].SetActive(false);
			}
		}
	}
}

// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Concurrent;
using System.Reflection;
using Assets.Scripts.Objects.Electrical;
using Assets.Scripts.Objects.Items;
using Assets.Scripts.Objects.Motherboards;
using Cysharp.Threading.Tasks;
using HarmonyLib;
using Console = Assets.Scripts.Objects.Electrical.Console;

namespace Stationeers.PrefabKit;

/// <summary>
/// Thread-safe registry and lazily applied Harmony patches for custom standalone console circuitboards
/// cloned from vanilla <c>CircuitboardGasDisplay</c>. Suppresses cloned <see cref="GasDisplay"/> polling,
/// linking, enslaving, and error-light checks without installing patches in mods that never register a board.
/// </summary>
public static class StandaloneCircuitboardHelper {
	private static readonly ConcurrentDictionary<string, bool> Registered = new(StringComparer.Ordinal);
	private static readonly object PatchGate = new();
	private static volatile Harmony _harmony;

	/// <summary>
	/// Registers a cloned <c>CircuitboardGasDisplay</c> prefab name as a standalone circuitboard and
	/// ensures the suppression Harmony patches are installed once for this mod assembly.
	/// Set <paramref name="blockConfigMode"/> to <c>true</c> for boards with no configuration screen.
	/// </summary>
	public static void Register(string prefabName, bool blockConfigMode = false) {
		if (string.IsNullOrEmpty(prefabName)) {
			return;
		}
		lock (PatchGate) {
			Registered[prefabName] = blockConfigMode;
			EnsurePatchedLocked();
		}
	}

	/// <summary>
	/// Thread-safe check returning <c>true</c> if <paramref name="board"/> is a registered standalone board.
	/// </summary>
	public static bool IsRegistered(Motherboard board) =>
		!ReferenceEquals(board, null)
		&& !string.IsNullOrEmpty(board.PrefabName)
		&& Registered.ContainsKey(board.PrefabName);

	/// <summary>
	/// Unpatches the lazily installed standalone-board Harmony hooks and clears the registry on plugin unload.
	/// </summary>
	public static void Shutdown() {
		lock (PatchGate) {
			if (_harmony != null) {
				try {
					_harmony.UnpatchSelf();
				} catch {
					// Ignore teardown errors if Harmony already unpatched during shutdown.
				}
				_harmony = null;
			}
			Registered.Clear();
		}
	}

	/// <summary>Installs standalone circuitboard suppression patches once while holding <see cref="PatchGate"/>.</summary>
	private static void EnsurePatchedLocked() {
		if (_harmony != null) {
			return;
		}
		string id = $"Stationeers.PrefabKit.StandaloneBoard.{typeof(StandaloneCircuitboardHelper).Assembly.GetName().Name}";
		Harmony harmony = new(id);
		try {
			ApplyGasDisplayPatches(harmony);
			ApplyCircuitboardAndMotherboardPatches(harmony);
		} catch {
			harmony.UnpatchSelf();
			throw;
		}
		_harmony = harmony;
	}

	private static void ApplyGasDisplayPatches(Harmony harmony) {
		PatchMethod(harmony, typeof(GasDisplay), nameof(GasDisplay.OnThreadUpdate), nameof(GasDisplayOnThreadUpdatePrefix));
		PatchMethod(harmony, typeof(GasDisplay), nameof(GasDisplay.UpdateEachFrame), nameof(GasDisplayUpdateEachFramePrefix));
		PatchMethod(harmony, typeof(GasDisplay), nameof(GasDisplay.OnDeviceListChanged), nameof(GasDisplayOnDeviceListChangedPrefix));
		PatchMethod(harmony, typeof(GasDisplay), nameof(GasDisplay.SetFlag), nameof(GasDisplaySetFlagPrefix));
		PatchMethod(harmony, typeof(GasDisplay), nameof(GasDisplay.ButtonToggleMode), nameof(GasDisplayButtonToggleModePrefix));
		PatchMethod(harmony, typeof(GasDisplay), nameof(GasDisplay.CanDeviceLink), nameof(GasDisplayCanDeviceLinkPrefix));
		PatchGetter(harmony, typeof(GasDisplay), nameof(GasDisplay.IsError), nameof(GasDisplayIsErrorPrefix));
	}

	private static void ApplyCircuitboardAndMotherboardPatches(Harmony harmony) {
		PatchMethod(harmony, typeof(Circuitboard), nameof(Circuitboard.DeviceListChangeTask), nameof(CircuitboardDeviceListChangeTaskPrefix));
		PatchMethod(harmony, typeof(Circuitboard), nameof(Circuitboard.SetMode), nameof(CircuitboardSetModePrefix));
		PatchMethod(harmony, typeof(Circuitboard), nameof(Circuitboard.IsEnslaveable), nameof(CircuitboardIsEnslaveablePrefix));
		PatchGetter(harmony, typeof(Motherboard), nameof(Motherboard.IsOperable), nameof(MotherboardIsOperablePrefix));
		PatchGetter(harmony, typeof(Motherboard), nameof(Motherboard.IsError), nameof(MotherboardIsErrorPrefix));
		PatchMethod(harmony, typeof(Motherboard), nameof(Motherboard.OnInsertedToComputer), nameof(OnInsertedToComputerPostfix), isPrefix: false);
		PatchMethod(harmony, typeof(Motherboard), nameof(Motherboard.OnFinishedLoad), nameof(OnFinishedLoadPostfix), isPrefix: false);
	}

	private static void PatchMethod(Harmony harmony, Type targetType, string methodName, string patchName, bool isPrefix = true) {
		MethodInfo target = AccessTools.Method(targetType, methodName);
		ApplySinglePatch(harmony, target, patchName, isPrefix);
	}

	private static void PatchGetter(Harmony harmony, Type targetType, string propertyName, string patchName) {
		MethodInfo target = AccessTools.PropertyGetter(targetType, propertyName);
		ApplySinglePatch(harmony, target, patchName, isPrefix: true);
	}

	private static void ApplySinglePatch(Harmony harmony, MethodInfo target, string patchName, bool isPrefix) {
		MethodInfo patch = AccessTools.Method(typeof(StandaloneCircuitboardHelper), patchName);
		if (target == null || patch == null) {
			return;
		}
		HarmonyMethod hm = new(patch);
		if (isPrefix) {
			harmony.Patch(target, prefix: hm);
		} else {
			harmony.Patch(target, postfix: hm);
		}
	}

	private static bool ShouldBlockConfigMode(Motherboard board) =>
		!ReferenceEquals(board, null)
		&& !string.IsNullOrEmpty(board.PrefabName)
		&& Registered.TryGetValue(board.PrefabName, out bool blockConfig)
		&& blockConfig;

	private static bool GasDisplayOnThreadUpdatePrefix(GasDisplay __instance) =>
		!IsRegistered(__instance);

	private static bool GasDisplayUpdateEachFramePrefix(GasDisplay __instance) =>
		!IsRegistered(__instance);

	private static bool GasDisplayOnDeviceListChangedPrefix(GasDisplay __instance) =>
		!IsRegistered(__instance);

	private static bool GasDisplaySetFlagPrefix(GasDisplay __instance) =>
		!IsRegistered(__instance);

	private static bool GasDisplayButtonToggleModePrefix(GasDisplay __instance) =>
		!IsRegistered(__instance);

	private static bool ReturnFalseIfRegistered(Motherboard board, ref bool result) {
		if (IsRegistered(board)) {
			result = false;
			return false;
		}
		return true;
	}

	private static bool GasDisplayCanDeviceLinkPrefix(GasDisplay __instance, ref bool __result) =>
		ReturnFalseIfRegistered(__instance, ref __result);

	private static bool CircuitboardDeviceListChangeTaskPrefix(Circuitboard __instance, ref UniTask __result) {
		if (IsRegistered(__instance)) {
			__result = UniTask.CompletedTask;
			return false;
		}
		return true;
	}

	private static bool CircuitboardSetModePrefix(Circuitboard __instance, ref bool isNormal) {
		if (ShouldBlockConfigMode(__instance)) {
			// Force normal (live) mode rather than returning false, so vanilla still hides
			// cloned Screens[1] ("GAS DISPLAY SETUP") on insert, load, or screwdriver toggle.
			isNormal = true;
			HideExtraScreens(__instance);
		}
		return true;
	}

	private static bool CircuitboardIsEnslaveablePrefix(Circuitboard __instance, Console console, ref bool __result) {
		if (IsRegistered(__instance)
			|| (console != null && IsRegistered(console.CurrentMotherboard))) {
			__result = false;
			return false;
		}
		return true;
	}

	private static bool MotherboardIsOperablePrefix(Motherboard __instance, ref bool __result) {
		if (IsRegistered(__instance)) {
			__result = true;
			return false;
		}
		return true;
	}

	private static bool MotherboardIsErrorPrefix(Motherboard __instance, ref bool __result) =>
		ReturnFalseIfRegistered(__instance, ref __result);

	private static bool GasDisplayIsErrorPrefix(GasDisplay __instance, ref bool __result) =>
		ReturnFalseIfRegistered(__instance, ref __result);

	private static void OnInsertedToComputerPostfix(Motherboard __instance, IComputer computer) {
		if (computer != null && IsRegistered(__instance)) {
			if (ShouldBlockConfigMode(__instance)) {
				HideExtraScreens(__instance);
			}
			computer.CheckStatus();
		}
	}

	private static void OnFinishedLoadPostfix(Motherboard __instance) {
		if (__instance != null && __instance.ParentComputer != null && IsRegistered(__instance)) {
			if (ShouldBlockConfigMode(__instance)) {
				HideExtraScreens(__instance);
			}
			__instance.ParentComputer.CheckStatus();
		}
	}

	private static void HideExtraScreens(Motherboard board) {
		if (board == null || board.Screens == null) {
			return;
		}
		for (int i = 1; i < board.Screens.Count; i++) {
			if (board.Screens[i] != null && board.Screens[i].activeSelf) {
				board.Screens[i].SetActive(false);
			}
		}
	}
}

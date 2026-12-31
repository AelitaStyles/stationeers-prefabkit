// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using Assets.Scripts;
using HarmonyLib;

namespace Stationeers.PrefabKit;

/// <summary>
/// Reapplies all cached <see cref="PrefabLocalization"/> entries automatically whenever
/// Stationeers reloads XML language files.
/// </summary>
[HarmonyPatch(typeof(Localization), nameof(Localization.LoadLanguageFilesFromXml))]
internal static class PrefabLocalizationReloadPatch {
	[HarmonyPostfix]
	private static void Postfix() {
		PrefabLocalization.ReapplyAll();
	}
}

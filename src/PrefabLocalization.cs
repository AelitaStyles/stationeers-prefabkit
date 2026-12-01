// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using Assets.Scripts;
using UnityEngine;

namespace Stationeers.PrefabKit;

/// <summary>
/// Registers custom thing display names, descriptions, and slot labels in both active and fallback
/// Stationeers <see cref="Localization"/> tables.
/// </summary>
public static class PrefabLocalization {
	/// <summary>
	/// Registers a localised display name and description for <paramref name="prefabHash"/>.
	/// </summary>
	public static void RegisterThing(int prefabHash, string displayName, string description = null) {
		Localization.LocalizationThingDat entry = new() {
			PrefabName = displayName,
			Description = description ?? string.Empty
		};

		if (Localization.ThingLocalized != null) {
			Localization.ThingLocalized[prefabHash] = entry;
		}
		if (Localization.FallbackThingsLocalized != null) {
			Localization.FallbackThingsLocalized[prefabHash] = entry;
		}
	}

	/// <summary>
	/// Registers a localised slot label for <paramref name="slotKey"/>.
	/// </summary>
	public static void RegisterSlot(string slotKey, string displayName) {
		if (string.IsNullOrEmpty(slotKey)) return;
		int hash = Animator.StringToHash(slotKey);

		if (Localization.SlotsName != null) {
			Localization.SlotsName[hash] = displayName;
		}
		if (Localization.FallbackSlotsName != null) {
			Localization.FallbackSlotsName[hash] = displayName;
		}
	}
}

// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System.Collections.Generic;
using Assets.Scripts;
using UnityEngine;

namespace Stationeers.PrefabKit;

/// <summary>
/// Registers custom thing display names, descriptions, and slot labels in both active and fallback
/// Stationeers <see cref="Localization"/> tables, caching entries so they are automatically reapplied
/// whenever Stationeers reloads XML language files.
/// </summary>
public static class PrefabLocalization {
	private static readonly Dictionary<int, Localization.LocalizationThingDat> RegisteredThings = new();
	private static readonly Dictionary<int, string> RegisteredSlots = new();

	/// <summary>
	/// Registers a localised display name and description for <paramref name="prefabHash"/> and
	/// caches it for automatic reapplication on language reloads.
	/// </summary>
	public static void RegisterThing(int prefabHash, string displayName, string description = null) {
		Localization.LocalizationThingDat entry = new() {
			PrefabName = displayName ?? string.Empty,
			Description = description ?? string.Empty
		};

		RegisteredThings[prefabHash] = entry;
		ApplyThing(prefabHash, entry);
	}

	/// <summary>
	/// Renames an existing vanilla or modded thing while preserving its localised description,
	/// caching the override so it survives language reloads.
	/// </summary>
	public static void RenameThing(int prefabHash, string newDisplayName) {
		string description = GetExistingDescription(prefabHash);
		RegisterThing(prefabHash, newDisplayName, description);
	}

	/// <summary>
	/// Returns the currently registered description for <paramref name="prefabHash"/> from the active
	/// or fallback localisation tables, or an empty string if none exists.
	/// </summary>
	public static string GetExistingDescription(int prefabHash) {
		if (Localization.ThingLocalized != null
			&& Localization.ThingLocalized.TryGetValue(prefabHash, out Localization.LocalizationThingDat active)
			&& !string.IsNullOrEmpty(active?.Description)) {
			return active.Description;
		}
		if (Localization.FallbackThingsLocalized != null
			&& Localization.FallbackThingsLocalized.TryGetValue(prefabHash, out Localization.LocalizationThingDat fallback)
			&& !string.IsNullOrEmpty(fallback?.Description)) {
			return fallback.Description;
		}
		return string.Empty;
	}

	/// <summary>
	/// Registers a localised display name and description for <paramref name="prefabHash"/> if no entry
	/// has already been registered for it, preventing implicit fallbacks from overwriting explicit descriptions.
	/// </summary>
	public static void EnsureThingRegistered(int prefabHash, string displayName, string description = null) {
		if (string.IsNullOrEmpty(displayName) || RegisteredThings.ContainsKey(prefabHash)) return;
		RegisterThing(prefabHash, displayName, description);
	}

	/// <summary>
	/// Registers a localised slot label for <paramref name="slotKey"/> and caches it for automatic
	/// reapplication on language reloads.
	/// </summary>
	public static void RegisterSlot(string slotKey, string displayName) {
		if (string.IsNullOrEmpty(slotKey)) return;
		int hash = Animator.StringToHash(slotKey);
		string safeName = displayName ?? string.Empty;

		RegisteredSlots[hash] = safeName;
		ApplySlot(hash, safeName);
	}

	/// <summary>
	/// Reapplies all cached thing and slot localisation entries into Stationeers' active and
	/// fallback <see cref="Localization"/> tables.
	/// </summary>
	public static void ReapplyAll() {
		foreach (KeyValuePair<int, Localization.LocalizationThingDat> kvp in RegisteredThings) {
			ApplyThing(kvp.Key, kvp.Value);
		}
		foreach (KeyValuePair<int, string> kvp in RegisteredSlots) {
			ApplySlot(kvp.Key, kvp.Value);
		}
	}

	/// <summary>
	/// Clears the cached localisation registrations (typically on plugin shutdown).
	/// </summary>
	public static void Reset() {
		RegisteredThings.Clear();
		RegisteredSlots.Clear();
	}

	/// <summary>Writes a thing localisation entry to both active and fallback tables.</summary>
	private static void ApplyThing(int prefabHash, Localization.LocalizationThingDat entry) {
		if (Localization.ThingLocalized != null) {
			Localization.ThingLocalized[prefabHash] = entry;
		}
		if (Localization.FallbackThingsLocalized != null) {
			Localization.FallbackThingsLocalized[prefabHash] = entry;
		}
	}

	/// <summary>Writes a slot localisation label to both active and fallback tables.</summary>
	private static void ApplySlot(int slotHash, string displayName) {
		if (Localization.SlotsName != null) {
			Localization.SlotsName[slotHash] = displayName;
		}
		if (Localization.FallbackSlotsName != null) {
			Localization.FallbackSlotsName[slotHash] = displayName;
		}
	}
}

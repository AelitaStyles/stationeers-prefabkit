// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.Reflection;
using Assets.Scripts.Objects;
using Assets.Scripts.UI;
using HarmonyLib;

namespace Stationeers.PrefabKit;

/// <summary>
/// Declarative registry for custom Stationpedia guide and lore pages.
/// Installs its <see cref="Stationpedia.Regenerate"/> Harmony postfix lazily on first registration
/// so mods that never register pages incur zero Harmony overhead.
/// </summary>
public static class PrefabStationpedia {
	private sealed class PageEntry {
		public string Key;
		public string Title;
		public Func<string> BodyFactory;
		public SPDAEntryType DisplayFilter;
		public bool ImportantPage;
		public int SortPriority;
	}

	private static readonly object PatchGate = new();
	private static readonly Dictionary<string, PageEntry> RegisteredPages = new(StringComparer.Ordinal);
	private static Harmony _harmony;

	/// <summary>
	/// Formats a Stationpedia <c>{THING:...}</c> link when <paramref name="prefabName"/> is registered,
	/// or falls back to <paramref name="fallbackLabel"/> (or <paramref name="prefabName"/>) when absent.
	/// </summary>
	public static string ThingLink(string prefabName, string fallbackLabel = null) {
		if (string.IsNullOrEmpty(prefabName)) {
			return fallbackLabel ?? string.Empty;
		}
		return Prefab.Find<Thing>(prefabName) != null
			? $"{{THING:{prefabName}}}"
			: (fallbackLabel ?? prefabName);
	}

	/// <summary>
	/// Registers a custom Stationpedia guide page and caches it for automatic reapplication on regenerate.
	/// </summary>
	public static void RegisterGuide(
		string key,
		string title,
		Func<string> bodyFactory,
		bool importantPage = true,
		int sortPriority = 10
	) => RegisterPage(key, title, bodyFactory, SPDAEntryType.Guides, importantPage, sortPriority);

	/// <summary>
	/// Registers a custom Stationpedia page with explicit filter and sort metadata.
	/// </summary>
	public static void RegisterPage(
		string key,
		string title,
		Func<string> bodyFactory,
		SPDAEntryType displayFilter,
		bool importantPage = false,
		int sortPriority = 10
	) {
		if (PrefabRegistryHelper.IsHeadless || string.IsNullOrEmpty(key) || string.IsNullOrEmpty(title) || bodyFactory == null) {
			return;
		}

		lock (PatchGate) {
			RegisteredPages[key] = new PageEntry {
				Key = key,
				Title = title,
				BodyFactory = bodyFactory,
				DisplayFilter = displayFilter,
				ImportantPage = importantPage,
				SortPriority = sortPriority
			};
			EnsurePatchedLocked();
		}
	}

	/// <summary>
	/// Reapplies all registered custom pages into Stationpedia. No-op on headless servers.
	/// </summary>
	public static void ReapplyAll() {
		if (PrefabRegistryHelper.IsHeadless) {
			return;
		}

		PageEntry[] snapshot;
		lock (PatchGate) {
			if (RegisteredPages.Count == 0) {
				return;
			}
			snapshot = new PageEntry[RegisteredPages.Count];
			RegisteredPages.Values.CopyTo(snapshot, 0);
		}

		for (int i = 0; i < snapshot.Length; i++) {
			PageEntry entry = snapshot[i];
			try {
				string body = entry.BodyFactory() ?? string.Empty;
				StationpediaPage page = new(entry.Key, entry.Title, body) {
					DisplayFilter = entry.DisplayFilter,
					ImportantPage = entry.ImportantPage,
					SortPriority = entry.SortPriority
				};
				page.ParsePage();
				Stationpedia.Register(page);
			} catch {
				// Keep other Stationpedia pages loading even if one page factory fails.
			}
		}
	}

	/// <summary>
	/// Unpatches the lazily installed Stationpedia hook and clears all cached page registrations.
	/// </summary>
	public static void Reset() {
		lock (PatchGate) {
			if (_harmony != null) {
				try {
					_harmony.UnpatchSelf();
				} catch {
					// Ignore teardown errors if Harmony already unpatched.
				}
				_harmony = null;
			}
			RegisteredPages.Clear();
		}
	}

	private static void EnsurePatchedLocked() {
		if (_harmony != null) {
			return;
		}
		MethodInfo target = AccessTools.Method(typeof(Stationpedia), nameof(Stationpedia.Regenerate));
		MethodInfo postfix = AccessTools.Method(typeof(PrefabStationpedia), nameof(OnRegeneratePostfix));
		if (target == null || postfix == null) {
			return;
		}
		string id = $"Stationeers.PrefabKit.Stationpedia.{typeof(PrefabStationpedia).Assembly.GetName().Name}";
		Harmony harmony = new(id);
		harmony.Patch(target, postfix: new HarmonyMethod(postfix));
		_harmony = harmony;
	}

	private static void OnRegeneratePostfix() => ReapplyAll();
}

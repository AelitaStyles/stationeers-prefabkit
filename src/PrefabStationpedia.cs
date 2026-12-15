// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using Assets.Scripts.UI;
using HarmonyLib;

namespace Stationeers.PrefabKit;

/// <summary>
/// Declarative registry for custom Stationpedia guide and lore pages.
/// Registered pages are cached and automatically reapplied whenever <see cref="Stationpedia.Regenerate"/> runs.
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

	private static readonly Dictionary<string, PageEntry> RegisteredPages = new(StringComparer.Ordinal);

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
	/// Registers a custom Stationpedia lore page and caches it for automatic reapplication on regenerate.
	/// </summary>
	public static void RegisterLore(
		string key,
		string title,
		Func<string> bodyFactory,
		bool importantPage = false,
		int sortPriority = 10
	) => RegisterPage(key, title, bodyFactory, SPDAEntryType.Lore, importantPage, sortPriority);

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
		if (string.IsNullOrEmpty(key) || string.IsNullOrEmpty(title) || bodyFactory == null) {
			return;
		}

		RegisteredPages[key] = new PageEntry {
			Key = key,
			Title = title,
			BodyFactory = bodyFactory,
			DisplayFilter = displayFilter,
			ImportantPage = importantPage,
			SortPriority = sortPriority
		};
	}

	/// <summary>
	/// Reapplies all registered custom pages into Stationpedia. No-op on headless servers.
	/// </summary>
	public static void ReapplyAll() {
		if (PrefabRegistryHelper.IsHeadless || RegisteredPages.Count == 0) {
			return;
		}

		foreach (PageEntry entry in RegisteredPages.Values) {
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
	/// Clears all cached Stationpedia page registrations (typically on plugin shutdown).
	/// </summary>
	public static void Reset() {
		RegisteredPages.Clear();
	}

	[HarmonyPatch(typeof(Stationpedia), nameof(Stationpedia.Regenerate))]
	private static class StationpediaRegeneratePatch {
		[HarmonyPostfix]
		private static void Postfix() {
			ReapplyAll();
		}
	}
}

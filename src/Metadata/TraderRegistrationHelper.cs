// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using Assets.Scripts;
using Trading;

namespace Stationeers.PrefabKit;

/// <summary>
/// Idempotent builder, registration, and cross-mod merge helper for custom Stationeers
/// <see cref="TraderData"/> entries without XML boilerplate or <c>DataCollection.Get</c> traps.
/// </summary>
public static class TraderRegistrationHelper {
	/// <summary>Canonical <see cref="TraderData.Id"/> shared by mods contributing to the Unregistered Vessel smuggler.</summary>
	public const string SharedSmugglerTraderId = "CozyContrabandSmuggler";

	/// <summary>Returns the registered <see cref="TraderData"/> matching <paramref name="traderId"/>, or <c>null</c>.</summary>
	public static TraderData FindById(string traderId) {
		if (string.IsNullOrEmpty(traderId) || TraderData.AllTraderData == null) {
			return null;
		}
		for (int i = 0; i < TraderData.AllTraderData.Count; i++) {
			TraderData existing = TraderData.AllTraderData[i];
			if (existing != null && string.Equals(existing.Id, traderId, StringComparison.Ordinal)) {
				return existing;
			}
		}
		return null;
	}

	/// <summary>Returns <c>true</c> if a <see cref="TraderData"/> with <paramref name="traderId"/> is already registered.</summary>
	public static bool IsRegistered(string traderId) => FindById(traderId) != null;

	/// <summary>Builds a <see cref="SellData"/> entry for a single item prefab with credit price, stock range, and appearance chance.</summary>
	public static SellData CreateSell(
		string prefabName,
		float value,
		int minStock,
		int maxStockExclusive,
		float chance = 1f
	) => new() {
		Value = value,
		Stock = new StockData {
			Value = minStock,
			Min = minStock,
			Max = maxStockExclusive
		},
		ChanceData = new ChanceData { Value = chance },
		SellingItem = new SellItem { PrefabName = prefabName }
	};

	/// <summary>
	/// Registers a custom <see cref="TraderData"/> into <see cref="TraderData.AllTraderData"/> if not
	/// already present, silently skipping any vanilla <paramref name="vanillaBuyIds"/> not loaded in
	/// <see cref="DataCollection"/>.
	/// </summary>
	public static bool EnsureRegistered(
		string traderId,
		IReadOnlyList<string> slotTypes,
		IReadOnlyList<string> names,
		IReadOnlyList<SellData> sells,
		IReadOnlyList<string> vanillaBuyIds = null,
		ShuttleVariant shuttleVariant = ShuttleVariant.None,
		Action<string> logInfo = null,
		Action<string> logError = null
	) {
		try {
			if (string.IsNullOrWhiteSpace(traderId) || IsRegistered(traderId)) {
				return false;
			}

			TraderData trader = new() {
				Id = traderId,
				ShuttleVariant = shuttleVariant
			};

			MergeSlotTypes(trader, slotTypes);
			MergeNames(trader, names);
			MergeSells(trader, sells);
			MergeVanillaBuys(trader, vanillaBuyIds);

			trader.Initialize(null);
			trader.Validate();
			logInfo?.Invoke($"Registered custom trader '{traderId}'.");
			return true;
		} catch (Exception ex) {
			logError?.Invoke($"Failed to register custom trader '{traderId}': {ex}");
			return false;
		}
	}

	/// <summary>
	/// Registers <paramref name="traderId"/> if absent, or merges any non-duplicate sells, buys,
	/// slot types, and names into the existing <see cref="TraderData"/> regardless of mod load order.
	/// </summary>
	public static bool EnsureRegisteredOrMerge(
		string traderId,
		IReadOnlyList<string> slotTypes,
		IReadOnlyList<string> names,
		IReadOnlyList<SellData> sells,
		IReadOnlyList<string> vanillaBuyIds = null,
		ShuttleVariant shuttleVariant = ShuttleVariant.None,
		Action<string> logInfo = null,
		Action<string> logError = null
	) {
		try {
			if (string.IsNullOrWhiteSpace(traderId)) {
				return false;
			}

			TraderData existing = FindById(traderId);
			if (existing == null) {
				return EnsureRegistered(traderId, slotTypes, names, sells, vanillaBuyIds, shuttleVariant, logInfo, logError);
			}

			bool changed = MergeSlotTypes(existing, slotTypes);
			changed |= MergeNames(existing, names);
			changed |= MergeSells(existing, sells, initializeAdded: true);
			changed |= MergeVanillaBuys(existing, vanillaBuyIds, initializeAdded: true);
			ReinitializeUnresolvedSells(existing);
			if (changed) {
				existing.Validate();
				logInfo?.Invoke($"Merged items into trader '{traderId}'.");
			}
			return changed;
		} catch (Exception ex) {
			logError?.Invoke($"Failed to merge custom trader '{traderId}': {ex}");
			return false;
		}
	}

	private static bool MergeSlotTypes(TraderData trader, IReadOnlyList<string> slotTypes) {
		if (slotTypes == null) return false;
		bool changed = false;
		for (int i = 0; i < slotTypes.Count; i++) {
			string slotId = slotTypes[i];
			if (!string.IsNullOrWhiteSpace(slotId) && !HasSlotType(trader, slotId)) {
				trader.SlotTypes.Add(new SlotIdReference { SlotId = slotId });
				changed = true;
			}
		}
		return changed;
	}

	private static bool HasSlotType(TraderData trader, string slotId) {
		for (int i = 0; i < trader.SlotTypes.Count; i++) {
			if (string.Equals(trader.SlotTypes[i]?.SlotId, slotId, StringComparison.Ordinal)) {
				return true;
			}
		}
		return false;
	}

	private static bool MergeNames(TraderData trader, IReadOnlyList<string> names) {
		if (names == null) return false;
		bool changed = false;
		for (int i = 0; i < names.Count; i++) {
			string name = names[i];
			if (!string.IsNullOrWhiteSpace(name) && !HasName(trader, name)) {
				trader.Names.Add(new LocalizedStringReference(name));
				changed = true;
			}
		}
		return changed;
	}

	private static bool HasName(TraderData trader, string name) {
		for (int i = 0; i < trader.Names.Count; i++) {
			if (string.Equals(trader.Names[i]?.Key, name, StringComparison.Ordinal)) {
				return true;
			}
		}
		return false;
	}

	private static bool MergeSells(TraderData trader, IReadOnlyList<SellData> sells, bool initializeAdded = false) {
		if (sells == null) return false;
		bool changed = false;
		for (int i = 0; i < sells.Count; i++) {
			SellData sell = sells[i];
			string prefab = sell?.SellingItem?.PrefabName;
			if (sell != null && !string.IsNullOrWhiteSpace(prefab) && !HasSellPrefab(trader, prefab)) {
				if (initializeAdded) {
					sell.Initialize(null);
				}
				trader.SellData.Add(sell);
				changed = true;
			}
		}
		return changed;
	}

	private static void ReinitializeUnresolvedSells(TraderData trader) {
		for (int i = 0; i < trader.SellData.Count; i++) {
			SellData sell = trader.SellData[i];
			if (sell?.SellingItem != null && !sell.SellingItem.IsValid()) {
				sell.Initialize(null);
			}
		}
	}

	private static bool HasSellPrefab(TraderData trader, string prefabName) {
		for (int i = 0; i < trader.SellData.Count; i++) {
			if (string.Equals(trader.SellData[i]?.SellingItem?.PrefabName, prefabName, StringComparison.Ordinal)) {
				return true;
			}
		}
		return false;
	}

	private static bool MergeVanillaBuys(TraderData trader, IReadOnlyList<string> buyIds, bool initializeAdded = false) {
		if (buyIds == null) return false;
		bool changed = false;
		for (int i = 0; i < buyIds.Count; i++) {
			string id = buyIds[i];
			if (!string.IsNullOrWhiteSpace(id)
				&& !HasBuyId(trader, id)
				&& DataCollection.TryGet<BuyData>(id, out _)) {
				BuyData buy = new() { Id = id };
				if (initializeAdded) {
					buy.Initialize(null);
				}
				trader.BuyData.Add(buy);
				changed = true;
			}
		}
		return changed;
	}

	private static bool HasBuyId(TraderData trader, string id) {
		for (int i = 0; i < trader.BuyData.Count; i++) {
			if (string.Equals(trader.BuyData[i]?.Id, id, StringComparison.Ordinal)) {
				return true;
			}
		}
		return false;
	}
}

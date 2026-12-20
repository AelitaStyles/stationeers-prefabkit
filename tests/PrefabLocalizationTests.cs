// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System.Collections.Generic;
using Assets.Scripts;
using UnityEngine;
using Xunit;

namespace Stationeers.PrefabKit.Tests;

public sealed class PrefabLocalizationTests {
	private static void ResetTables(
		bool withActiveThings = true,
		bool withFallbackThings = true,
		bool withActiveSlots = true,
		bool withFallbackSlots = true
	) {
		Localization.ThingLocalized = withActiveThings ? new Dictionary<int, Localization.LocalizationThingDat>() : null;
		Localization.FallbackThingsLocalized = withFallbackThings ? new Dictionary<int, Localization.LocalizationThingDat>() : null;
		Localization.SlotsName = withActiveSlots ? new Dictionary<int, string>() : null;
		Localization.FallbackSlotsName = withFallbackSlots ? new Dictionary<int, string>() : null;
	}

	[Fact]
	public void RegisterThing_PopulatesActiveAndFallbackTables() {
		ResetTables();

		PrefabLocalization.RegisterThing(42, "Sprayer Mk II", "Dual-bay paint sprayer.");

		Assert.True(Localization.ThingLocalized.TryGetValue(42, out Localization.LocalizationThingDat active));
		Assert.True(Localization.FallbackThingsLocalized.TryGetValue(42, out Localization.LocalizationThingDat fallback));
		Assert.Equal("Sprayer Mk II", active.PrefabName);
		Assert.Equal("Dual-bay paint sprayer.", active.Description);
		Assert.Equal("Sprayer Mk II", fallback.PrefabName);
		Assert.Equal("Dual-bay paint sprayer.", fallback.Description);
	}

	[Fact]
	public void RegisterThing_NullDescription_DefaultsToEmptyString() {
		ResetTables();

		PrefabLocalization.RegisterThing(99, "Sign");

		Assert.Equal(string.Empty, Localization.ThingLocalized[99].Description);
		Assert.Equal(string.Empty, Localization.FallbackThingsLocalized[99].Description);
	}

	[Fact]
	public void RegisterThing_HandlesNullTablesGracefully() {
		ResetTables(withActiveThings: false, withFallbackThings: false);

		PrefabLocalization.RegisterThing(7, "Orphan", "No tables loaded");

		Assert.Null(Localization.ThingLocalized);
		Assert.Null(Localization.FallbackThingsLocalized);
	}

	[Fact]
	public void RegisterThing_OverwritesExistingEntry() {
		ResetTables();

		PrefabLocalization.RegisterThing(10, "Old Name", "Old");
		PrefabLocalization.RegisterThing(10, "New Name", "New");

		Assert.Equal("New Name", Localization.ThingLocalized[10].PrefabName);
		Assert.Equal("New", Localization.ThingLocalized[10].Description);
	}

	[Fact]
	public void RegisterSlot_HashesKeyAndPopulatesBothTables() {
		ResetTables();
		const string key = "SecondaryPaint";
		int expectedHash = Animator.StringToHash(key);

		PrefabLocalization.RegisterSlot(key, "Secondary Can");

		Assert.Equal("Secondary Can", Localization.SlotsName[expectedHash]);
		Assert.Equal("Secondary Can", Localization.FallbackSlotsName[expectedHash]);
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	public void RegisterSlot_NullOrEmptyKey_DoesNothing(string key) {
		ResetTables();

		PrefabLocalization.RegisterSlot(key, "Ignored");

		Assert.Empty(Localization.SlotsName);
		Assert.Empty(Localization.FallbackSlotsName);
	}

	[Fact]
	public void RegisterSlot_HandlesNullTablesGracefully() {
		ResetTables(withActiveSlots: false, withFallbackSlots: false);

		PrefabLocalization.RegisterSlot("SlotA", "Bay A");

		Assert.Null(Localization.SlotsName);
		Assert.Null(Localization.FallbackSlotsName);
	}

	[Fact]
	public void EnsureThingRegistered_DoesNotOverwriteExplicitEntry_AndReapplyAllRestoresAfterReload() {
		PrefabLocalization.Reset();
		ResetTables();

		PrefabLocalization.RegisterThing(123, "MkII Card", "Explicit description.");
		PrefabLocalization.EnsureThingRegistered(123, "Fallback Name", "Should not overwrite.");

		Assert.Equal("MkII Card", Localization.ThingLocalized[123].PrefabName);
		Assert.Equal("Explicit description.", Localization.ThingLocalized[123].Description);

		// Simulate XML language reload wiping active tables.
		ResetTables();
		PrefabLocalization.ReapplyAll();

		Assert.Equal("MkII Card", Localization.ThingLocalized[123].PrefabName);
		Assert.Equal("Explicit description.", Localization.ThingLocalized[123].Description);

		PrefabLocalization.Reset();
	}

	[Fact]
	public void RegisterThingAndSlot_NullDisplayName_CoalescesToEmptyString() {
		PrefabLocalization.Reset();
		ResetTables();

		PrefabLocalization.RegisterThing(55, null, null);
		PrefabLocalization.RegisterSlot("SlotEmpty", null);

		Assert.Equal(string.Empty, Localization.ThingLocalized[55].PrefabName);
		Assert.Equal(string.Empty, Localization.SlotsName[Animator.StringToHash("SlotEmpty")]);

		PrefabLocalization.Reset();
	}
}

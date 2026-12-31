// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using Assets.Scripts.Objects;
using Assets.Scripts.Objects.Items;
using Assets.Scripts.Util;
using Reagents;
using UnityEngine;

namespace Stationeers.PrefabKit;

/// <summary>
/// Clones vanilla <c>CircuitboardGasDisplay</c> into a standalone custom circuitboard prefab
/// with a distinct PCB accent hue, attaches <typeparamref name="TBoard"/>, registers it with
/// <see cref="StandaloneCircuitboardHelper"/>, registers localisation, and injects its
/// Electronics Printer recipe.
/// </summary>
public sealed class CircuitboardPrefabRegistrar<TBoard> : CraftablePrefabRegistrarBase where TBoard : Component {
	private const string SourceBoardPrefabName = "CircuitboardGasDisplay";
	private readonly bool _blockConfigMode;

	/// <summary>Creates a standalone circuitboard prefab registrar.</summary>
	public CircuitboardPrefabRegistrar(
		string prefabName,
		string displayName,
		string description,
		float? pcbAccentHue = null,
		string thumbnailName = null,
		MachineTier tier = MachineTier.TierOne,
		Func<Recipe> recipeFactory = null,
		bool blockConfigMode = false,
		Action<string> logInfo = null,
		Action<string> logError = null
	) : base(
		prefabName,
		displayName,
		description,
		pcbAccentHue,
		thumbnailName,
		tier,
		recipeFactory ?? CreateDefaultRecipe,
		canRegisterRecipe: null,
		onBeforeInjectRecipe: null,
		logInfo,
		logError
	) {
		_blockConfigMode = blockConfigMode;
	}

	/// <summary>Overrides the fabricator recipe table targeted by this registrar (defaults to the Electronics Printer).</summary>
	public CircuitboardPrefabRegistrar<TBoard> WithRecipeTarget(Func<DynamicThingRecipeComparable> recipeTargetFactory) {
		SetRecipeTarget(recipeTargetFactory);
		return this;
	}

	/// <inheritdoc />
	protected override void OnBeforeRegister() =>
		StandaloneCircuitboardHelper.Register(PrefabName, _blockConfigMode);

	/// <inheritdoc />
	protected override DynamicThing CloneAndRegisterCore(out Sprite generatedThumbnail) =>
		PrefabCloneHelper.CloneAndRegister<Circuitboard>(
			sourceName: SourceBoardPrefabName,
			prefabName: PrefabName,
			prefabHash: PrefabHash,
			displayName: DisplayName,
			targetAccentHue: AccentHue,
			thumbnailName: ThumbnailName,
			generatedThumbnail: out generatedThumbnail,
			configure: static target => target.gameObject.AddComponent<TBoard>(),
			tier: Tier
		);

	private static Recipe CreateDefaultRecipe() => new() {
		Time = 5f,
		Energy = 500f,
		Gold = 2f,
		Copper = 2f,
		Silicon = 2f
	};
}

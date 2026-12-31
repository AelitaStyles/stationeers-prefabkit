// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using Assets.Scripts.Objects;
using Assets.Scripts.Util;
using Reagents;
using UnityEngine;

namespace Stationeers.PrefabKit;

/// <summary>
/// Clones a vanilla <see cref="DynamicThing"/> prefab, swaps <typeparamref name="TSource"/> for
/// <typeparamref name="TTarget"/>, registers localisation and thumbnails, and injects a fabricator recipe.
/// </summary>
public sealed class SwapPrefabRegistrar<TSource, TTarget> : CraftablePrefabRegistrarBase
	where TSource : DynamicThing
	where TTarget : DynamicThing {
	private readonly string _sourceName;
	private readonly Action<TTarget> _configure;

	/// <summary>Creates a component-swap craftable prefab registrar.</summary>
	public SwapPrefabRegistrar(
		string sourceName,
		string prefabName,
		string displayName,
		string description,
		float? accentHue = null,
		string thumbnailName = null,
		MachineTier tier = MachineTier.TierOne,
		Func<Recipe> recipeFactory = null,
		Func<bool> canRegisterRecipe = null,
		Action onBeforeInjectRecipe = null,
		Action<string> logInfo = null,
		Action<string> logError = null,
		Action<TTarget> configure = null
	) : base(
		prefabName,
		displayName,
		description,
		accentHue,
		thumbnailName,
		tier,
		recipeFactory,
		canRegisterRecipe,
		onBeforeInjectRecipe,
		logInfo,
		logError
	) {
		_sourceName = sourceName;
		_configure = configure;
	}

	/// <summary>Overrides the fabricator recipe table targeted by this registrar (defaults to the Electronics Printer).</summary>
	public SwapPrefabRegistrar<TSource, TTarget> WithRecipeTarget(Func<DynamicThingRecipeComparable> recipeTargetFactory) {
		SetRecipeTarget(recipeTargetFactory);
		return this;
	}

	/// <inheritdoc />
	protected override DynamicThing CloneAndRegisterCore(out Sprite generatedThumbnail) =>
		PrefabCloneHelper.CloneAndRegisterWithSwap<TSource, TTarget>(
			sourceName: _sourceName,
			prefabName: PrefabName,
			prefabHash: PrefabHash,
			displayName: DisplayName,
			targetAccentHue: AccentHue,
			thumbnailName: ThumbnailName,
			generatedThumbnail: out generatedThumbnail,
			configure: _configure,
			tier: Tier
		);
}

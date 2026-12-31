// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using Assets.Scripts.Objects;
using Assets.Scripts.Objects.Electrical;
using Assets.Scripts.Util;
using Reagents;
using UnityEngine;

namespace Stationeers.PrefabKit;

/// <summary>
/// Shared lifecycle, localisation, thumbnail sync, and fabricator recipe injection base class for
/// craftable <see cref="DynamicThing"/> prefab registrars.
/// </summary>
public abstract class CraftablePrefabRegistrarBase {
	private readonly string _displayName;
	private readonly string _description;
	private readonly float? _accentHue;
	private readonly string _thumbnailName;
	private readonly MachineTier _tier;
	private readonly Func<Recipe> _recipeFactory;
	private readonly Func<bool> _canRegisterRecipe;
	private readonly Action _onBeforeInjectRecipe;
	private readonly Action<string> _logInfo;
	private readonly Action<string> _logError;

	private Func<DynamicThingRecipeComparable> _recipeTargetFactory;
	private bool _prefabRegistered;
	private Sprite _generatedThumbnail;

	/// <summary>Prefab identifier registered in Stationeers' prefab table.</summary>
	public string PrefabName { get; }

	/// <summary>Stable hash of <see cref="PrefabName"/>.</summary>
	public int PrefabHash { get; }

	/// <summary>Display name registered for localisation and logging.</summary>
	protected string DisplayName => _displayName;

	/// <summary>Optional PCB accent hue override applied during client cloning.</summary>
	protected float? AccentHue => _accentHue;

	/// <summary>Optional rendered thumbnail sprite name.</summary>
	protected string ThumbnailName => _thumbnailName;

	/// <summary>Fabricator tier assigned to this prefab and its recipe.</summary>
	protected MachineTier Tier => _tier;

	/// <summary>Creates the shared registrar state.</summary>
	protected CraftablePrefabRegistrarBase(
		string prefabName,
		string displayName,
		string description,
		float? accentHue,
		string thumbnailName,
		MachineTier tier,
		Func<Recipe> recipeFactory,
		Func<bool> canRegisterRecipe,
		Action onBeforeInjectRecipe,
		Action<string> logInfo,
		Action<string> logError
	) {
		PrefabName = prefabName;
		PrefabHash = Animator.StringToHash(prefabName);
		_displayName = displayName;
		_description = description;
		_accentHue = accentHue;
		_thumbnailName = thumbnailName;
		_tier = tier;
		_recipeFactory = recipeFactory;
		_canRegisterRecipe = canRegisterRecipe;
		_onBeforeInjectRecipe = onBeforeInjectRecipe;
		_logInfo = logInfo;
		_logError = logError;
	}

	/// <summary>Overrides the fabricator recipe table targeted by this registrar (defaults to the Electronics Printer).</summary>
	protected void SetRecipeTarget(Func<DynamicThingRecipeComparable> recipeTargetFactory) =>
		_recipeTargetFactory = recipeTargetFactory;

	/// <summary>Hook invoked before prefab lookup/cloning (e.g. standalone circuitboard registration).</summary>
	protected virtual void OnBeforeRegister() { }

	/// <summary>Clones and registers the underlying prefab, returning it and its rendered thumbnail.</summary>
	protected abstract DynamicThing CloneAndRegisterCore(out Sprite generatedThumbnail);

	/// <summary>Registers the prefab, localisation, and optional fabricator recipe if not already present.</summary>
	public void Register() {
		try {
			OnBeforeRegister();
			RegisterLocalizations();
			if (_prefabRegistered) {
				return;
			}

			DynamicThing existing = Prefab.Find<DynamicThing>(PrefabName);
			if (existing != null) {
				_prefabRegistered = true;
				PrefabCloneHelper.EnsureInputPrefabsEntry(existing, _generatedThumbnail);
				RegisterRecipe();
				return;
			}

			DynamicThing cloned = CloneAndRegisterCore(out _generatedThumbnail);
			if (cloned == null) {
				return;
			}

			_prefabRegistered = true;
			RegisterRecipe();
			_logInfo?.Invoke($"Registered {_displayName} ({PrefabName}).");
		} catch (Exception ex) {
			_logError?.Invoke($"Failed to register {_displayName}: {ex}");
		}
	}

	/// <summary>Re-applies localisation, recipe injection, and thumbnail sync after XML data files reload.</summary>
	public void EnsureRecipesRegistered() {
		try {
			RegisterLocalizations();
			SyncThumbnail();
			RegisterRecipe();
		} catch (Exception ex) {
			_logError?.Invoke($"Failed to ensure {_displayName} recipe: {ex}");
		}
	}

	/// <summary>Syncs the generated thumbnail onto <c>InputPrefabs</c>.</summary>
	public void SyncThumbnail() {
		if (_generatedThumbnail != null) {
			PrefabCloneHelper.SyncThumbnail(PrefabHash, _generatedThumbnail);
		}
	}

	/// <summary>Clears cached registration and thumbnail state on <c>Prefab.Clear</c>.</summary>
	public void Reset() {
		_prefabRegistered = false;
		_generatedThumbnail = null;
	}

	private void RegisterLocalizations() =>
		PrefabLocalization.RegisterThing(PrefabHash, _displayName, _description);

	private void RegisterRecipe() {
		if (_recipeFactory == null || (_canRegisterRecipe != null && !_canRegisterRecipe())) {
			return;
		}
		DynamicThingRecipeComparable target = _recipeTargetFactory != null
			? _recipeTargetFactory()
			: ElectronicsPrinter.RecipeComparable;
		if (target == null) {
			return;
		}

		_onBeforeInjectRecipe?.Invoke();
		bool added = PrefabRecipeHelper.TryInjectRecipe(
			target,
			PrefabName,
			_recipeFactory(),
			_tier,
			refreshList: true
		);
		if (added) {
			_logInfo?.Invoke($"Registered {_tier} recipe for {PrefabName}.");
		}
	}
}

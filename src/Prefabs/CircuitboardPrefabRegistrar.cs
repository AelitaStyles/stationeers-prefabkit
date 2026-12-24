// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using Assets.Scripts.Objects;
using Assets.Scripts.Objects.Electrical;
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
public sealed class CircuitboardPrefabRegistrar<TBoard> where TBoard : Component {
	private const string SourceBoardPrefabName = "CircuitboardGasDisplay";

	private readonly string _displayName;
	private readonly string _description;
	private readonly float? _pcbAccentHue;
	private readonly string _thumbnailName;
	private readonly int _prefabHash;
	private readonly MachineTier _tier;
	private readonly Func<Recipe> _recipeFactory;
	private readonly bool _blockConfigMode;
	private readonly Action<string> _logInfo;
	private readonly Action<string> _logError;

	private bool _prefabRegistered;
	private Sprite _generatedThumbnail;

	/// <summary>Prefab identifier registered in Stationeers' prefab table.</summary>
	public string PrefabName { get; }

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
	) {
		PrefabName = prefabName;
		_displayName = displayName;
		_description = description;
		_pcbAccentHue = pcbAccentHue;
		_thumbnailName = thumbnailName;
		_prefabHash = Animator.StringToHash(prefabName);
		_tier = tier;
		_recipeFactory = recipeFactory ?? CreateDefaultRecipe;
		_blockConfigMode = blockConfigMode;
		_logInfo = logInfo;
		_logError = logError;
	}

	/// <summary>Registers the circuitboard prefab, standalone suppression, localisation, and Electronics Printer recipe.</summary>
	public void Register() {
		try {
			StandaloneCircuitboardHelper.Register(PrefabName, _blockConfigMode);
			RegisterLocalizations();
			if (_prefabRegistered) {
				return;
			}

			if (Prefab.Find<Circuitboard>(PrefabName) != null) {
				_prefabRegistered = true;
				RegisterRecipe();
				return;
			}

			Circuitboard cloned = PrefabCloneHelper.CloneAndRegister<Circuitboard>(
				sourceName: SourceBoardPrefabName,
				prefabName: PrefabName,
				prefabHash: _prefabHash,
				displayName: _displayName,
				targetAccentHue: _pcbAccentHue,
				thumbnailName: _thumbnailName,
				generatedThumbnail: out _generatedThumbnail,
				configure: static target => target.gameObject.AddComponent<TBoard>(),
				tier: _tier
			);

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

	/// <summary>Re-applies localisation, recipe registration, and thumbnail after XML data files reload.</summary>
	public void EnsureRecipesRegistered() {
		try {
			RegisterLocalizations();
			RegisterRecipe();
			if (_generatedThumbnail != null) {
				PrefabCloneHelper.SyncThumbnail(_prefabHash, _generatedThumbnail);
			}
		} catch (Exception ex) {
			_logError?.Invoke($"Failed to ensure {_displayName} recipe: {ex}");
		}
	}

	/// <summary>Clears cached registration state on <c>Prefab.Clear</c>.</summary>
	public void ResetPrefabs() {
		_prefabRegistered = false;
		_generatedThumbnail = null;
	}

	private void RegisterLocalizations() {
		PrefabLocalization.RegisterThing(_prefabHash, _displayName, _description);
	}

	private void RegisterRecipe() {
		DynamicThingRecipeComparable target = ElectronicsPrinter.RecipeComparable;
		if (target == null) {
			return;
		}

		bool added = PrefabRecipeHelper.TryInjectRecipe(
			target,
			PrefabName,
			_recipeFactory(),
			_tier,
			refreshList: true
		);
		if (added) {
			_logInfo?.Invoke($"Registered {_tier} Electronics Printer recipe for {PrefabName}.");
		}
	}

	private static Recipe CreateDefaultRecipe() => new() {
		Time = 5f,
		Energy = 500f,
		Gold = 2f,
		Copper = 2f,
		Silicon = 2f
	};
}

// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace Stationeers.PrefabKit;

/// <summary>
/// Helpers for reading embedded assembly resources, loading Unity <see cref="AssetBundle"/>s
/// from memory or already-loaded bundles, and resolving prefab assets by candidate name.
/// </summary>
public static class EmbeddedBundleLoader {
	/// <summary>
	/// Reads an embedded manifest resource from <paramref name="assembly"/> into a byte array,
	/// or returns <c>null</c> if the resource does not exist.
	/// </summary>
	public static byte[] ReadEmbeddedResource(Assembly assembly, string resourceName) {
		if (assembly == null || string.IsNullOrEmpty(resourceName)) return null;
		using Stream stream = assembly.GetManifestResourceStream(resourceName);
		if (stream == null) return null;

		byte[] buffer = new byte[stream.Length];
		int offset = 0;
		while (offset < buffer.Length) {
			int read = stream.Read(buffer, offset, buffer.Length - offset);
			if (read <= 0) break;
			offset += read;
		}
		return buffer;
	}

	/// <summary>
	/// Returns an already-loaded <see cref="AssetBundle"/> matching <paramref name="bundleName"/>,
	/// or loads it from an embedded resource in <paramref name="assembly"/>.
	/// </summary>
	public static AssetBundle LoadEmbedded(Assembly assembly, string bundleName, string resourceName) {
		if (!string.IsNullOrEmpty(bundleName)) {
			foreach (AssetBundle loaded in AssetBundle.GetAllLoadedAssetBundles()) {
				if (loaded != null && string.Equals(loaded.name, bundleName, StringComparison.OrdinalIgnoreCase)) {
					return loaded;
				}
			}
		}

		byte[] data = ReadEmbeddedResource(assembly, resourceName);
		return data != null ? AssetBundle.LoadFromMemory(data) : null;
	}

	/// <summary>
	/// Finds the first matching <typeparamref name="T"/> asset in <paramref name="bundle"/>
	/// by direct asset name or case-insensitive filename match.
	/// </summary>
	public static T FindAssetByNames<T>(AssetBundle bundle, params string[] candidates) where T : UnityEngine.Object {
		if (bundle == null || candidates == null || candidates.Length == 0) return null;

		foreach (string candidate in candidates) {
			if (string.IsNullOrEmpty(candidate)) continue;
			T direct = bundle.LoadAsset<T>(candidate);
			if (direct != null) return direct;
		}

		string[] allNames = bundle.GetAllAssetNames();
		foreach (string candidate in candidates) {
			if (string.IsNullOrEmpty(candidate)) continue;
			foreach (string full in allNames) {
				string fileName = Path.GetFileNameWithoutExtension(full);
				if (string.Equals(fileName, candidate, StringComparison.OrdinalIgnoreCase)) {
					T found = bundle.LoadAsset<T>(full);
					if (found != null) return found;
				}
			}
		}

		return null;
	}

	/// <summary>
	/// Finds the first matching <see cref="GameObject"/> asset in <paramref name="bundle"/>
	/// by direct asset name or case-insensitive filename match.
	/// </summary>
	public static GameObject FindAssetByNames(AssetBundle bundle, params string[] candidates) =>
		FindAssetByNames<GameObject>(bundle, candidates);
}

/// <summary>
/// Managed handle for an embedded Unity <see cref="AssetBundle"/> supporting lazy loading,
/// CAB-safe sentinel reuse across companion mods, ownership-safe unloading, and asset/mesh lookup.
/// </summary>
public sealed class EmbeddedBundleHandle {
	private readonly Assembly _assembly;
	private readonly string _bundleName;
	private readonly string _resourceName;
	private readonly string _sentinelAssetName;

	private AssetBundle _bundle;
	private bool _ownsBundle;
	private bool _attemptedLoad;

	/// <summary>
	/// Creates a managed handle for an embedded AssetBundle resource in <paramref name="assembly"/>.
	/// When <paramref name="sentinelAssetName"/> is provided, already-loaded bundles containing that
	/// asset are reused without reloading (preventing Unity CAB archive collisions across mods).
	/// </summary>
	public EmbeddedBundleHandle(
		Assembly assembly,
		string bundleName,
		string resourceName,
		string sentinelAssetName = null
	) {
		_assembly = assembly;
		_bundleName = bundleName;
		_resourceName = resourceName;
		_sentinelAssetName = sentinelAssetName;
	}

	/// <summary>Returns <c>true</c> if this handle owns the loaded bundle and will unload it on <see cref="Unload"/>.</summary>
	public bool OwnsBundle => _ownsBundle;

	/// <summary>
	/// Returns the cached <see cref="AssetBundle"/>, loading it on first access.
	/// </summary>
	public AssetBundle Load(Action<string> logInfo = null, Action<string> logWarning = null) {
		if (_bundle != null) {
			return _bundle;
		}
		if (_attemptedLoad) {
			return null;
		}
		_attemptedLoad = true;

		try {
			AssetBundle existing = FindAlreadyLoaded();
			if (existing != null) {
				_bundle = existing;
				_ownsBundle = false;
				logInfo?.Invoke($"Reusing already-loaded AssetBundle '{existing.name}'.");
				return _bundle;
			}

			byte[] data = EmbeddedBundleLoader.ReadEmbeddedResource(_assembly, _resourceName);
			if (data != null) {
				_bundle = AssetBundle.LoadFromMemory(data);
				_ownsBundle = _bundle != null;
				if (_bundle != null) {
					logInfo?.Invoke($"Loaded embedded AssetBundle '{_bundleName}'.");
				}
			}
		} catch (Exception ex) {
			logWarning?.Invoke($"Could not load AssetBundle '{_bundleName}': {ex.Message}");
			_bundle = null;
			_ownsBundle = false;
		}

		return _bundle;
	}

	/// <summary>
	/// Finds the first matching <typeparamref name="T"/> asset in the bundle by candidate names.
	/// </summary>
	public T FindAsset<T>(params string[] candidates) where T : UnityEngine.Object {
		AssetBundle bundle = Load();
		return bundle != null ? EmbeddedBundleLoader.FindAssetByNames<T>(bundle, candidates) : null;
	}

	/// <summary>
	/// Finds the first matching <see cref="GameObject"/> asset in the bundle by candidate names.
	/// </summary>
	public GameObject FindAsset(params string[] candidates) => FindAsset<GameObject>(candidates);

	/// <summary>
	/// Resolves a model prefab by candidate names and returns its first <see cref="MeshFilter.sharedMesh"/>.
	/// </summary>
	public Mesh LoadMesh(params string[] candidates) {
		GameObject model = FindAsset<GameObject>(candidates);
		if (model == null) return null;
		MeshFilter mf = model.GetComponentInChildren<MeshFilter>(true);
		return mf != null ? mf.sharedMesh : null;
	}

	/// <summary>
	/// Unloads the AssetBundle if owned by this handle and resets load state.
	/// </summary>
	public void Unload(bool unloadAllLoadedObjects = false) {
		if (_bundle != null && _ownsBundle) {
			_bundle.Unload(unloadAllLoadedObjects);
		}
		_bundle = null;
		_ownsBundle = false;
		_attemptedLoad = false;
	}

	private AssetBundle FindAlreadyLoaded() {
		foreach (AssetBundle loaded in AssetBundle.GetAllLoadedAssetBundles()) {
			if (loaded == null || loaded.isStreamedSceneAssetBundle) continue;
			if (!string.IsNullOrEmpty(_bundleName)
				&& string.Equals(loaded.name, _bundleName, StringComparison.OrdinalIgnoreCase)) {
				return loaded;
			}
			if (!string.IsNullOrEmpty(_sentinelAssetName)) {
				string[] names = loaded.GetAllAssetNames();
				for (int i = 0; i < names.Length; i++) {
					if (string.Equals(Path.GetFileNameWithoutExtension(names[i]), _sentinelAssetName, StringComparison.OrdinalIgnoreCase)) {
						return loaded;
					}
				}
			}
		}
		return null;
	}
}

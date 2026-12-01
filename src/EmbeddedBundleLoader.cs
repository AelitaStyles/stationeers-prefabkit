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

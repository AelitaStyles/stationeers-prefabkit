// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using UnityEngine;

namespace Stationeers.PrefabKit;

/// <summary>
/// Resolves CPU-readable <see cref="Mesh"/> instances, returning the live mesh directly when
/// <see cref="Mesh.isReadable"/> is <c>true</c> and falling back to an embedded <see cref="EmbeddedAssetPack"/>
/// mesh when Unity stripped CPU read access from a vanilla prefab mesh.
/// </summary>
public static class ReadableMeshResolver {
	/// <summary>
	/// Returns <paramref name="source"/> when readable, otherwise loads <paramref name="nodeName"/>
	/// from <paramref name="bundlePath"/> via <paramref name="pack"/>.
	/// </summary>
	public static bool TryResolveReadableMesh(
		Mesh source,
		EmbeddedAssetPack pack,
		string bundlePath,
		string nodeName,
		out Mesh readableMesh
	) => TryResolveReadableMesh(
		source,
		pack != null && !string.IsNullOrEmpty(bundlePath) && !string.IsNullOrEmpty(nodeName)
			? (Func<Mesh>)(() => pack.LoadNamedMesh(bundlePath, nodeName))
			: null,
		out readableMesh
	);

	/// <summary>
	/// Returns <paramref name="source"/> when readable, otherwise invokes <paramref name="fallbackLoader"/>
	/// and verifies the loaded fallback mesh is readable.
	/// </summary>
	public static bool TryResolveReadableMesh(
		Mesh source,
		Func<Mesh> fallbackLoader,
		out Mesh readableMesh
	) {
		if (source != null && source.isReadable) {
			readableMesh = source;
			return true;
		}

		Mesh fallback = fallbackLoader?.Invoke();
		if (fallback != null && fallback.isReadable) {
			readableMesh = fallback;
			return true;
		}

		readableMesh = null;
		return false;
	}
}

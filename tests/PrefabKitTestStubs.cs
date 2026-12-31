// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using Xunit;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace Stationeers.PrefabKit;

public static class PrefabRegistryHelper {
	public static bool IsHeadless { get; set; }
	public static UnityEngine.Transform FindChildByNames(UnityEngine.Transform root, params string[] names) => null;
	public static void SetLayerRecursively(UnityEngine.GameObject root, int layer) {
		// No-op in unit test stub.
	}
	public static void StripMeshComponents(UnityEngine.GameObject root, Func<UnityEngine.Transform, bool> exclude = null) {
		// No-op in unit test stub.
	}
	public static void ApplySharedMaterials(Assets.Scripts.Objects.Thing owner, UnityEngine.MeshRenderer renderer, UnityEngine.Material[] materials) {
		if (renderer != null) {
			renderer.sharedMaterials = materials;
		}
	}
	public static UnityEngine.Bounds TransformBounds(UnityEngine.Transform source, UnityEngine.Transform targetSpace, UnityEngine.Bounds localBounds) => localBounds;
}

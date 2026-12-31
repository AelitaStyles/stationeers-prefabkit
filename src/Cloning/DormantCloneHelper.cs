// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using Assets.Scripts.Objects;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Stationeers.PrefabKit;

/// <summary>
/// Shared dormant prefab/blueprint instantiation helper that keeps <c>Awake()</c> inactive
/// during mutation while preserving the cloned object's original <c>activeSelf</c> flag.
/// </summary>
internal static class DormantCloneHelper {
	private static readonly List<GameObject> DetachedBlueprints = new();

	internal static void Reset() => PrefabCacheCleanup.DestroyAndClear(DetachedBlueprints);

	internal static void ReplaceBlueprintMesh(Thing target, Thing source, GameObject modelRoot) {
		if (PrefabRegistryHelper.IsHeadless || target == null || source == null || source.Blueprint == null) {
			return;
		}
		MeshFilter sourceFilter = modelRoot != null
			? modelRoot.GetComponentInChildren<MeshFilter>(true)
			: target.GetComponentInChildren<MeshFilter>(true);
		Mesh bodyMesh = sourceFilter != null ? sourceFilter.sharedMesh : null;
		if (bodyMesh == null) {
			return;
		}

		GameObject bp = InstantiateDormant(
			source.Blueprint,
			$"{target.PrefabName}_Blueprint",
			cloneGo => {
				MeshFilter filter = cloneGo.GetComponentInChildren<MeshFilter>(true);
				if (filter != null) {
					filter.sharedMesh = bodyMesh;
				}
				return true;
			},
			DetachedBlueprints
		);
		if (bp != null) {
			target.Blueprint = bp;
		}
	}

	internal static GameObject InstantiateDormant(
		GameObject source,
		string cloneName,
		Func<GameObject, bool> configure = null,
		List<GameObject> detachedTracker = null
	) {
		if (source == null || string.IsNullOrEmpty(cloneName)) {
			return null;
		}

		GameObject tempRoot = new($"{cloneName}_TempCloneRoot");
		tempRoot.SetActive(false);

		try {
			GameObject cloneGo = Object.Instantiate(source, tempRoot.transform);
			cloneGo.name = cloneName;
			cloneGo.SetActive(source.activeSelf);

			if (configure != null && !configure(cloneGo)) {
				Object.DestroyImmediate(cloneGo);
				return null;
			}

			ReparentPrefab(cloneGo, detachedTracker);
			return cloneGo;
		} finally {
			Object.DestroyImmediate(tempRoot);
		}
	}

	internal static void ReparentPrefab(GameObject cloneGo, List<GameObject> detachedTracker = null) {
		if (Prefab.PrefabsGameObject != null) {
			cloneGo.transform.SetParent(Prefab.PrefabsGameObject.transform, false);
		} else {
			cloneGo.transform.SetParent(null, false);
			Object.DontDestroyOnLoad(cloneGo);
			detachedTracker?.Add(cloneGo);
		}
	}
}

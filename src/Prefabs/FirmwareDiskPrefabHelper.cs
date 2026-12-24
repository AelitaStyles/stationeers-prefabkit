// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using Assets.Scripts.Objects;
using Assets.Scripts.Objects.Items;
using Assets.Scripts.Objects.Motherboards;
using UnityEngine;

namespace Stationeers.PrefabKit;

/// <summary>
/// Helper for cloning vanilla <c>ItemDataDisk</c> into tinted, non-craftable firmware floppy prefabs.
/// </summary>
public static class FirmwareDiskPrefabHelper {
	private static readonly Vector3 ThumbnailViewDir = new(0.35f, 0.32f, -0.88f);
	private const float ThumbnailRollDeg = 72f;

	/// <summary>Clones <paramref name="source"/> into a registered firmware disk prefab if not already present.</summary>
	public static DataDisk RegisterDisk(
		DataDisk source,
		string prefabName,
		string displayName,
		string description,
		ColorType swatch
	) {
		if (source == null || Prefab.Find<DataDisk>(prefabName) != null) {
			return null;
		}

		DataDisk clone = PrefabCloneHelper.CloneDormant<DataDisk>(
			source,
			prefabName,
			disk => {
				PrefabLocalization.RegisterThing(disk.PrefabHash, displayName, description);
				PrefabSwatchHelper.ApplySwatch(disk, swatch, setInteractColor: true);
			}
		);
		if (clone == null) {
			return null;
		}

		if (!PrefabRegistryHelper.IsHeadless) {
			PrefabThumbnailRenderer.AssignRenderedThumbnail(
				clone,
				viewDir: ThumbnailViewDir,
				cameraRollDeg: ThumbnailRollDeg,
				fallbackSource: source
			);
		}
		clone._originalPrefab = clone;
		Prefab.RegisterExisting(clone);
		PrefabRegistryHelper.RegisterSourcePrefab(clone);
		if (DynamicThing.DynamicThingPrefabs is { } dynamicPrefabs && !dynamicPrefabs.Contains(clone)) {
			dynamicPrefabs.Add(clone);
			dynamicPrefabs.Sort((x, y) => x.CompareTo(y));
		}
		return clone;
	}
}

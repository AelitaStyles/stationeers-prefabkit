// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using Assets.Scripts;
using Assets.Scripts.Objects;
using Assets.Scripts.Objects.Motherboards;

namespace Stationeers.PrefabKit;

/// <summary>
/// Helpers for applying vanilla <see cref="ColorType"/> swatches onto cloned prefabs.
/// </summary>
public static class PrefabSwatchHelper {
	/// <summary>Applies a <see cref="ColorType"/> swatch and its paintable material onto <paramref name="prefab"/>.</summary>
	public static void ApplySwatch(Thing prefab, ColorType colorType, bool setInteractColor = false) {
		if (prefab == null) {
			return;
		}
		ColorSwatch swatch = GameManager.GetColorSwatch((int)colorType);
		if (swatch == null) {
			return;
		}
		prefab.CustomColor = swatch;
		if (swatch.Normal != null) {
			prefab.PaintableMaterial = swatch.Normal;
		}
		if (setInteractColor && prefab.InteractColor != null) {
			prefab.InteractColor.State = (int)colorType;
		}
	}
}

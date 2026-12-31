// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using Assets.Scripts.Objects;
using UnityEngine;

namespace Stationeers.PrefabKit;

/// <summary>
/// Declarative rendering options for <see cref="PrefabThumbnailRenderer.AssignRenderedThumbnail(Thing, ThumbnailRenderOptions)"/>.
/// </summary>
public sealed class ThumbnailRenderOptions {
	/// <summary>Optional camera look-from direction vector.</summary>
	public Vector3? ViewDir { get; set; }

	/// <summary>Optional camera roll angle in degrees.</summary>
	public float CameraRollDeg { get; set; }

	/// <summary>Viewport padding ratio around the fitted mesh bounds.</summary>
	public float PadRatio { get; set; } = 0.04f;

	/// <summary>Square output texture dimension in pixels.</summary>
	public int RenderSize { get; set; } = 512;

	/// <summary>Whether to render with soft shadows enabled.</summary>
	public bool SoftShadows { get; set; } = true;

	/// <summary>Optional ambient fill colour.</summary>
	public Color? AmbientLight { get; set; }

	/// <summary>Optional vanilla source thing whose thumbnail is reused if rendering fails.</summary>
	public Thing FallbackSource { get; set; }

	/// <summary>Optional per-material replacement callback applied during off-screen rendering.</summary>
	public Func<Material, Material> MaterialOverride { get; set; }

	/// <summary>Directional key-light intensity.</summary>
	public float KeyLightIntensity { get; set; } = 1.18f;
}

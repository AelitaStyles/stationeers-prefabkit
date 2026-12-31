// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Stationeers.PrefabKit;

/// <summary>
/// Builds and caches flush double-sided banner canvas meshes sized to the exact inner cloth bounds
/// of vanilla <c>Flag_ODA_4m/6m/8m/10m</c> frames.
/// </summary>
public static class OdaBannerMeshHelper {
	// Inner cloth bounds of vanilla Flag_ODA_4m/6m/8m/10m in Unity local space (+X from pole).
	// Z = +/-0.0130 sits 1.7 mm proud of the vanilla ODA logo quad (0.0113) and 9 mm inside the outer frame bezel (0.0220).
	public const float MinX = 0.1945f;
	public const float MaxX = 0.8435f;
	public const float HalfZ = 0.0130f;

	private static readonly Dictionary<string, Mesh> Meshes = new(StringComparer.Ordinal);
	private static Material _baseMaterial;

	/// <summary>Returns the inner cloth Y bounds for a vanilla ODA flag height key (<c>"4m"</c>, <c>"6m"</c>, <c>"8m"</c>, <c>"10m"</c>).</summary>
	public static (float YMin, float YMax) ResolveYBounds(string variantKey) => variantKey switch {
		"6m" => (3.2507f, 5.7131f),
		"8m" => (4.8279f, 7.7131f),
		"10m" => (6.8279f, 9.7131f),
		_ => (2.2537f, 3.7131f)
	};

	/// <summary>Returns the exact width-to-height aspect ratio for <paramref name="variantKey"/>.</summary>
	public static float ComputeAspect(string variantKey) {
		(float yMin, float yMax) = ResolveYBounds(variantKey);
		return (MaxX - MinX) / Mathf.Max(0.1f, yMax - yMin);
	}

	/// <summary>Returns a cached double-sided banner mesh for <paramref name="variantKey"/>.</summary>
	public static Mesh GetOrCreateMesh(string variantKey) {
		string key = string.IsNullOrEmpty(variantKey) ? "4m" : variantKey;
		if (Meshes.TryGetValue(key, out Mesh cached) && cached != null) {
			return cached;
		}
		(float yMin, float yMax) = ResolveYBounds(key);
		Mesh mesh = BuildDoubleSidedMesh(key, yMin, yMax);
		Meshes[key] = mesh;
		return mesh;
	}

	/// <summary>Returns a cached matte Standard base material for banner canvas instances.</summary>
	public static Material GetOrCreateBaseMaterial() {
		if (_baseMaterial != null) {
			return _baseMaterial;
		}
		Shader standard = Shader.Find("Standard");
		if (standard == null) {
			return null;
		}
		_baseMaterial = new Material(standard) {
			name = "PrefabKit_OdaBannerBase",
			color = Color.white,
			hideFlags = HideFlags.HideAndDontSave
		};
		PrefabMaterialHelper.ConfigureMatteMaterial(_baseMaterial, glossiness: 0.22f, metallic: 0f, clearMapsAndKeywords: true);
		return _baseMaterial;
	}

	/// <summary>
	/// Ensures a flush double-sided banner canvas child named <paramref name="childName"/> exists on
	/// <paramref name="parent"/> and returns its <see cref="MeshRenderer"/>.
	/// </summary>
	public static MeshRenderer EnsureBannerRenderer(Transform parent, string childName, string variantKey) {
		if (parent == null || string.IsNullOrEmpty(childName)) {
			return null;
		}

		Transform existing = parent.Find(childName);
		if (existing != null) {
			return existing.GetComponent<MeshRenderer>();
		}

		Mesh mesh = GetOrCreateMesh(variantKey);
		Material mat = GetOrCreateBaseMaterial();
		if (mesh == null || mat == null) {
			return null;
		}

		GameObject canvasGo = new(childName) { layer = parent.gameObject.layer };
		canvasGo.transform.SetParent(parent, false);
		canvasGo.transform.localPosition = Vector3.zero;
		canvasGo.transform.localRotation = Quaternion.identity;
		canvasGo.transform.localScale = Vector3.one;

		canvasGo.AddComponent<MeshFilter>().sharedMesh = mesh;
		MeshRenderer mr = canvasGo.AddComponent<MeshRenderer>();
		mr.sharedMaterial = mat;
		mr.shadowCastingMode = ShadowCastingMode.Off;
		mr.receiveShadows = true;
		return mr;
	}

	/// <summary>Destroys cached procedural banner meshes and the shared base material on prefab reset.</summary>
	public static void Reset() {
		PrefabCacheCleanup.DestroyAndClear(Meshes);
		PrefabCacheCleanup.DestroyAndNull(ref _baseMaterial);
	}

	private static Mesh BuildDoubleSidedMesh(string key, float yMin, float yMax) {
		Mesh mesh = new() {
			name = $"OdaBannerMesh_{key}",
			hideFlags = HideFlags.HideAndDontSave
		};

		mesh.vertices = new[] {
			// -Z face (viewed from z < 0: MinX is left, MaxX is right)
			new Vector3(MinX, yMin, -HalfZ),
			new Vector3(MinX, yMax, -HalfZ),
			new Vector3(MaxX, yMax, -HalfZ),
			new Vector3(MaxX, yMin, -HalfZ),
			// +Z face (viewed from z > 0: MaxX is left, MinX is right)
			new Vector3(MaxX, yMin, HalfZ),
			new Vector3(MaxX, yMax, HalfZ),
			new Vector3(MinX, yMax, HalfZ),
			new Vector3(MinX, yMin, HalfZ)
		};

		mesh.normals = new[] {
			Vector3.back, Vector3.back, Vector3.back, Vector3.back,
			Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward
		};

		mesh.uv = new[] {
			new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f),
			new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f)
		};

		mesh.triangles = new[] {
			0, 1, 2, 0, 2, 3,
			4, 5, 6, 4, 6, 7
		};

		mesh.RecalculateBounds();
		return mesh;
	}
}

// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.IO;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Stationeers.PrefabKit;

public static partial class PrefabTextureHelper {
	/// <summary>
	/// Decodes raw PNG/JPEG bytes into a <see cref="Sprite"/>, optionally cropping to the
	/// non-transparent pixel bounding box. Caller owns the returned sprite and its backing texture.
	/// Returns <c>null</c> on headless servers or invalid data.
	/// </summary>
	public static Sprite LoadPngSprite(
		byte[] imageBytes,
		string spriteName = null,
		float pixelsPerUnit = 100f,
		bool tightCrop = false,
		byte alphaThreshold = 12,
		FilterMode filterMode = FilterMode.Bilinear
	) => PrefabSpriteLoader.LoadPngSprite(imageBytes, spriteName, pixelsPerUnit, tightCrop, alphaThreshold, filterMode);

	/// <summary>
	/// Decodes a white-on-transparent monochrome icon PNG into a trilinear mipmapped <see cref="Sprite"/>
	/// with anisotropic filtering and gently boosted mip alpha so thin glyphs stay legible when downscaled
	/// on small WorldSpace LCDs. Optionally crops to the non-transparent pixel bounds expanded by
	/// <paramref name="padPixels"/>. Caller owns the returned sprite and its backing texture.
	/// </summary>
	public static Sprite LoadMonochromeIconSprite(
		byte[] imageBytes,
		string spriteName = null,
		float pixelsPerUnit = 100f,
		bool tightCrop = false,
		int padPixels = 3,
		byte alphaThreshold = 16
	) => PrefabSpriteLoader.LoadMonochromeIconSprite(imageBytes, spriteName, pixelsPerUnit, tightCrop, padPixels, alphaThreshold);

	/// <summary>
	/// Loads a PNG/JPEG file from disk into a <see cref="Sprite"/>. Caller owns the returned sprite
	/// and its backing texture. Returns <c>null</c> on headless servers, missing files, or decode failure.
	/// </summary>
	public static Sprite LoadPngSpriteFromFile(
		string filePath,
		string spriteName = null,
		float pixelsPerUnit = 100f,
		bool tightCrop = false,
		byte alphaThreshold = 12,
		FilterMode filterMode = FilterMode.Bilinear
	) => PrefabSpriteLoader.LoadPngSpriteFromFile(filePath, spriteName, pixelsPerUnit, tightCrop, alphaThreshold, filterMode);

	/// <summary>
	/// Scans <paramref name="tex"/> for the bounding pixel coordinates whose alpha exceeds
	/// <paramref name="alphaThreshold"/>, returning <c>false</c> when all pixels are transparent.
	/// </summary>
	internal static bool TryFindAlphaBounds(
		Texture2D tex,
		byte alphaThreshold,
		out int minX,
		out int minY,
		out int maxX,
		out int maxY
	) => PrefabSpriteLoader.TryFindAlphaBounds(tex, alphaThreshold, out minX, out minY, out maxX, out maxY);
}

internal static class PrefabSpriteLoader {
	internal static Sprite LoadPngSprite(
		byte[] imageBytes,
		string spriteName,
		float pixelsPerUnit,
		bool tightCrop,
		byte alphaThreshold,
		FilterMode filterMode
	) {
		if (PrefabRegistryHelper.IsHeadless || imageBytes == null || imageBytes.Length == 0) {
			return null;
		}

		Texture2D tex = new(2, 2, TextureFormat.RGBA32, mipChain: false);
		if (!string.IsNullOrEmpty(spriteName)) {
			tex.name = spriteName;
		}

		if (!ImageConversion.LoadImage(tex, imageBytes, markNonReadable: !tightCrop)) {
			Object.Destroy(tex);
			return null;
		}

		tex.wrapMode = TextureWrapMode.Clamp;
		tex.filterMode = filterMode;

		Rect rect = new(0f, 0f, tex.width, tex.height);
		if (tightCrop) {
			rect = ComputeTightAlphaRect(tex, alphaThreshold);
			tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
		}

		Sprite sprite = Sprite.Create(tex, rect, new Vector2(0.5f, 0.5f), pixelsPerUnit);
		if (!string.IsNullOrEmpty(spriteName)) {
			sprite.name = spriteName;
		}
		return sprite;
	}

	internal static Sprite LoadMonochromeIconSprite(
		byte[] imageBytes,
		string spriteName,
		float pixelsPerUnit,
		bool tightCrop,
		int padPixels,
		byte alphaThreshold
	) {
		if (PrefabRegistryHelper.IsHeadless || imageBytes == null || imageBytes.Length == 0) {
			return null;
		}

		Texture2D tex = new(2, 2, TextureFormat.RGBA32, mipChain: true) {
			wrapMode = TextureWrapMode.Clamp,
			filterMode = FilterMode.Trilinear,
			anisoLevel = 4
		};
		if (!string.IsNullOrEmpty(spriteName)) {
			tex.name = spriteName;
		}

		if (!ImageConversion.LoadImage(tex, imageBytes, markNonReadable: false)) {
			Object.Destroy(tex);
			return null;
		}

		Rect rect = tightCrop
			? ComputeTightAlphaRect(tex, alphaThreshold, padPixels)
			: new Rect(0f, 0f, tex.width, tex.height);

		int mipCount = tex.mipmapCount;
		for (int m = 1; m < mipCount; m++) {
			Color32[] mip = tex.GetPixels32(m);
			float gain = m == 1 ? 1.25f : 1.40f;
			for (int i = 0; i < mip.Length; i++) {
				int boosted = Mathf.Clamp(Mathf.RoundToInt(mip[i].a * gain), 0, 255);
				mip[i] = new Color32(255, 255, 255, (byte)boosted);
			}
			tex.SetPixels32(mip, m);
		}
		tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);

		float ppu = pixelsPerUnit > 0f ? pixelsPerUnit : Mathf.Max(rect.width, rect.height);
		Sprite sprite = Sprite.Create(tex, rect, new Vector2(0.5f, 0.5f), ppu);
		if (!string.IsNullOrEmpty(spriteName)) {
			sprite.name = spriteName;
		}
		return sprite;
	}

	internal static Sprite LoadPngSpriteFromFile(
		string filePath,
		string spriteName,
		float pixelsPerUnit,
		bool tightCrop,
		byte alphaThreshold,
		FilterMode filterMode
	) {
		if (PrefabRegistryHelper.IsHeadless || string.IsNullOrEmpty(filePath) || !File.Exists(filePath)) {
			return null;
		}
		try {
			byte[] bytes = File.ReadAllBytes(filePath);
			return LoadPngSprite(
				bytes,
				spriteName ?? Path.GetFileNameWithoutExtension(filePath),
				pixelsPerUnit,
				tightCrop,
				alphaThreshold,
				filterMode
			);
		} catch (Exception) {
			return null;
		}
	}

	private static Rect ComputeTightAlphaRect(Texture2D tex, byte alphaThreshold, int padPixels = 0) {
		if (!TryFindAlphaBounds(tex, alphaThreshold, out int minX, out int minY, out int maxX, out int maxY)) {
			return new Rect(0f, 0f, tex.width, tex.height);
		}
		if (padPixels > 0) {
			minX = Mathf.Max(0, minX - padPixels);
			minY = Mathf.Max(0, minY - padPixels);
			maxX = Mathf.Min(tex.width - 1, maxX + padPixels);
			maxY = Mathf.Min(tex.height - 1, maxY + padPixels);
		}
		return new Rect(minX, minY, maxX - minX + 1, maxY - minY + 1);
	}

	internal static bool TryFindAlphaBounds(
		Texture2D tex,
		byte alphaThreshold,
		out int minX,
		out int minY,
		out int maxX,
		out int maxY
	) {
		int w = tex.width;
		int h = tex.height;
		Color32[] pixels = tex.GetPixels32();
		minX = w;
		minY = h;
		maxX = -1;
		maxY = -1;

		for (int y = 0; y < h; y++) {
			ScanAlphaRow(pixels, y, w, alphaThreshold, ref minX, ref minY, ref maxX, ref maxY);
		}
		return maxX >= minX && maxY >= minY;
	}

	private static void ScanAlphaRow(
		Color32[] pixels,
		int y,
		int width,
		byte alphaThreshold,
		ref int minX,
		ref int minY,
		ref int maxX,
		ref int maxY
	) {
		int row = y * width;
		for (int x = 0; x < width; x++) {
			if (pixels[row + x].a <= alphaThreshold) {
				continue;
			}
			if (x < minX) minX = x;
			if (x > maxX) maxX = x;
			if (y < minY) minY = y;
			if (y > maxY) maxY = y;
		}
	}
}

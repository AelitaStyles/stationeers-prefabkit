// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using UnityEngine;

namespace Stationeers.PrefabKit;

/// <summary>Parsed DDS texture header and compressed block payload.</summary>
internal sealed class DdsTextureData {
	public int Width;
	public int Height;
	public int MipMapCount;
	public TextureFormat Format;
	public byte[] Payload;
}

/// <summary>
/// Pure-C# DDS (<c>.dds</c> and gzip-compressed <c>.dds.gz</c>) loader supporting DXT1 and DXT5
/// GPU-compressed textures with optional mipmap chains.
/// </summary>
internal static class DdsTextureLoader {
	private const uint DdsMagic = 0x20534444; // "DDS "
	private const uint FourCcDxt1 = 0x31545844; // "DXT1"
	private const uint FourCcDxt5 = 0x35545844; // "DXT5"
	private const int HeaderSize = 128;

	/// <summary>
	/// Parses raw <c>.dds</c> or gzip-compressed <c>.dds.gz</c> bytes into <see cref="DdsTextureData"/>.
	/// </summary>
	public static DdsTextureData Parse(byte[] rawBytes) {
		if (rawBytes == null || rawBytes.Length < 4) {
			throw new FormatException("DDS data is empty.");
		}

		byte[] bytes = BinaryAssetUtils.IsGzip(rawBytes) ? BinaryAssetUtils.Gunzip(rawBytes) : rawBytes;
		ValidateHeader(bytes);

		int height = (int)BinaryAssetUtils.ReadUInt32(bytes, 12);
		int width = (int)BinaryAssetUtils.ReadUInt32(bytes, 16);
		if (width <= 0 || height <= 0) {
			throw new FormatException($"Invalid DDS dimensions {width}x{height}.");
		}

		int mipCount = Math.Max(1, (int)BinaryAssetUtils.ReadUInt32(bytes, 28));
		ResolveFourCc(BinaryAssetUtils.ReadUInt32(bytes, 84), out TextureFormat format, out int blockBytes);

		int payloadSize = ResolvePayloadSize(width, height, blockBytes, bytes.Length - HeaderSize, ref mipCount);
		byte[] payload = new byte[payloadSize];
		Buffer.BlockCopy(bytes, HeaderSize, payload, 0, payloadSize);

		return new DdsTextureData {
			Width = width,
			Height = height,
			MipMapCount = mipCount,
			Format = format,
			Payload = payload
		};
	}

	private static void ValidateHeader(byte[] bytes) {
		if (bytes.Length < HeaderSize) {
			throw new FormatException($"DDS data is too short ({bytes.Length} bytes).");
		}

		uint magic = BinaryAssetUtils.ReadUInt32(bytes, 0);
		if (magic != DdsMagic) {
			throw new FormatException($"Invalid DDS magic 0x{magic:X8}.");
		}

		uint dwSize = BinaryAssetUtils.ReadUInt32(bytes, 4);
		if (dwSize != 124) {
			throw new FormatException($"Unexpected DDS header size {dwSize} (expected 124).");
		}
	}

	private static void ResolveFourCc(uint fourCc, out TextureFormat format, out int blockBytes) {
		if (fourCc == FourCcDxt1) {
			format = TextureFormat.DXT1;
			blockBytes = 8;
			return;
		}
		if (fourCc == FourCcDxt5) {
			format = TextureFormat.DXT5;
			blockBytes = 16;
			return;
		}
		throw new FormatException($"Unsupported DDS FourCC 0x{fourCc:X8} (only DXT1 and DXT5 are supported).");
	}

	private static int ResolvePayloadSize(int width, int height, int blockBytes, long availableBytes, ref int mipCount) {
		long expectedBytes = ComputeMipChainBytes(width, height, mipCount, blockBytes);
		if (availableBytes < expectedBytes) {
			// Fall back to base level only if mipCount header was set without mip payloads.
			long baseBytes = ComputeMipChainBytes(width, height, 1, blockBytes);
			if (availableBytes < baseBytes) {
				throw new FormatException($"DDS payload truncated ({availableBytes} bytes, expected at least {baseBytes}).");
			}
			mipCount = 1;
			expectedBytes = baseBytes;
		}

		if (expectedBytes > int.MaxValue) {
			throw new FormatException($"DDS payload size ({expectedBytes} bytes) exceeds supported limit.");
		}

		return (int)expectedBytes;
	}

	/// <summary>
	/// Decodes a <c>.dds</c> or <c>.dds.gz</c> buffer into a GPU-compressed <see cref="Texture2D"/>.
	/// </summary>
	public static Texture2D LoadTexture(byte[] rawBytes, string name = null) {
		if (PrefabRegistryHelper.IsHeadless) {
			return null;
		}

		DdsTextureData dds = Parse(rawBytes);
		bool hasMipChain = dds.MipMapCount > 1;
		Texture2D tex = new(dds.Width, dds.Height, dds.Format, hasMipChain) {
			name = string.IsNullOrEmpty(name) ? "EmbeddedDdsTexture" : name
		};
		tex.LoadRawTextureData(dds.Payload);
		tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
		return tex;
	}

	/// <summary>Computes the total byte size of a DXT mipmap chain using 64-bit arithmetic to avoid overflow.</summary>
	private static long ComputeMipChainBytes(int width, int height, int mipCount, int blockBytes) {
		long total = 0;
		long w = width;
		long h = height;
		for (int i = 0; i < mipCount; i++) {
			long bw = Math.Max(1L, (w + 3L) / 4L);
			long bh = Math.Max(1L, (h + 3L) / 4L);
			total += bw * bh * blockBytes;
			if (w == 1 && h == 1) break;
			w = Math.Max(1L, w / 2L);
			h = Math.Max(1L, h / 2L);
		}
		return total;
	}
}

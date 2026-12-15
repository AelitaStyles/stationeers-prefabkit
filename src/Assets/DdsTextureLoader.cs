// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.IO;
using System.IO.Compression;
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

		byte[] bytes = IsGzip(rawBytes) ? Gunzip(rawBytes) : rawBytes;
		if (bytes.Length < HeaderSize) {
			throw new FormatException($"DDS data is too short ({bytes.Length} bytes).");
		}

		uint magic = ReadUInt32(bytes, 0);
		if (magic != DdsMagic) {
			throw new FormatException($"Invalid DDS magic 0x{magic:X8}.");
		}

		uint dwSize = ReadUInt32(bytes, 4);
		if (dwSize != 124) {
			throw new FormatException($"Unexpected DDS header size {dwSize} (expected 124).");
		}

		int height = (int)ReadUInt32(bytes, 12);
		int width = (int)ReadUInt32(bytes, 16);
		int mipCount = Math.Max(1, (int)ReadUInt32(bytes, 28));
		uint fourCc = ReadUInt32(bytes, 84);

		TextureFormat format;
		int blockBytes;
		if (fourCc == FourCcDxt1) {
			format = TextureFormat.DXT1;
			blockBytes = 8;
		} else if (fourCc == FourCcDxt5) {
			format = TextureFormat.DXT5;
			blockBytes = 16;
		} else {
			throw new FormatException($"Unsupported DDS FourCC 0x{fourCc:X8} (only DXT1 and DXT5 are supported).");
		}

		if (width <= 0 || height <= 0) {
			throw new FormatException($"Invalid DDS dimensions {width}x{height}.");
		}

		int expectedBytes = ComputeMipChainBytes(width, height, mipCount, blockBytes);
		int availableBytes = bytes.Length - HeaderSize;
		if (availableBytes < expectedBytes) {
			// Fall back to base level only if mipCount header was set without mip payloads.
			int baseBytes = ComputeMipChainBytes(width, height, 1, blockBytes);
			if (availableBytes < baseBytes) {
				throw new FormatException($"DDS payload truncated ({availableBytes} bytes, expected at least {baseBytes}).");
			}
			mipCount = 1;
			expectedBytes = baseBytes;
		}

		byte[] payload = new byte[expectedBytes];
		Buffer.BlockCopy(bytes, HeaderSize, payload, 0, expectedBytes);

		return new DdsTextureData {
			Width = width,
			Height = height,
			MipMapCount = mipCount,
			Format = format,
			Payload = payload
		};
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

	private static int ComputeMipChainBytes(int width, int height, int mipCount, int blockBytes) {
		int total = 0;
		int w = width;
		int h = height;
		for (int i = 0; i < mipCount; i++) {
			int bw = Math.Max(1, (w + 3) / 4);
			int bh = Math.Max(1, (h + 3) / 4);
			total += bw * bh * blockBytes;
			if (w == 1 && h == 1) break;
			w = Math.Max(1, w / 2);
			h = Math.Max(1, h / 2);
		}
		return total;
	}

	private static bool IsGzip(byte[] data) =>
		data.Length >= 2 && data[0] == 0x1F && data[1] == 0x8B;

	private static byte[] Gunzip(byte[] compressed) {
		using MemoryStream input = new(compressed);
		using GZipStream gz = new(input, CompressionMode.Decompress);
		using MemoryStream output = new();
		gz.CopyTo(output);
		return output.ToArray();
	}

	private static uint ReadUInt32(byte[] data, int offset) =>
		(uint)(data[offset] | (data[offset + 1] << 8) | (data[offset + 2] << 16) | (data[offset + 3] << 24));
}

// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using Xunit;

namespace Stationeers.PrefabKit.Tests;

public sealed class DdsTextureLoaderTests {
	[Fact]
	public void Parse_Dxt1WithMipmaps_ExtractsHeaderAndPayload() {
		byte[] dds = BuildSyntheticDds(width: 8, height: 8, mipCount: 2, fourCc: 0x31545844, blockBytes: 8);

		DdsTextureData parsed = DdsTextureLoader.Parse(dds);

		Assert.Equal(8, parsed.Width);
		Assert.Equal(8, parsed.Height);
		Assert.Equal(2, parsed.MipMapCount);
		Assert.Equal(TextureFormat.DXT1, parsed.Format);
		// Mip 0 (8x8 = 2x2 blocks * 8 = 32) + Mip 1 (4x4 = 1x1 block * 8 = 8) = 40 bytes.
		Assert.Equal(40, parsed.Payload.Length);
	}

	[Fact]
	public void Parse_GzippedDxt5_DecompressesTransparently() {
		byte[] rawDds = BuildSyntheticDds(width: 4, height: 4, mipCount: 1, fourCc: 0x35545844, blockBytes: 16);
		byte[] gzipped;
		using (MemoryStream ms = new()) {
			using (GZipStream gz = new(ms, CompressionMode.Compress, leaveOpen: true)) {
				gz.Write(rawDds, 0, rawDds.Length);
			}
			gzipped = ms.ToArray();
		}

		DdsTextureData parsed = DdsTextureLoader.Parse(gzipped);

		Assert.Equal(4, parsed.Width);
		Assert.Equal(4, parsed.Height);
		Assert.Equal(1, parsed.MipMapCount);
		Assert.Equal(TextureFormat.DXT5, parsed.Format);
		Assert.Equal(16, parsed.Payload.Length);
	}

	[Fact]
	public void Parse_UnsupportedFourCc_ThrowsFormatException() {
		byte[] bad = BuildSyntheticDds(width: 4, height: 4, mipCount: 1, fourCc: 0x30315844, blockBytes: 16);
		Assert.Throws<FormatException>(() => DdsTextureLoader.Parse(bad));
	}

	[Fact]
	public void Parse_TruncatedHugeDimensions_ThrowsFormatExceptionWithoutOverflow() {
		byte[] headerOnly = new byte[128 + 16];
		WriteUInt32(headerOnly, 0, 0x20534444u);
		WriteUInt32(headerOnly, 4, 124u);
		WriteUInt32(headerOnly, 12, 65536u);
		WriteUInt32(headerOnly, 16, 65536u);
		WriteUInt32(headerOnly, 28, 17u);
		WriteUInt32(headerOnly, 84, 0x35545844u); // DXT5

		Assert.Throws<FormatException>(() => DdsTextureLoader.Parse(headerOnly));
	}

	private static byte[] BuildSyntheticDds(int width, int height, int mipCount, uint fourCc, int blockBytes) {
		int payloadSize = 0;
		int w = width;
		int h = height;
		for (int i = 0; i < mipCount; i++) {
			payloadSize += Math.Max(1, (w + 3) / 4) * Math.Max(1, (h + 3) / 4) * blockBytes;
			w = Math.Max(1, w / 2);
			h = Math.Max(1, h / 2);
		}

		byte[] bytes = new byte[128 + payloadSize];
		WriteUInt32(bytes, 0, 0x20534444u); // "DDS "
		WriteUInt32(bytes, 4, 124u);
		WriteUInt32(bytes, 12, (uint)height);
		WriteUInt32(bytes, 16, (uint)width);
		WriteUInt32(bytes, 28, (uint)mipCount);
		WriteUInt32(bytes, 84, fourCc);
		for (int i = 0; i < payloadSize; i++) {
			bytes[128 + i] = (byte)(i & 0xFF);
		}
		return bytes;
	}

	private static void WriteUInt32(byte[] buf, int offset, uint val) {
		buf[offset] = (byte)(val & 0xFF);
		buf[offset + 1] = (byte)((val >> 8) & 0xFF);
		buf[offset + 2] = (byte)((val >> 16) & 0xFF);
		buf[offset + 3] = (byte)((val >> 24) & 0xFF);
	}
}

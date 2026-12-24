// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System.IO;
using System.IO.Compression;

namespace Stationeers.PrefabKit;

/// <summary>
/// Shared low-level binary reading and gzip decompression helpers used by pure-C# asset decoders.
/// </summary>
internal static class BinaryAssetHelper {
	/// <summary>Returns <c>true</c> if <paramref name="data"/> starts with the RFC 1952 gzip magic header.</summary>
	public static bool IsGzip(byte[] data) =>
		data != null && data.Length >= 2 && data[0] == 0x1F && data[1] == 0x8B;

	/// <summary>Decompresses a gzip-encoded byte buffer into a raw byte array.</summary>
	public static byte[] Gunzip(byte[] compressed) {
		using MemoryStream input = new(compressed);
		using GZipStream gz = new(input, CompressionMode.Decompress);
		using MemoryStream output = new();
		gz.CopyTo(output);
		return output.ToArray();
	}

	/// <summary>Reads an unsigned 16-bit little-endian integer from <paramref name="data"/> at <paramref name="offset"/>.</summary>
	public static ushort ReadUInt16(byte[] data, int offset) =>
		(ushort)(data[offset] | (data[offset + 1] << 8));

	/// <summary>Reads an unsigned 32-bit little-endian integer from <paramref name="data"/> at <paramref name="offset"/>.</summary>
	public static uint ReadUInt32(byte[] data, int offset) =>
		(uint)(data[offset] | (data[offset + 1] << 8) | (data[offset + 2] << 16) | (data[offset + 3] << 24));
}

// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using Xunit;

namespace Stationeers.PrefabKit.Tests;

public sealed class GlbDataParserTests {
	[Fact]
	public void Parse_ConvertsRightHandedGeometryAndWindingToUnitySpace() {
		byte[] glb = BuildTwoSubmeshGlb();

		GlbSceneData scene = GlbDataParser.Parse(glb);

		Assert.Single(scene.Meshes);
		Assert.Equal("TestMesh", scene.Meshes[0].Name);
		Assert.Equal(6, scene.Meshes[0].Positions.Length);
		// Vertex 0: glTF (1, 2, 3) -> Unity (-1, 2, 3)
		Assert.Equal(-1f, scene.Meshes[0].Positions[0].X, 5);
		Assert.Equal(2f, scene.Meshes[0].Positions[0].Y, 5);
		Assert.Equal(3f, scene.Meshes[0].Positions[0].Z, 5);

		// UV0: glTF (0.25, 0.2) -> Unity (0.25, 0.8)
		Assert.Equal(0.25f, scene.Meshes[0].Uv0[0].X, 5);
		Assert.Equal(0.8f, scene.Meshes[0].Uv0[0].Y, 5);

		// Two primitives -> two submeshes with reversed winding (0, 2, 1) and (3, 5, 4)
		Assert.Equal(2, scene.Meshes[0].Submeshes.Count);
		Assert.Equal(new[] { 0, 2, 1 }, scene.Meshes[0].Submeshes[0].Indices);
		Assert.Equal(0, scene.Meshes[0].Submeshes[0].MaterialIndex);
		Assert.Equal(new[] { 3, 5, 4 }, scene.Meshes[0].Submeshes[1].Indices);
		Assert.Equal(1, scene.Meshes[0].Submeshes[1].MaterialIndex);

		// Materials preserve names and colours
		Assert.Equal(2, scene.Materials.Count);
		Assert.Equal("CasingMat", scene.Materials[0].Name);
		Assert.Equal(0.5f, scene.Materials[0].BaseColor.X, 4);
		Assert.Equal("LabelMat", scene.Materials[1].Name);

		// Node TRS converts translation X and rotation (x, -y, -z, w)
		Assert.Equal(2, scene.Nodes.Count);
		Assert.Equal("DiegeticMonitor", scene.Nodes[1].Name);
		Assert.Equal(-0.5f, scene.Nodes[1].LocalPosition.X, 5);
		Assert.Equal(1.0f, scene.Nodes[1].LocalPosition.Y, 5);
		Assert.Equal(0.25f, scene.Nodes[1].LocalPosition.Z, 5);
		Assert.Equal(0.1f, scene.Nodes[1].LocalRotation.X, 5);
		Assert.Equal(-0.2f, scene.Nodes[1].LocalRotation.Y, 5);
		Assert.Equal(-0.3f, scene.Nodes[1].LocalRotation.Z, 5);
		Assert.Equal(0.9f, scene.Nodes[1].LocalRotation.W, 5);
	}

	[Fact]
	public void Parse_GzippedGlb_DecompressesTransparently() {
		byte[] rawGlb = BuildTwoSubmeshGlb();
		byte[] gzipped;
		using (MemoryStream ms = new()) {
			using (GZipStream gz = new(ms, CompressionMode.Compress, leaveOpen: true)) {
				gz.Write(rawGlb, 0, rawGlb.Length);
			}
			gzipped = ms.ToArray();
		}

		GlbSceneData scene = GlbDataParser.Parse(gzipped);

		Assert.Single(scene.Meshes);
		Assert.Equal("TestMesh", scene.Meshes[0].Name);
		Assert.Equal(2, scene.Meshes[0].Submeshes.Count);
	}

	[Fact]
	public void Parse_InvalidMagic_ThrowsFormatException() {
		byte[] bad = new byte[32];
		Assert.Throws<FormatException>(() => GlbDataParser.Parse(bad));
	}

	private static byte[] BuildTwoSubmeshGlb() {
		// BIN layout:
		// 0..35:   3 vec3 positions for prim 0 (36 bytes)
		// 36..59:  3 vec2 uvs for prim 0 (24 bytes)
		// 60..65:  3 uint16 indices for prim 0 (6 bytes, padded to 8 -> 68)
		// 68..103: 3 vec3 positions for prim 1 (36 bytes)
		// 104..127: 3 vec2 uvs for prim 1 (24 bytes)
		// 128..133: 3 uint16 indices for prim 1 (6 bytes, padded to 8 -> 136)
		using MemoryStream bin = new();
		using BinaryWriter bw = new(bin);

		// Prim 0 positions
		WriteVec3(bw, 1f, 2f, 3f);
		WriteVec3(bw, 4f, 5f, 6f);
		WriteVec3(bw, 7f, 8f, 9f);
		// Prim 0 UVs
		WriteVec2(bw, 0.25f, 0.2f);
		WriteVec2(bw, 0.5f, 0.4f);
		WriteVec2(bw, 0.75f, 0.6f);
		// Prim 0 indices (0, 1, 2)
		bw.Write((ushort)0);
		bw.Write((ushort)1);
		bw.Write((ushort)2);
		bw.Write((ushort)0); // pad to 4-byte boundary

		// Prim 1 positions
		WriteVec3(bw, -1f, 0f, 0f);
		WriteVec3(bw, 0f, 1f, 0f);
		WriteVec3(bw, 0f, 0f, 1f);
		// Prim 1 UVs
		WriteVec2(bw, 0f, 0f);
		WriteVec2(bw, 1f, 0f);
		WriteVec2(bw, 0f, 1f);
		// Prim 1 indices (0, 1, 2)
		bw.Write((ushort)0);
		bw.Write((ushort)1);
		bw.Write((ushort)2);
		bw.Write((ushort)0); // pad

		byte[] binBytes = bin.ToArray();

		string json = "{"
			+ "\"asset\":{\"version\":\"2.0\"},"
			+ "\"scene\":0,"
			+ "\"scenes\":[{\"nodes\":[0]}],"
			+ "\"nodes\":["
			+ "{\"name\":\"Root\",\"mesh\":0,\"children\":[1]},"
			+ "{\"name\":\"DiegeticMonitor\",\"translation\":[0.5,1.0,0.25],\"rotation\":[0.1,0.2,0.3,0.9],\"scale\":[1,1,1]}"
			+ "],"
			+ "\"materials\":["
			+ "{\"name\":\"CasingMat\",\"pbrMetallicRoughness\":{\"baseColorFactor\":[0.5,0.6,0.7,1.0],\"metallicFactor\":0.2,\"roughnessFactor\":0.8}},"
			+ "{\"name\":\"LabelMat\",\"pbrMetallicRoughness\":{\"baseColorFactor\":[1.0,1.0,1.0,1.0]}}"
			+ "],"
			+ "\"meshes\":[{\"name\":\"TestMesh\",\"primitives\":["
			+ "{\"attributes\":{\"POSITION\":0,\"TEXCOORD_0\":1},\"indices\":2,\"material\":0},"
			+ "{\"attributes\":{\"POSITION\":3,\"TEXCOORD_0\":4},\"indices\":5,\"material\":1}"
			+ "]}],"
			+ "\"bufferViews\":["
			+ "{\"buffer\":0,\"byteOffset\":0,\"byteLength\":36},"
			+ "{\"buffer\":0,\"byteOffset\":36,\"byteLength\":24},"
			+ "{\"buffer\":0,\"byteOffset\":60,\"byteLength\":6},"
			+ "{\"buffer\":0,\"byteOffset\":68,\"byteLength\":36},"
			+ "{\"buffer\":0,\"byteOffset\":104,\"byteLength\":24},"
			+ "{\"buffer\":0,\"byteOffset\":128,\"byteLength\":6}"
			+ "],"
			+ "\"accessors\":["
			+ "{\"bufferView\":0,\"componentType\":5126,\"count\":3,\"type\":\"VEC3\"},"
			+ "{\"bufferView\":1,\"componentType\":5126,\"count\":3,\"type\":\"VEC2\"},"
			+ "{\"bufferView\":2,\"componentType\":5123,\"count\":3,\"type\":\"SCALAR\"},"
			+ "{\"bufferView\":3,\"componentType\":5126,\"count\":3,\"type\":\"VEC3\"},"
			+ "{\"bufferView\":4,\"componentType\":5126,\"count\":3,\"type\":\"VEC2\"},"
			+ "{\"bufferView\":5,\"componentType\":5123,\"count\":3,\"type\":\"SCALAR\"}"
			+ "],"
			+ $"\"buffers\":[{{\"byteLength\":{binBytes.Length}}}]"
			+ "}";

		byte[] jsonRaw = Encoding.UTF8.GetBytes(json);
		int jsonPad = (4 - (jsonRaw.Length & 3)) & 3;
		byte[] jsonPadded = new byte[jsonRaw.Length + jsonPad];
		Buffer.BlockCopy(jsonRaw, 0, jsonPadded, 0, jsonRaw.Length);
		for (int i = jsonRaw.Length; i < jsonPadded.Length; i++) {
			jsonPadded[i] = 0x20; // JSON chunk padded with ASCII spaces
		}

		int totalLen = 12 + 8 + jsonPadded.Length + 8 + binBytes.Length;
		using MemoryStream glb = new(totalLen);
		using BinaryWriter gw = new(glb);
		gw.Write(0x46546C67u); // "glTF"
		gw.Write(2u);
		gw.Write((uint)totalLen);
		gw.Write((uint)jsonPadded.Length);
		gw.Write(0x4E4F534Au); // "JSON"
		gw.Write(jsonPadded);
		gw.Write((uint)binBytes.Length);
		gw.Write(0x004E4942u); // "BIN\0"
		gw.Write(binBytes);
		return glb.ToArray();
	}

	private static void WriteVec3(BinaryWriter bw, float x, float y, float z) {
		bw.Write(x);
		bw.Write(y);
		bw.Write(z);
	}

	private static void WriteVec2(BinaryWriter bw, float u, float v) {
		bw.Write(u);
		bw.Write(v);
	}
}

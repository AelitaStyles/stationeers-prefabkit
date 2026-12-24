// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.Text;

namespace Stationeers.PrefabKit;

/// <summary>Parsed 3D vector in Unity's left-handed Y-up coordinate space.</summary>
internal readonly struct GlbVec3 {
	public readonly float X;
	public readonly float Y;
	public readonly float Z;

	public GlbVec3(float x, float y, float z) {
		X = x;
		Y = y;
		Z = z;
	}
}

/// <summary>Parsed 2D texture coordinate with bottom-left Unity V origin.</summary>
internal readonly struct GlbVec2 {
	public readonly float X;
	public readonly float Y;

	public GlbVec2(float x, float y) {
		X = x;
		Y = y;
	}
}

/// <summary>Parsed 4D vector (used for tangents, rotations, and RGBA colours).</summary>
internal readonly struct GlbVec4 {
	public readonly float X;
	public readonly float Y;
	public readonly float Z;
	public readonly float W;

	public GlbVec4(float x, float y, float z, float w) {
		X = x;
		Y = y;
		Z = z;
		W = w;
	}
}

/// <summary>Material metadata extracted from a glTF 2.0 binary asset.</summary>
internal sealed class GlbMaterialData {
	public string Name;
	public GlbVec4 BaseColor = new(1f, 1f, 1f, 1f);
	public float Metallic;
	public float Roughness = 0.5f;
	public int BaseColorImageIndex = -1;
}

/// <summary>One primitive submesh belonging to a <see cref="GlbMeshData"/>.</summary>
internal sealed class GlbSubmeshData {
	public int[] Indices;
	public int MaterialIndex = -1;
}

/// <summary>Combined vertex buffers and submesh index arrays for a single glTF mesh.</summary>
internal sealed class GlbMeshData {
	public string Name;
	public GlbVec3[] Positions;
	public GlbVec3[] Normals;
	public GlbVec4[] Tangents;
	public GlbVec2[] Uv0;
	public GlbVec2[] Uv1;
	public GlbVec4[] Colors;
	public List<GlbSubmeshData> Submeshes = new();
}

/// <summary>Scene graph node with local TRS transform and optional mesh reference.</summary>
internal sealed class GlbNodeData {
	public string Name;
	public int MeshIndex = -1;
	public GlbVec3 LocalPosition = new(0f, 0f, 0f);
	public GlbVec4 LocalRotation = new(0f, 0f, 0f, 1f);
	public GlbVec3 LocalScale = new(1f, 1f, 1f);
	public List<int> Children = new();
}

/// <summary>Complete parsed glTF 2.0 binary scene ready to be instantiated into Unity objects.</summary>
internal sealed class GlbSceneData {
	public List<GlbMeshData> Meshes = new();
	public List<GlbMaterialData> Materials = new();
	public List<byte[]> Images = new();
	public List<GlbNodeData> Nodes = new();
	public List<int> RootNodes = new();
}

/// <summary>
/// Pure-C# binary glTF 2.0 (<c>.glb</c>) parser converting right-handed glTF Y-up geometry
/// into Unity's left-handed Y-up space. Has no Unity runtime dependency so it can be tested
/// directly under <c>dotnet test</c>.
/// </summary>
internal static class GlbDataParser {
	private const uint GlbMagic = 0x46546C67; // "glTF"
	private const uint JsonChunkType = 0x4E4F534A; // "JSON"
	private const uint BinChunkType = 0x004E4942; // "BIN\0"

	private const int ComponentByte = 5120;
	private const int ComponentUnsignedByte = 5121;
	private const int ComponentShort = 5122;
	private const int ComponentUnsignedShort = 5123;
	private const int ComponentUnsignedInt = 5125;
	private const int ComponentFloat = 5126;

	/// <summary>Parses a binary <c>.glb</c> (or gzip-compressed <c>.glb.gz</c>) payload into a <see cref="GlbSceneData"/>.</summary>
	public static GlbSceneData Parse(byte[] rawBytes) {
		if (rawBytes == null || rawBytes.Length < 4) {
			throw new FormatException("GLB data is too short.");
		}

		byte[] glbBytes = BinaryAssetHelper.IsGzip(rawBytes) ? BinaryAssetHelper.Gunzip(rawBytes) : rawBytes;
		uint totalLength = ValidateGlbHeader(glbBytes);
		ReadGlbChunks(glbBytes, totalLength, out string jsonText, out byte[] binChunk, out int binOffset, out int binLength);

		if (MinimalJson.Parse(jsonText) is not Dictionary<string, object> root) {
			throw new FormatException("GLB JSON root is not an object.");
		}

		List<BufferView> bufferViews = ParseBufferViews(root);
		List<Accessor> accessors = ParseAccessors(root);

		GlbSceneData scene = new();
		ParseImages(root, bufferViews, binChunk, binOffset, binLength, scene);
		List<int> textureImages = ParseTextureImages(root);
		ParseMaterials(root, textureImages, scene);
		ParseMeshes(root, accessors, bufferViews, binChunk, binOffset, binLength, scene);
		ParseNodesAndRoots(root, scene);

		return scene;
	}

	private static uint ValidateGlbHeader(byte[] glbBytes) {
		if (glbBytes.Length < 20) {
			throw new FormatException("GLB data is too short.");
		}

		uint magic = BinaryAssetHelper.ReadUInt32(glbBytes, 0);
		if (magic != GlbMagic) {
			throw new FormatException($"Invalid GLB magic 0x{magic:X8} (expected 0x{GlbMagic:X8}).");
		}

		uint version = BinaryAssetHelper.ReadUInt32(glbBytes, 4);
		if (version != 2) {
			throw new FormatException($"Unsupported GLB version {version} (expected 2).");
		}

		uint totalLength = BinaryAssetHelper.ReadUInt32(glbBytes, 8);
		if (totalLength > glbBytes.Length) {
			throw new FormatException($"GLB header length ({totalLength}) exceeds buffer size ({glbBytes.Length}).");
		}

		return totalLength;
	}

	private static void ReadGlbChunks(
		byte[] glbBytes,
		uint totalLength,
		out string jsonText,
		out byte[] binChunk,
		out int binOffset,
		out int binLength
	) {
		jsonText = null;
		binChunk = Array.Empty<byte>();
		binOffset = 0;
		binLength = 0;

		int offset = 12;
		while (offset + 8 <= totalLength) {
			uint chunkLen = BinaryAssetHelper.ReadUInt32(glbBytes, offset);
			uint chunkType = BinaryAssetHelper.ReadUInt32(glbBytes, offset + 4);
			offset += 8;
			if (offset + chunkLen > totalLength) {
				throw new FormatException("GLB chunk extends past end of file.");
			}

			if (chunkType == JsonChunkType && jsonText == null) {
				jsonText = Encoding.UTF8.GetString(glbBytes, offset, (int)chunkLen);
			} else if (chunkType == BinChunkType && binLength == 0) {
				binChunk = glbBytes;
				binOffset = offset;
				binLength = (int)chunkLen;
			}

			offset += (int)chunkLen;
		}

		if (string.IsNullOrEmpty(jsonText)) {
			throw new FormatException("GLB file contains no JSON chunk.");
		}
	}

	/// <summary>Parsed glTF bufferView byte span and optional vertex stride.</summary>
	private readonly struct BufferView {
		public readonly int ByteOffset;
		public readonly int ByteLength;
		public readonly int ByteStride;

		public BufferView(int byteOffset, int byteLength, int byteStride) {
			ByteOffset = byteOffset;
			ByteLength = byteLength;
			ByteStride = byteStride;
		}
	}

	/// <summary>Parsed glTF accessor describing typed element layout within a bufferView.</summary>
	private readonly struct Accessor {
		public readonly int BufferViewIndex;
		public readonly int ByteOffset;
		public readonly int ComponentType;
		public readonly int Count;
		public readonly string Type;
		public readonly bool Normalized;

		public Accessor(int bufferViewIndex, int byteOffset, int componentType, int count, string type, bool normalized) {
			BufferViewIndex = bufferViewIndex;
			ByteOffset = byteOffset;
			ComponentType = componentType;
			Count = count;
			Type = type;
			Normalized = normalized;
		}
	}

	private static List<BufferView> ParseBufferViews(Dictionary<string, object> root) {
		List<BufferView> result = new();
		if (!TryGetList(root, "bufferViews", out List<object> list)) return result;
		for (int i = 0; i < list.Count; i++) {
			if (list[i] is not Dictionary<string, object> d) continue;
			result.Add(new BufferView(
				GetInt(d, "byteOffset", 0),
				GetInt(d, "byteLength", 0),
				GetInt(d, "byteStride", 0)
			));
		}
		return result;
	}

	private static List<Accessor> ParseAccessors(Dictionary<string, object> root) {
		List<Accessor> result = new();
		if (!TryGetList(root, "accessors", out List<object> list)) return result;
		for (int i = 0; i < list.Count; i++) {
			if (list[i] is not Dictionary<string, object> d) continue;
			result.Add(new Accessor(
				GetInt(d, "bufferView", -1),
				GetInt(d, "byteOffset", 0),
				GetInt(d, "componentType", 0),
				GetInt(d, "count", 0),
				GetString(d, "type", string.Empty),
				GetBool(d, "normalized", false)
			));
		}
		return result;
	}

	private static void ParseImages(
		Dictionary<string, object> root,
		List<BufferView> bufferViews,
		byte[] binChunk,
		int binOffset,
		int binLength,
		GlbSceneData scene
	) {
		if (!TryGetList(root, "images", out List<object> list)) return;
		for (int i = 0; i < list.Count; i++) {
			byte[] imgBytes = null;
			if (list[i] is Dictionary<string, object> d) {
				int bvIdx = GetInt(d, "bufferView", -1);
				if (bvIdx >= 0 && bvIdx < bufferViews.Count) {
					BufferView bv = bufferViews[bvIdx];
					if (bv.ByteOffset >= 0 && bv.ByteLength > 0 && (long)bv.ByteOffset + bv.ByteLength <= binLength) {
						imgBytes = new byte[bv.ByteLength];
						Buffer.BlockCopy(binChunk, binOffset + bv.ByteOffset, imgBytes, 0, bv.ByteLength);
					}
				}
			}
			scene.Images.Add(imgBytes);
		}
	}

	private static List<int> ParseTextureImages(Dictionary<string, object> root) {
		List<int> result = new();
		if (!TryGetList(root, "textures", out List<object> list)) return result;
		for (int i = 0; i < list.Count; i++) {
			int source = list[i] is Dictionary<string, object> d ? GetInt(d, "source", -1) : -1;
			result.Add(source);
		}
		return result;
	}

	private static void ParseMaterials(
		Dictionary<string, object> root,
		List<int> textureImages,
		GlbSceneData scene
	) {
		if (!TryGetList(root, "materials", out List<object> list)) return;
		for (int i = 0; i < list.Count; i++) {
			scene.Materials.Add(ParseSingleMaterial(i, list[i], textureImages));
		}
	}

	private static GlbMaterialData ParseSingleMaterial(int index, object entry, List<int> textureImages) {
		GlbMaterialData mat = new() { Name = $"Material_{index}" };
		if (entry is not Dictionary<string, object> d) {
			return mat;
		}

		string name = GetString(d, "name", null);
		if (!string.IsNullOrEmpty(name)) {
			mat.Name = name;
		}

		if (TryGetDict(d, "pbrMetallicRoughness", out Dictionary<string, object> pbr)) {
			ApplyPbrProperties(pbr, textureImages, mat);
		}
		return mat;
	}

	private static void ApplyPbrProperties(Dictionary<string, object> pbr, List<int> textureImages, GlbMaterialData mat) {
		if (TryGetList(pbr, "baseColorFactor", out List<object> bc) && bc.Count >= 4) {
			mat.BaseColor = new GlbVec4(ToFloat(bc[0]), ToFloat(bc[1]), ToFloat(bc[2]), ToFloat(bc[3]));
		}
		mat.Metallic = GetFloat(pbr, "metallicFactor", 0f);
		mat.Roughness = GetFloat(pbr, "roughnessFactor", 0.5f);
		if (TryGetDict(pbr, "baseColorTexture", out Dictionary<string, object> texRef)) {
			int texIdx = GetInt(texRef, "index", -1);
			if (texIdx >= 0 && texIdx < textureImages.Count) {
				mat.BaseColorImageIndex = textureImages[texIdx];
			}
		}
	}

	/// <summary>Accumulates decoded vertex attribute streams across all primitives in a glTF mesh.</summary>
	private sealed class MeshAttributeAccumulator {
		public readonly List<GlbVec3> Positions = new();
		public readonly List<GlbVec3> Normals = new();
		public readonly List<GlbVec4> Tangents = new();
		public readonly List<GlbVec2> Uv0 = new();
		public readonly List<GlbVec2> Uv1 = new();
		public readonly List<GlbVec4> Colors = new();
		public bool HasNormals;
		public bool HasTangents;
		public bool HasUv0;
		public bool HasUv1;
		public bool HasColors;
	}

	/// <summary>Shared glTF binary chunk and metadata tables passed while decoding mesh primitives.</summary>
	private readonly struct BinaryContext {
		public readonly List<Accessor> Accessors;
		public readonly List<BufferView> BufferViews;
		public readonly byte[] BinChunk;
		public readonly int BinOffset;
		public readonly int BinLength;

		public BinaryContext(List<Accessor> accessors, List<BufferView> bufferViews, byte[] binChunk, int binOffset, int binLength) {
			Accessors = accessors;
			BufferViews = bufferViews;
			BinChunk = binChunk;
			BinOffset = binOffset;
			BinLength = binLength;
		}
	}

	private static void ParseMeshes(
		Dictionary<string, object> root,
		List<Accessor> accessors,
		List<BufferView> bufferViews,
		byte[] binChunk,
		int binOffset,
		int binLength,
		GlbSceneData scene
	) {
		if (!TryGetList(root, "meshes", out List<object> meshesList)) return;
		BinaryContext ctx = new(accessors, bufferViews, binChunk, binOffset, binLength);
		for (int m = 0; m < meshesList.Count; m++) {
			scene.Meshes.Add(ParseSingleMesh(m, meshesList[m], ctx));
		}
	}

	private static GlbMeshData ParseSingleMesh(int index, object entry, BinaryContext ctx) {
		GlbMeshData meshData = new() { Name = $"Mesh_{index}" };
		if (entry is not Dictionary<string, object> meshDict) {
			return meshData;
		}

		string meshName = GetString(meshDict, "name", null);
		if (!string.IsNullOrEmpty(meshName)) {
			meshData.Name = meshName;
		}

		if (!TryGetList(meshDict, "primitives", out List<object> prims) || prims.Count == 0) {
			return meshData;
		}

		MeshAttributeAccumulator acc = new();
		for (int p = 0; p < prims.Count; p++) {
			AppendPrimitive(prims[p], ctx, acc, meshData);
		}

		CopyBuffersToMeshData(acc, meshData);
		return meshData;
	}

	private static void CopyBuffersToMeshData(MeshAttributeAccumulator acc, GlbMeshData meshData) {
		meshData.Positions = acc.Positions.ToArray();
		if (acc.HasNormals) meshData.Normals = acc.Normals.ToArray();
		if (acc.HasTangents) meshData.Tangents = acc.Tangents.ToArray();
		if (acc.HasUv0) meshData.Uv0 = acc.Uv0.ToArray();
		if (acc.HasUv1) meshData.Uv1 = acc.Uv1.ToArray();
		if (acc.HasColors) meshData.Colors = acc.Colors.ToArray();
	}

	private static void AppendPrimitive(
		object primEntry,
		BinaryContext ctx,
		MeshAttributeAccumulator acc,
		GlbMeshData meshData
	) {
		if (primEntry is not Dictionary<string, object> prim) return;
		if (GetInt(prim, "mode", 4) != 4) return; // Triangles only
		if (!TryGetDict(prim, "attributes", out Dictionary<string, object> attrs)) return;

		int posAcc = GetInt(attrs, "POSITION", -1);
		if (posAcc < 0 || posAcc >= ctx.Accessors.Count) return;

		GlbVec3[] primPos = ReadVec3Array(ctx.Accessors[posAcc], ctx.BufferViews, ctx.BinChunk, ctx.BinOffset, ctx.BinLength, negateX: true);
		int vertCount = primPos.Length;
		int baseVertex = acc.Positions.Count;
		acc.Positions.AddRange(primPos);

		AppendOptionalVertexAttributes(attrs, ctx, acc, baseVertex, vertCount);
		int[] indices = ReadPrimitiveIndices(prim, ctx, baseVertex, vertCount);
		ReverseTriangleWinding(indices);

		meshData.Submeshes.Add(new GlbSubmeshData {
			Indices = indices,
			MaterialIndex = GetInt(prim, "material", -1)
		});
	}

	private static void AppendOptionalVertexAttributes(
		Dictionary<string, object> attrs,
		BinaryContext ctx,
		MeshAttributeAccumulator acc,
		int baseVertex,
		int vertCount
	) {
		AppendAttribute(attrs, "NORMAL", ctx, acc.Normals, ref acc.HasNormals, baseVertex, vertCount, new GlbVec3(0f, 1f, 0f),
			(a, c) => ReadVec3Array(a, c.BufferViews, c.BinChunk, c.BinOffset, c.BinLength, negateX: true));
		AppendAttribute(attrs, "TANGENT", ctx, acc.Tangents, ref acc.HasTangents, baseVertex, vertCount, new GlbVec4(1f, 0f, 0f, 1f),
			(a, c) => ReadTangentArray(a, c.BufferViews, c.BinChunk, c.BinOffset, c.BinLength));
		AppendAttribute(attrs, "TEXCOORD_0", ctx, acc.Uv0, ref acc.HasUv0, baseVertex, vertCount, new GlbVec2(0f, 0f),
			(a, c) => ReadVec2Array(a, c.BufferViews, c.BinChunk, c.BinOffset, c.BinLength, flipV: true));
		AppendAttribute(attrs, "TEXCOORD_1", ctx, acc.Uv1, ref acc.HasUv1, baseVertex, vertCount, new GlbVec2(0f, 0f),
			(a, c) => ReadVec2Array(a, c.BufferViews, c.BinChunk, c.BinOffset, c.BinLength, flipV: true));
		AppendAttribute(attrs, "COLOR_0", ctx, acc.Colors, ref acc.HasColors, baseVertex, vertCount, new GlbVec4(1f, 1f, 1f, 1f),
			(a, c) => ReadColorArray(a, c.BufferViews, c.BinChunk, c.BinOffset, c.BinLength));
	}

	private static void AppendAttribute<T>(
		Dictionary<string, object> attrs,
		string attrName,
		BinaryContext ctx,
		List<T> target,
		ref bool hasFlag,
		int baseVertex,
		int vertCount,
		T defaultValue,
		Func<Accessor, BinaryContext, T[]> reader
	) {
		int accIdx = GetInt(attrs, attrName, -1);
		if (accIdx >= 0 && accIdx < ctx.Accessors.Count) {
			Accessor accessor = ctx.Accessors[accIdx];
			if (accessor.Count != vertCount) {
				throw new FormatException($"glTF attribute '{attrName}' count {accessor.Count} does not match POSITION count {vertCount}.");
			}
			EnsurePadding(target, baseVertex, defaultValue);
			target.AddRange(reader(accessor, ctx));
			hasFlag = true;
		} else if (hasFlag) {
			EnsurePadding(target, baseVertex + vertCount, defaultValue);
		}
	}

	private static int[] ReadPrimitiveIndices(Dictionary<string, object> prim, BinaryContext ctx, int baseVertex, int vertCount) {
		int idxAcc = GetInt(prim, "indices", -1);
		if (idxAcc >= 0 && idxAcc < ctx.Accessors.Count) {
			return ReadIndexArray(ctx.Accessors[idxAcc], ctx.BufferViews, ctx.BinChunk, ctx.BinOffset, ctx.BinLength, baseVertex);
		}
		int[] indices = new int[vertCount];
		for (int i = 0; i < vertCount; i++) {
			indices[i] = baseVertex + i;
		}
		return indices;
	}

	private static void ReverseTriangleWinding(int[] indices) {
		// Reverse winding (i0, i2, i1) to match X-axis reflection into left-handed Unity space.
		for (int i = 0; i + 2 < indices.Length; i += 3) {
			int tmp = indices[i + 1];
			indices[i + 1] = indices[i + 2];
			indices[i + 2] = tmp;
		}
	}

	private static void ParseNodesAndRoots(Dictionary<string, object> root, GlbSceneData scene) {
		ParseNodes(root, scene);
		ParseSceneRootNodes(root, scene);
		if (scene.RootNodes.Count == 0 && scene.Nodes.Count > 0) {
			InferRootNodes(scene);
		}
	}

	private static void ParseNodes(Dictionary<string, object> root, GlbSceneData scene) {
		if (!TryGetList(root, "nodes", out List<object> nodesList)) return;
		for (int i = 0; i < nodesList.Count; i++) {
			scene.Nodes.Add(ParseSingleNode(i, nodesList[i]));
		}
	}

	private static GlbNodeData ParseSingleNode(int index, object entry) {
		GlbNodeData node = new() { Name = $"Node_{index}" };
		if (entry is not Dictionary<string, object> d) {
			return node;
		}

		string name = GetString(d, "name", null);
		if (!string.IsNullOrEmpty(name)) {
			node.Name = name;
		}
		node.MeshIndex = GetInt(d, "mesh", -1);
		ApplyNodeTransform(d, node);

		if (TryGetList(d, "children", out List<object> children)) {
			for (int c = 0; c < children.Count; c++) {
				node.Children.Add(ToInt(children[c]));
			}
		}
		return node;
	}

	private static void ApplyNodeTransform(Dictionary<string, object> d, GlbNodeData node) {
		if (TryGetList(d, "matrix", out List<object> matList) && matList.Count == 16) {
			DecomposeMatrixToUnityTrs(matList, out node.LocalPosition, out node.LocalRotation, out node.LocalScale);
			return;
		}

		if (TryGetList(d, "translation", out List<object> t) && t.Count >= 3) {
			node.LocalPosition = new GlbVec3(-ToFloat(t[0]), ToFloat(t[1]), ToFloat(t[2]));
		}
		if (TryGetList(d, "rotation", out List<object> r) && r.Count >= 4) {
			// X-axis reflection of quaternion (x, y, z, w) -> (x, -y, -z, w).
			node.LocalRotation = new GlbVec4(ToFloat(r[0]), -ToFloat(r[1]), -ToFloat(r[2]), ToFloat(r[3]));
		}
		if (TryGetList(d, "scale", out List<object> s) && s.Count >= 3) {
			node.LocalScale = new GlbVec3(ToFloat(s[0]), ToFloat(s[1]), ToFloat(s[2]));
		}
	}

	private static void ParseSceneRootNodes(Dictionary<string, object> root, GlbSceneData scene) {
		int sceneIndex = GetInt(root, "scene", 0);
		if (!TryGetList(root, "scenes", out List<object> scenes) || sceneIndex < 0 || sceneIndex >= scenes.Count) {
			return;
		}
		if (scenes[sceneIndex] is Dictionary<string, object> sceneDict
			&& TryGetList(sceneDict, "nodes", out List<object> rootNodes)) {
			for (int i = 0; i < rootNodes.Count; i++) {
				scene.RootNodes.Add(ToInt(rootNodes[i]));
			}
		}
	}

	private static void InferRootNodes(GlbSceneData scene) {
		HashSet<int> childSet = new();
		for (int i = 0; i < scene.Nodes.Count; i++) {
			for (int c = 0; c < scene.Nodes[i].Children.Count; c++) {
				childSet.Add(scene.Nodes[i].Children[c]);
			}
		}
		for (int i = 0; i < scene.Nodes.Count; i++) {
			if (!childSet.Contains(i)) {
				scene.RootNodes.Add(i);
			}
		}
	}

	/// <summary>Column-major 3x3 rotation matrix used to convert glTF node matrices to quaternions.</summary>
	private readonly struct RotationMatrix3x3 {
		public readonly float R00, R10, R20;
		public readonly float R01, R11, R21;
		public readonly float R02, R12, R22;

		public RotationMatrix3x3(
			float r00, float r10, float r20,
			float r01, float r11, float r21,
			float r02, float r12, float r22
		) {
			R00 = r00; R10 = r10; R20 = r20;
			R01 = r01; R11 = r11; R21 = r21;
			R02 = r02; R12 = r12; R22 = r22;
		}
	}

	private static void DecomposeMatrixToUnityTrs(
		List<object> m,
		out GlbVec3 pos,
		out GlbVec4 rot,
		out GlbVec3 scale
	) {
		// Column-major 4x4 matrix in glTF.
		float m00 = ToFloat(m[0]), m10 = ToFloat(m[1]), m20 = ToFloat(m[2]);
		float m01 = ToFloat(m[4]), m11 = ToFloat(m[5]), m21 = ToFloat(m[6]);
		float m02 = ToFloat(m[8]), m12 = ToFloat(m[9]), m22 = ToFloat(m[10]);

		pos = new GlbVec3(-ToFloat(m[12]), ToFloat(m[13]), ToFloat(m[14]));

		float sx = (float)Math.Sqrt(m00 * m00 + m10 * m10 + m20 * m20);
		float sy = (float)Math.Sqrt(m01 * m01 + m11 * m11 + m21 * m21);
		float sz = (float)Math.Sqrt(m02 * m02 + m12 * m12 + m22 * m22);

		float det = m00 * (m11 * m22 - m12 * m21)
			- m01 * (m10 * m22 - m12 * m20)
			+ m02 * (m10 * m21 - m11 * m20);
		if (det < 0f) {
			sx = -sx;
		}
		scale = new GlbVec3(sx, sy, sz);

		RotationMatrix3x3 r = BuildNormalizedRotation(m00, m10, m20, m01, m11, m21, m02, m12, m22, sx, sy, sz);
		rot = RotationMatrixToUnityQuaternion(r);
	}

	private static RotationMatrix3x3 BuildNormalizedRotation(
		float m00, float m10, float m20,
		float m01, float m11, float m21,
		float m02, float m12, float m22,
		float sx, float sy, float sz
	) {
		bool hasX = Math.Abs(sx) > 1e-8f;
		bool hasY = Math.Abs(sy) > 1e-8f;
		bool hasZ = Math.Abs(sz) > 1e-8f;
		return new RotationMatrix3x3(
			hasX ? m00 / sx : 1f, hasX ? m10 / sx : 0f, hasX ? m20 / sx : 0f,
			hasY ? m01 / sy : 0f, hasY ? m11 / sy : 1f, hasY ? m21 / sy : 0f,
			hasZ ? m02 / sz : 0f, hasZ ? m12 / sz : 0f, hasZ ? m22 / sz : 1f
		);
	}

	private static GlbVec4 RotationMatrixToUnityQuaternion(RotationMatrix3x3 r) {
		float trace = r.R00 + r.R11 + r.R22;
		if (trace > 0f) {
			float s = (float)Math.Sqrt(Math.Max(0f, trace + 1f)) * 2f;
			return BuildUnityQuaternionTrace(s, r);
		}
		if (r.R00 > r.R11 && r.R00 > r.R22) {
			float s = (float)Math.Sqrt(Math.Max(0f, 1f + r.R00 - r.R11 - r.R22)) * 2f;
			return BuildUnityQuaternionX(s, r);
		}
		if (r.R11 > r.R22) {
			float s = (float)Math.Sqrt(Math.Max(0f, 1f + r.R11 - r.R00 - r.R22)) * 2f;
			return BuildUnityQuaternionY(s, r);
		}
		float sz = (float)Math.Sqrt(Math.Max(0f, 1f + r.R22 - r.R00 - r.R11)) * 2f;
		return BuildUnityQuaternionZ(sz, r);
	}

	private static GlbVec4 BuildUnityQuaternionTrace(float s, RotationMatrix3x3 r) =>
		s <= 1e-6f
			? new GlbVec4(0f, 0f, 0f, 1f)
			: new GlbVec4((r.R21 - r.R12) / s, -((r.R02 - r.R20) / s), -((r.R10 - r.R01) / s), 0.25f * s);

	private static GlbVec4 BuildUnityQuaternionX(float s, RotationMatrix3x3 r) =>
		s <= 1e-6f
			? new GlbVec4(0f, 0f, 0f, 1f)
			: new GlbVec4(0.25f * s, -((r.R01 + r.R10) / s), -((r.R02 + r.R20) / s), (r.R21 - r.R12) / s);

	private static GlbVec4 BuildUnityQuaternionY(float s, RotationMatrix3x3 r) =>
		s <= 1e-6f
			? new GlbVec4(0f, 0f, 0f, 1f)
			: new GlbVec4((r.R01 + r.R10) / s, -(0.25f * s), -((r.R12 + r.R21) / s), (r.R02 - r.R20) / s);

	private static GlbVec4 BuildUnityQuaternionZ(float s, RotationMatrix3x3 r) =>
		s <= 1e-6f
			? new GlbVec4(0f, 0f, 0f, 1f)
			: new GlbVec4((r.R02 + r.R20) / s, -((r.R12 + r.R21) / s), -(0.25f * s), (r.R10 - r.R01) / s);

	private static GlbVec3[] ReadVec3Array(
		Accessor acc,
		List<BufferView> bufferViews,
		byte[] binChunk,
		int binOffset,
		int binLength,
		bool negateX
	) {
		GetAccessorLayout(acc, bufferViews, 3, binOffset, binLength, out int start, out int stride);
		GlbVec3[] result = new GlbVec3[acc.Count];
		int compSize = GetComponentSize(acc.ComponentType);
		for (int i = 0; i < acc.Count; i++) {
			int pos = start + i * stride;
			float x = ReadComponentAsFloat(binChunk, pos, acc.ComponentType, acc.Normalized);
			float y = ReadComponentAsFloat(binChunk, pos + compSize, acc.ComponentType, acc.Normalized);
			float z = ReadComponentAsFloat(binChunk, pos + compSize * 2, acc.ComponentType, acc.Normalized);
			result[i] = new GlbVec3(negateX ? -x : x, y, z);
		}
		return result;
	}

	private static GlbVec4[] ReadTangentArray(
		Accessor acc,
		List<BufferView> bufferViews,
		byte[] binChunk,
		int binOffset,
		int binLength
	) {
		GetAccessorLayout(acc, bufferViews, 4, binOffset, binLength, out int start, out int stride);
		GlbVec4[] result = new GlbVec4[acc.Count];
		int compSize = GetComponentSize(acc.ComponentType);
		for (int i = 0; i < acc.Count; i++) {
			int pos = start + i * stride;
			float x = ReadComponentAsFloat(binChunk, pos, acc.ComponentType, acc.Normalized);
			float y = ReadComponentAsFloat(binChunk, pos + compSize, acc.ComponentType, acc.Normalized);
			float z = ReadComponentAsFloat(binChunk, pos + compSize * 2, acc.ComponentType, acc.Normalized);
			float w = ReadComponentAsFloat(binChunk, pos + compSize * 3, acc.ComponentType, acc.Normalized);
			result[i] = new GlbVec4(-x, y, z, -w);
		}
		return result;
	}

	private static GlbVec2[] ReadVec2Array(
		Accessor acc,
		List<BufferView> bufferViews,
		byte[] binChunk,
		int binOffset,
		int binLength,
		bool flipV
	) {
		GetAccessorLayout(acc, bufferViews, 2, binOffset, binLength, out int start, out int stride);
		GlbVec2[] result = new GlbVec2[acc.Count];
		int compSize = GetComponentSize(acc.ComponentType);
		for (int i = 0; i < acc.Count; i++) {
			int pos = start + i * stride;
			float u = ReadComponentAsFloat(binChunk, pos, acc.ComponentType, acc.Normalized);
			float v = ReadComponentAsFloat(binChunk, pos + compSize, acc.ComponentType, acc.Normalized);
			result[i] = new GlbVec2(u, flipV ? 1f - v : v);
		}
		return result;
	}

	private static GlbVec4[] ReadColorArray(
		Accessor acc,
		List<BufferView> bufferViews,
		byte[] binChunk,
		int binOffset,
		int binLength
	) {
		int numComp = string.Equals(acc.Type, "VEC3", StringComparison.Ordinal) ? 3 : 4;
		GetAccessorLayout(acc, bufferViews, numComp, binOffset, binLength, out int start, out int stride);
		GlbVec4[] result = new GlbVec4[acc.Count];
		int compSize = GetComponentSize(acc.ComponentType);
		for (int i = 0; i < acc.Count; i++) {
			int pos = start + i * stride;
			float r = ReadComponentAsFloat(binChunk, pos, acc.ComponentType, acc.Normalized);
			float g = ReadComponentAsFloat(binChunk, pos + compSize, acc.ComponentType, acc.Normalized);
			float b = ReadComponentAsFloat(binChunk, pos + compSize * 2, acc.ComponentType, acc.Normalized);
			float a = numComp == 4
				? ReadComponentAsFloat(binChunk, pos + compSize * 3, acc.ComponentType, acc.Normalized)
				: 1f;
			result[i] = new GlbVec4(r, g, b, a);
		}
		return result;
	}

	private static int[] ReadIndexArray(
		Accessor acc,
		List<BufferView> bufferViews,
		byte[] binChunk,
		int binOffset,
		int binLength,
		int baseVertex
	) {
		GetAccessorLayout(acc, bufferViews, 1, binOffset, binLength, out int start, out int stride);
		int[] result = new int[acc.Count];
		for (int i = 0; i < acc.Count; i++) {
			int pos = start + i * stride;
			int idx = acc.ComponentType switch {
				ComponentUnsignedByte => binChunk[pos],
				ComponentUnsignedShort => BitConverter.ToUInt16(binChunk, pos),
				ComponentUnsignedInt => (int)BitConverter.ToUInt32(binChunk, pos),
				_ => throw new FormatException($"Unsupported glTF index component type {acc.ComponentType}.")
			};
			result[i] = baseVertex + idx;
		}
		return result;
	}

	private static void GetAccessorLayout(
		Accessor acc,
		List<BufferView> bufferViews,
		int componentCount,
		int binOffset,
		int binLength,
		out int start,
		out int stride
	) {
		if (acc.BufferViewIndex < 0 || acc.BufferViewIndex >= bufferViews.Count) {
			throw new FormatException($"Invalid glTF bufferView index {acc.BufferViewIndex}.");
		}
		BufferView bv = bufferViews[acc.BufferViewIndex];
		if (bv.ByteOffset < 0 || acc.ByteOffset < 0 || acc.Count < 0) {
			throw new FormatException("glTF accessor has negative offset or count.");
		}
		int elemSize = GetComponentSize(acc.ComponentType) * componentCount;
		stride = bv.ByteStride > 0 ? bv.ByteStride : elemSize;
		long relStart = (long)bv.ByteOffset + acc.ByteOffset;
		long requiredEnd = acc.Count > 0 ? relStart + (long)(acc.Count - 1) * stride + elemSize : relStart;
		if (relStart < 0 || requiredEnd > binLength) {
			throw new FormatException("glTF accessor extends past BIN chunk bounds.");
		}
		start = binOffset + (int)relStart;
	}

	private static int GetComponentSize(int componentType) => componentType switch {
		ComponentByte or ComponentUnsignedByte => 1,
		ComponentShort or ComponentUnsignedShort => 2,
		ComponentUnsignedInt or ComponentFloat => 4,
		_ => throw new FormatException($"Unsupported glTF component type {componentType}.")
	};

	private static float ReadComponentAsFloat(byte[] data, int offset, int componentType, bool normalized) {
		return componentType switch {
			ComponentFloat => BitConverter.ToSingle(data, offset),
			ComponentUnsignedByte => normalized ? data[offset] / 255f : data[offset],
			ComponentByte => normalized ? Math.Max(((sbyte)data[offset]) / 127f, -1f) : (sbyte)data[offset],
			ComponentUnsignedShort => normalized ? BitConverter.ToUInt16(data, offset) / 65535f : BitConverter.ToUInt16(data, offset),
			ComponentShort => normalized ? Math.Max(BitConverter.ToInt16(data, offset) / 32767f, -1f) : BitConverter.ToInt16(data, offset),
			_ => throw new FormatException($"Unsupported glTF attribute component type {componentType}.")
		};
	}

	private static void EnsurePadding<T>(List<T> list, int targetCount, T fill) {
		while (list.Count < targetCount) {
			list.Add(fill);
		}
	}

	private static bool TryGetDict(Dictionary<string, object> d, string key, out Dictionary<string, object> result) {
		if (d.TryGetValue(key, out object v) && v is Dictionary<string, object> dict) {
			result = dict;
			return true;
		}
		result = null;
		return false;
	}

	private static bool TryGetList(Dictionary<string, object> d, string key, out List<object> result) {
		if (d.TryGetValue(key, out object v) && v is List<object> list) {
			result = list;
			return true;
		}
		result = null;
		return false;
	}

	private static string GetString(Dictionary<string, object> d, string key, string fallback) =>
		d.TryGetValue(key, out object v) && v is string s ? s : fallback;

	private static int GetInt(Dictionary<string, object> d, string key, int fallback) =>
		d.TryGetValue(key, out object v) && v is double num ? (int)num : fallback;

	private static float GetFloat(Dictionary<string, object> d, string key, float fallback) =>
		d.TryGetValue(key, out object v) && v is double num ? (float)num : fallback;

	private static bool GetBool(Dictionary<string, object> d, string key, bool fallback) =>
		d.TryGetValue(key, out object v) && v is bool b ? b : fallback;

	private static int ToInt(object v) => v is double num ? (int)num : 0;

	private static float ToFloat(object v) => v is double num ? (float)num : 0f;
}

// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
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

		byte[] glbBytes = IsGzip(rawBytes) ? Gunzip(rawBytes) : rawBytes;
		if (glbBytes.Length < 20) {
			throw new FormatException("GLB data is too short.");
		}

		uint magic = ReadUInt32(glbBytes, 0);
		if (magic != GlbMagic) {
			throw new FormatException($"Invalid GLB magic 0x{magic:X8} (expected 0x{GlbMagic:X8}).");
		}

		uint version = ReadUInt32(glbBytes, 4);
		if (version != 2) {
			throw new FormatException($"Unsupported GLB version {version} (expected 2).");
		}

		uint totalLength = ReadUInt32(glbBytes, 8);
		if (totalLength > glbBytes.Length) {
			throw new FormatException($"GLB header length ({totalLength}) exceeds buffer size ({glbBytes.Length}).");
		}

		string jsonText = null;
		byte[] binChunk = Array.Empty<byte>();
		int binOffset = 0;
		int binLength = 0;

		int offset = 12;
		while (offset + 8 <= totalLength) {
			uint chunkLen = ReadUInt32(glbBytes, offset);
			uint chunkType = ReadUInt32(glbBytes, offset + 4);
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
		if (GetList(root, "bufferViews") is not { } list) return result;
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
		if (GetList(root, "accessors") is not { } list) return result;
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
		if (GetList(root, "images") is not { } list) return;
		for (int i = 0; i < list.Count; i++) {
			byte[] imgBytes = null;
			if (list[i] is Dictionary<string, object> d) {
				int bvIdx = GetInt(d, "bufferView", -1);
				if (bvIdx >= 0 && bvIdx < bufferViews.Count) {
					BufferView bv = bufferViews[bvIdx];
					if (bv.ByteOffset >= 0 && bv.ByteLength > 0 && bv.ByteOffset + bv.ByteLength <= binLength) {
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
		if (GetList(root, "textures") is not { } list) return result;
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
		if (GetList(root, "materials") is not { } list) return;
		for (int i = 0; i < list.Count; i++) {
			GlbMaterialData mat = new() { Name = $"Material_{i}" };
			if (list[i] is Dictionary<string, object> d) {
				string name = GetString(d, "name", null);
				if (!string.IsNullOrEmpty(name)) {
					mat.Name = name;
				}
				if (GetDict(d, "pbrMetallicRoughness") is { } pbr) {
					if (GetList(pbr, "baseColorFactor") is { Count: >= 4 } bc) {
						mat.BaseColor = new GlbVec4(
							ToFloat(bc[0]),
							ToFloat(bc[1]),
							ToFloat(bc[2]),
							ToFloat(bc[3])
						);
					}
					mat.Metallic = GetFloat(pbr, "metallicFactor", 0f);
					mat.Roughness = GetFloat(pbr, "roughnessFactor", 0.5f);
					if (GetDict(pbr, "baseColorTexture") is { } texRef) {
						int texIdx = GetInt(texRef, "index", -1);
						if (texIdx >= 0 && texIdx < textureImages.Count) {
							mat.BaseColorImageIndex = textureImages[texIdx];
						}
					}
				}
			}
			scene.Materials.Add(mat);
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
		if (GetList(root, "meshes") is not { } meshesList) return;
		for (int m = 0; m < meshesList.Count; m++) {
			GlbMeshData meshData = new() { Name = $"Mesh_{m}" };
			if (meshesList[m] is not Dictionary<string, object> meshDict) {
				scene.Meshes.Add(meshData);
				continue;
			}

			string meshName = GetString(meshDict, "name", null);
			if (!string.IsNullOrEmpty(meshName)) {
				meshData.Name = meshName;
			}

			if (GetList(meshDict, "primitives") is not { Count: > 0 } prims) {
				scene.Meshes.Add(meshData);
				continue;
			}

			List<GlbVec3> allPositions = new();
			List<GlbVec3> allNormals = new();
			List<GlbVec4> allTangents = new();
			List<GlbVec2> allUv0 = new();
			List<GlbVec2> allUv1 = new();
			List<GlbVec4> allColors = new();
			bool hasNormals = false;
			bool hasTangents = false;
			bool hasUv0 = false;
			bool hasUv1 = false;
			bool hasColors = false;

			for (int p = 0; p < prims.Count; p++) {
				if (prims[p] is not Dictionary<string, object> prim) continue;
				int mode = GetInt(prim, "mode", 4);
				if (mode != 4) continue; // Triangles only

				if (GetDict(prim, "attributes") is not { } attrs) continue;
				int posAcc = GetInt(attrs, "POSITION", -1);
				if (posAcc < 0 || posAcc >= accessors.Count) continue;

				GlbVec3[] primPos = ReadVec3Array(accessors[posAcc], bufferViews, binChunk, binOffset, binLength, negateX: true);
				int vertCount = primPos.Length;
				int baseVertex = allPositions.Count;
				allPositions.AddRange(primPos);

				int normAcc = GetInt(attrs, "NORMAL", -1);
				if (normAcc >= 0 && normAcc < accessors.Count) {
					EnsurePadding(allNormals, baseVertex, new GlbVec3(0f, 1f, 0f));
					allNormals.AddRange(ReadVec3Array(accessors[normAcc], bufferViews, binChunk, binOffset, binLength, negateX: true));
					hasNormals = true;
				} else if (hasNormals) {
					EnsurePadding(allNormals, baseVertex + vertCount, new GlbVec3(0f, 1f, 0f));
				}

				int tanAcc = GetInt(attrs, "TANGENT", -1);
				if (tanAcc >= 0 && tanAcc < accessors.Count) {
					EnsurePadding(allTangents, baseVertex, new GlbVec4(1f, 0f, 0f, 1f));
					allTangents.AddRange(ReadTangentArray(accessors[tanAcc], bufferViews, binChunk, binOffset, binLength));
					hasTangents = true;
				} else if (hasTangents) {
					EnsurePadding(allTangents, baseVertex + vertCount, new GlbVec4(1f, 0f, 0f, 1f));
				}

				int uv0Acc = GetInt(attrs, "TEXCOORD_0", -1);
				if (uv0Acc >= 0 && uv0Acc < accessors.Count) {
					EnsurePadding(allUv0, baseVertex, new GlbVec2(0f, 0f));
					allUv0.AddRange(ReadVec2Array(accessors[uv0Acc], bufferViews, binChunk, binOffset, binLength, flipV: true));
					hasUv0 = true;
				} else if (hasUv0) {
					EnsurePadding(allUv0, baseVertex + vertCount, new GlbVec2(0f, 0f));
				}

				int uv1Acc = GetInt(attrs, "TEXCOORD_1", -1);
				if (uv1Acc >= 0 && uv1Acc < accessors.Count) {
					EnsurePadding(allUv1, baseVertex, new GlbVec2(0f, 0f));
					allUv1.AddRange(ReadVec2Array(accessors[uv1Acc], bufferViews, binChunk, binOffset, binLength, flipV: true));
					hasUv1 = true;
				} else if (hasUv1) {
					EnsurePadding(allUv1, baseVertex + vertCount, new GlbVec2(0f, 0f));
				}

				int colAcc = GetInt(attrs, "COLOR_0", -1);
				if (colAcc >= 0 && colAcc < accessors.Count) {
					EnsurePadding(allColors, baseVertex, new GlbVec4(1f, 1f, 1f, 1f));
					allColors.AddRange(ReadColorArray(accessors[colAcc], bufferViews, binChunk, binOffset, binLength));
					hasColors = true;
				} else if (hasColors) {
					EnsurePadding(allColors, baseVertex + vertCount, new GlbVec4(1f, 1f, 1f, 1f));
				}

				int[] indices;
				int idxAcc = GetInt(prim, "indices", -1);
				if (idxAcc >= 0 && idxAcc < accessors.Count) {
					indices = ReadIndexArray(accessors[idxAcc], bufferViews, binChunk, binOffset, binLength, baseVertex);
				} else {
					indices = new int[vertCount];
					for (int i = 0; i < vertCount; i++) {
						indices[i] = baseVertex + i;
					}
				}

				// Reverse winding (i0, i2, i1) to match X-axis reflection into left-handed Unity space.
				for (int i = 0; i + 2 < indices.Length; i += 3) {
					int tmp = indices[i + 1];
					indices[i + 1] = indices[i + 2];
					indices[i + 2] = tmp;
				}

				meshData.Submeshes.Add(new GlbSubmeshData {
					Indices = indices,
					MaterialIndex = GetInt(prim, "material", -1)
				});
			}

			meshData.Positions = allPositions.ToArray();
			if (hasNormals) meshData.Normals = allNormals.ToArray();
			if (hasTangents) meshData.Tangents = allTangents.ToArray();
			if (hasUv0) meshData.Uv0 = allUv0.ToArray();
			if (hasUv1) meshData.Uv1 = allUv1.ToArray();
			if (hasColors) meshData.Colors = allColors.ToArray();

			scene.Meshes.Add(meshData);
		}
	}

	private static void ParseNodesAndRoots(Dictionary<string, object> root, GlbSceneData scene) {
		if (GetList(root, "nodes") is { } nodesList) {
			for (int i = 0; i < nodesList.Count; i++) {
				GlbNodeData node = new() { Name = $"Node_{i}" };
				if (nodesList[i] is Dictionary<string, object> d) {
					string name = GetString(d, "name", null);
					if (!string.IsNullOrEmpty(name)) {
						node.Name = name;
					}
					node.MeshIndex = GetInt(d, "mesh", -1);

					if (GetList(d, "matrix") is { Count: 16 } matList) {
						DecomposeMatrixToUnityTrs(matList, out node.LocalPosition, out node.LocalRotation, out node.LocalScale);
					} else {
						if (GetList(d, "translation") is { Count: >= 3 } t) {
							node.LocalPosition = new GlbVec3(-ToFloat(t[0]), ToFloat(t[1]), ToFloat(t[2]));
						}
						if (GetList(d, "rotation") is { Count: >= 4 } r) {
							// X-axis reflection of quaternion (x, y, z, w) -> (x, -y, -z, w).
							node.LocalRotation = new GlbVec4(ToFloat(r[0]), -ToFloat(r[1]), -ToFloat(r[2]), ToFloat(r[3]));
						}
						if (GetList(d, "scale") is { Count: >= 3 } s) {
							node.LocalScale = new GlbVec3(ToFloat(s[0]), ToFloat(s[1]), ToFloat(s[2]));
						}
					}

					if (GetList(d, "children") is { } children) {
						for (int c = 0; c < children.Count; c++) {
							node.Children.Add(ToInt(children[c]));
						}
					}
				}
				scene.Nodes.Add(node);
			}
		}

		int sceneIndex = GetInt(root, "scene", 0);
		if (GetList(root, "scenes") is { Count: > 0 } scenes && sceneIndex >= 0 && sceneIndex < scenes.Count) {
			if (scenes[sceneIndex] is Dictionary<string, object> sceneDict && GetList(sceneDict, "nodes") is { } rootNodes) {
				for (int i = 0; i < rootNodes.Count; i++) {
					scene.RootNodes.Add(ToInt(rootNodes[i]));
				}
			}
		}

		if (scene.RootNodes.Count == 0 && scene.Nodes.Count > 0) {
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
		float tx = ToFloat(m[12]), ty = ToFloat(m[13]), tz = ToFloat(m[14]);

		pos = new GlbVec3(-tx, ty, tz);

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

		float r00 = sx != 0f ? m00 / sx : 1f, r10 = sx != 0f ? m10 / sx : 0f, r20 = sx != 0f ? m20 / sx : 0f;
		float r01 = sy != 0f ? m01 / sy : 0f, r11 = sy != 0f ? m11 / sy : 1f, r21 = sy != 0f ? m21 / sy : 0f;
		float r02 = sz != 0f ? m02 / sz : 0f, r12 = sz != 0f ? m12 / sz : 0f, r22 = sz != 0f ? m22 / sz : 1f;

		float trace = r00 + r11 + r22;
		float qx, qy, qz, qw;
		if (trace > 0f) {
			float s = (float)Math.Sqrt(trace + 1f) * 2f;
			qw = 0.25f * s;
			qx = (r21 - r12) / s;
			qy = (r02 - r20) / s;
			qz = (r10 - r01) / s;
		} else if (r00 > r11 && r00 > r22) {
			float s = (float)Math.Sqrt(1f + r00 - r11 - r22) * 2f;
			qw = (r21 - r12) / s;
			qx = 0.25f * s;
			qy = (r01 + r10) / s;
			qz = (r02 + r20) / s;
		} else if (r11 > r22) {
			float s = (float)Math.Sqrt(1f + r11 - r00 - r22) * 2f;
			qw = (r02 - r20) / s;
			qx = (r01 + r10) / s;
			qy = 0.25f * s;
			qz = (r12 + r21) / s;
		} else {
			float s = (float)Math.Sqrt(1f + r22 - r00 - r11) * 2f;
			qw = (r10 - r01) / s;
			qx = (r02 + r20) / s;
			qy = (r12 + r21) / s;
			qz = 0.25f * s;
		}

		rot = new GlbVec4(qx, -qy, -qz, qw);
	}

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
		int elemSize = GetComponentSize(acc.ComponentType) * componentCount;
		stride = bv.ByteStride > 0 ? bv.ByteStride : elemSize;
		int relStart = bv.ByteOffset + acc.ByteOffset;
		int requiredEnd = acc.Count > 0 ? relStart + (acc.Count - 1) * stride + elemSize : relStart;
		if (relStart < 0 || requiredEnd > binLength) {
			throw new FormatException("glTF accessor extends past BIN chunk bounds.");
		}
		start = binOffset + relStart;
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

	private static Dictionary<string, object> GetDict(Dictionary<string, object> d, string key) =>
		d.TryGetValue(key, out object v) ? v as Dictionary<string, object> : null;

	private static List<object> GetList(Dictionary<string, object> d, string key) =>
		d.TryGetValue(key, out object v) ? v as List<object> : null;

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

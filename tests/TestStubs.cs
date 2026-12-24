// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using Xunit;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace UnityEngine.Rendering {
	public enum BlendMode {
		Zero = 0,
		One = 1,
		SrcAlpha = 5,
		OneMinusSrcAlpha = 10
	}

	public enum IndexFormat {
		UInt16 = 0,
		UInt32 = 1
	}
}

namespace UnityEngine {
	public enum TextureFormat {
		RGBA32,
		DXT1,
		DXT5
	}

	public enum RenderTextureFormat {
		ARGB32
	}

	public enum RenderTextureReadWrite {
		Default,
		Linear,
		sRGB
	}

	public enum FilterMode {
		Point,
		Bilinear,
		Trilinear
	}

	public enum TextureWrapMode {
		Repeat,
		Clamp
	}

	public enum MeshTopology {
		Triangles = 0
	}

	[Flags]
	public enum MaterialGlobalIlluminationFlags {
		None = 0,
		RealtimeEmissive = 1,
		EmissiveIsBlack = 4
	}

	[Flags]
	public enum HideFlags {
		None = 0,
		HideInHierarchy = 1,
		HideInInspector = 2,
		DontSaveInEditor = 4,
		NotEditable = 8,
		DontSaveInBuild = 16,
		DontUnloadUnusedAsset = 32,
		DontSave = 52,
		HideAndDontSave = 61
	}

	public struct Vector2 : IEquatable<Vector2> {
		public float x;
		public float y;

		public static Vector2 zero => new(0f, 0f);
		public static Vector2 one => new(1f, 1f);

		public Vector2(float x, float y) {
			this.x = x;
			this.y = y;
		}

		public bool Equals(Vector2 other) =>
			BitConverter.SingleToInt32Bits(x) == BitConverter.SingleToInt32Bits(other.x)
			&& BitConverter.SingleToInt32Bits(y) == BitConverter.SingleToInt32Bits(other.y);
		public override bool Equals(object obj) => obj is Vector2 other && Equals(other);
		public override int GetHashCode() => HashCode.Combine(x, y);
	}

	public struct Rect {
		public float x;
		public float y;
		public float width;
		public float height;

		public Rect(float x, float y, float width, float height) {
			this.x = x;
			this.y = y;
			this.width = width;
			this.height = height;
		}
	}

	public struct Color : IEquatable<Color> {
		public float r;
		public float g;
		public float b;
		public float a;

		public static Color black => new(0f, 0f, 0f, 1f);
		public static Color white => new(1f, 1f, 1f, 1f);

		public Color(float r, float g, float b, float a = 1f) {
			this.r = r;
			this.g = g;
			this.b = b;
			this.a = a;
		}

		public static Color operator *(Color c, float scalar) =>
			new(c.r * scalar, c.g * scalar, c.b * scalar, c.a * scalar);

		public static Color Lerp(Color a, Color b, float t) {
			float clamped = Mathf.Clamp01(t);
			return new Color(
				a.r + (b.r - a.r) * clamped,
				a.g + (b.g - a.g) * clamped,
				a.b + (b.b - a.b) * clamped,
				a.a + (b.a - a.a) * clamped
			);
		}

		public static implicit operator Color(Color32 c) =>
			new(c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f);

		public static implicit operator Color32(Color c) =>
			new(
				(byte)Mathf.RoundToInt(Mathf.Clamp(c.r, 0f, 1f) * 255f),
				(byte)Mathf.RoundToInt(Mathf.Clamp(c.g, 0f, 1f) * 255f),
				(byte)Mathf.RoundToInt(Mathf.Clamp(c.b, 0f, 1f) * 255f),
				(byte)Mathf.RoundToInt(Mathf.Clamp(c.a, 0f, 1f) * 255f)
			);

		public static void RGBToHSV(Color rgbColor, out float h, out float s, out float v) {
			float max = Math.Max(rgbColor.r, Math.Max(rgbColor.g, rgbColor.b));
			float min = Math.Min(rgbColor.r, Math.Min(rgbColor.g, rgbColor.b));
			float delta = max - min;
			v = max;
			s = max > 0f ? delta / max : 0f;
			if (delta <= 0f) {
				h = 0f;
				return;
			}
			if (MathF.Abs(max - rgbColor.r) <= 1e-6f) {
				h = ((rgbColor.g - rgbColor.b) / delta) % 6f;
			} else if (MathF.Abs(max - rgbColor.g) <= 1e-6f) {
				h = ((rgbColor.b - rgbColor.r) / delta) + 2f;
			} else {
				h = ((rgbColor.r - rgbColor.g) / delta) + 4f;
			}
			h /= 6f;
			if (h < 0f) h += 1f;
		}

		public static Color HSVToRGB(float h, float s, float v) {
			float c = v * s;
			float x = c * (1f - Math.Abs((h * 6f) % 2f - 1f));
			float m = v - c;
			float r1 = 0f, g1 = 0f, b1 = 0f;
			float sector = h * 6f;
			if (sector < 1f) { r1 = c; g1 = x; }
			else if (sector < 2f) { r1 = x; g1 = c; }
			else if (sector < 3f) { g1 = c; b1 = x; }
			else if (sector < 4f) { g1 = x; b1 = c; }
			else if (sector < 5f) { r1 = x; b1 = c; }
			else { r1 = c; b1 = x; }
			return new Color(r1 + m, g1 + m, b1 + m, 1f);
		}

		public bool Equals(Color other) =>
			BitConverter.SingleToInt32Bits(r) == BitConverter.SingleToInt32Bits(other.r)
			&& BitConverter.SingleToInt32Bits(g) == BitConverter.SingleToInt32Bits(other.g)
			&& BitConverter.SingleToInt32Bits(b) == BitConverter.SingleToInt32Bits(other.b)
			&& BitConverter.SingleToInt32Bits(a) == BitConverter.SingleToInt32Bits(other.a);
		public override bool Equals(object obj) => obj is Color other && Equals(other);
		public override int GetHashCode() => HashCode.Combine(r, g, b, a);
	}

	public struct Color32 : IEquatable<Color32> {
		public byte r;
		public byte g;
		public byte b;
		public byte a;

		public Color32(byte r, byte g, byte b, byte a) {
			this.r = r;
			this.g = g;
			this.b = b;
			this.a = a;
		}

		public bool Equals(Color32 other) =>
			r == other.r && g == other.g && b == other.b && a == other.a;
		public override bool Equals(object obj) => obj is Color32 other && Equals(other);
		public override int GetHashCode() => HashCode.Combine(r, g, b, a);
		public override string ToString() => $"RGBA({r}, {g}, {b}, {a})";
	}

	public static class Mathf {
		public static int Max(int a, int b) => Math.Max(a, b);
		public static float Abs(float value) => MathF.Abs(value);
		public static int Abs(int value) => Math.Abs(value);
		public static int RoundToInt(float f) => (int)MathF.Round(f, MidpointRounding.ToEven);
		public static float Clamp(float value, float min, float max) => Math.Clamp(value, min, max);
		public static float Clamp01(float value) => Math.Clamp(value, 0f, 1f);
	}

	public struct Vector3 {
		public float x;
		public float y;
		public float z;
		public static Vector3 zero => new(0f, 0f, 0f);
		public static Vector3 one => new(1f, 1f, 1f);
		public static Vector3 up => new(0f, 1f, 0f);
		public static Vector3 right => new(1f, 0f, 0f);
		public static Vector3 forward => new(0f, 0f, 1f);
		public static Vector3 back => new(0f, 0f, -1f);
		public float sqrMagnitude => x * x + y * y + z * z;
		public float magnitude => MathF.Sqrt(sqrMagnitude);
		public Vector3 normalized {
			get {
				float mag = magnitude;
				return mag > 1e-6f ? new Vector3(x / mag, y / mag, z / mag) : zero;
			}
		}
		public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
		public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x + b.x, a.y + b.y, a.z + b.z);
		public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x - b.x, a.y - b.y, a.z - b.z);
		public static Vector3 operator *(Vector3 a, float s) => new(a.x * s, a.y * s, a.z * s);
	}

	public struct Bounds {
		public Vector3 center;
		public Vector3 size;
		public Vector3 min => new(center.x - size.x * 0.5f, center.y - size.y * 0.5f, center.z - size.z * 0.5f);
		public Vector3 max => new(center.x + size.x * 0.5f, center.y + size.y * 0.5f, center.z + size.z * 0.5f);
		public Bounds(Vector3 center, Vector3 size) { this.center = center; this.size = size; }
		public void Encapsulate(Vector3 point) {
			// No-op in unit test stub.
		}
	}

	public struct Matrix4x4 {
		public float m00;
		public static Matrix4x4 identity => new() { m00 = 1f };
		public float determinant => m00;
		public Matrix4x4 inverse => this;
		public Matrix4x4 transpose => this;
		public float this[int index] {
			get {
				if (index == 0) return m00;
				return index is 5 or 10 or 15 ? 1f : 0f;
			}
		}
		public static Matrix4x4 operator *(Matrix4x4 a, Matrix4x4 b) => new() { m00 = a.m00 * b.m00 };
		public Vector3 MultiplyPoint3x4(Vector3 point) => MathF.Abs(m00) <= 1e-6f ? point : new Vector3(point.x * m00, point.y, point.z);
		public Vector3 MultiplyVector(Vector3 vector) => MultiplyPoint3x4(vector);
	}

	public struct Vector4 {
		public float x;
		public float y;
		public float z;
		public float w;
		public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
	}

	public struct Quaternion {
		public float x;
		public float y;
		public float z;
		public float w;
		public static Quaternion identity => new(0f, 0f, 0f, 1f);
		public Quaternion(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
		public static Quaternion Euler(Vector3 euler) => identity;
		public static Quaternion operator *(Quaternion a, Quaternion b) => identity;
	}

	public class Transform : Object {
		public Transform parent { get; private set; }
		public Vector3 localPosition { get; set; }
		public Quaternion localRotation { get; set; } = Quaternion.identity;
		public Vector3 localScale { get; set; } = Vector3.one;
		public Matrix4x4 worldToLocalMatrix { get; set; } = Matrix4x4.identity;
		public Matrix4x4 localToWorldMatrix { get; set; } = Matrix4x4.identity;
		public void SetParent(Transform p, bool worldPositionStays) => parent = p;
		public bool IsChildOf(Transform other) => parent == other || this == other;
		public Vector3 TransformPoint(Vector3 position) => localToWorldMatrix.MultiplyPoint3x4(position);
		public Vector3 TransformDirection(Vector3 direction) => localToWorldMatrix.MultiplyVector(direction);
	}

	public static class Animator {
		public static int StringToHash(string name) {
			if (name == null) return 0;
			unchecked {
				int hash = (int)2166136261;
				for (int i = 0; i < name.Length; i++) {
					hash ^= name[i];
					hash *= 16777619;
				}
				return hash;
			}
		}
	}

	public class Object {
		public string name { get; set; } = string.Empty;
		public HideFlags hideFlags { get; set; }
		public bool Destroyed { get; private set; }

		public static void Destroy(Object obj) {
			if (obj != null) obj.Destroyed = true;
		}

		public static void DestroyImmediate(Object obj) {
			if (obj != null) obj.Destroyed = true;
		}

		public static T Instantiate<T>(T original) where T : Object => original;
		public static T Instantiate<T>(T original, Transform parent, bool worldPositionStays) where T : Object => original;
	}

	public class GameObject : Object {
		public Transform transform { get; } = new();
		public int layer { get; set; }
		public bool activeSelf { get; private set; } = true;
		public List<MeshRenderer> MeshRenderers { get; } = new();
		public MeshFilter MeshFilter { get; set; }

		public GameObject() { }
		public GameObject(string name) { this.name = name; }

		public void SetActive(bool value) => activeSelf = value;

		public T AddComponent<T>() where T : Object, new() {
			T comp = new();
			if (comp is MeshFilter mf) MeshFilter = mf;
			if (comp is MeshRenderer mr) MeshRenderers.Add(mr);
			return comp;
		}

		public T GetComponentInChildren<T>(bool includeInactive = false) where T : class {
			if (typeof(T) == typeof(MeshFilter)) {
				return MeshFilter as T;
			}
			return null;
		}

		public T[] GetComponentsInChildren<T>(bool includeInactive = false) where T : class {
			if (typeof(T) == typeof(MeshRenderer) || typeof(T) == typeof(Renderer)) {
				return MeshRenderers.ToArray() as T[];
			}
			if (typeof(T) == typeof(MeshFilter) && MeshFilter != null) {
				return new[] { MeshFilter } as T[];
			}
			return Array.Empty<T>();
		}
	}

	public class Renderer : Object {
		public Material[] sharedMaterials { get; set; } = Array.Empty<Material>();
	}

	public class MeshRenderer : Renderer {
		public bool CastShadows { get; set; } = true;
	}

	public class Shader : Object {
		private static readonly Dictionary<string, int> _propertyIds = new(StringComparer.Ordinal);
		private static int _nextPropertyId = 1;
		public static Dictionary<string, Shader> RegisteredShaders { get; } = new(StringComparer.Ordinal);

		public static int PropertyToID(string name) {
			if (!_propertyIds.TryGetValue(name, out int id)) {
				id = _nextPropertyId++;
				_propertyIds[name] = id;
			}
			return id;
		}

		public static Shader Find(string name) =>
			name != null && RegisteredShaders.TryGetValue(name, out Shader shader) ? shader : null;
	}

	public class Texture : Object {
		public int width { get; set; }
		public int height { get; set; }
		public FilterMode filterMode { get; set; }
		public TextureWrapMode wrapMode { get; set; }
		public int anisoLevel { get; set; }
	}

	public class Texture2D : Texture {
		private Color32[] _pixels;

		public bool isReadable { get; set; }
		public bool Applied { get; private set; }
		public bool AppliedMipmaps { get; private set; }
		public bool Compressed { get; private set; }
		public byte[] RawTextureData { get; private set; }

		public Texture2D(int width, int height, TextureFormat format = TextureFormat.RGBA32, bool mipChain = false, bool linear = false) {
			this.width = width;
			this.height = height;
			isReadable = true;
			_pixels = new Color32[Math.Max(0, width * height)];
		}

		public void LoadRawTextureData(byte[] data) => RawTextureData = data;
		public void Compress(bool highQuality) => Compressed = true;

		public Color32[] GetPixels32() => (Color32[])_pixels.Clone();

		public void SetPixels32(Color32[] colors) {
			_pixels = (Color32[])colors.Clone();
		}

		public void ReadPixels(Rect source, int destX, int destY) {
			// No-op in unit test stub.
		}

		public void Apply(bool updateMipmaps = true, bool makeNoLongerReadable = false) {
			Applied = true;
			AppliedMipmaps = updateMipmaps;
			if (makeNoLongerReadable) {
				isReadable = false;
			}
		}

		public Color32[] InspectPixelsForTest() => _pixels;
	}

	public class RenderTexture : Texture {
		public static RenderTexture active { get; set; }

		public static RenderTexture GetTemporary(
			int width,
			int height,
			int depthBuffer,
			RenderTextureFormat format,
			RenderTextureReadWrite readWrite
		) => new() { width = width, height = height };

		public static void ReleaseTemporary(RenderTexture temp) {
			// No-op in unit test stub.
		}
	}

	public static class Graphics {
		public static void Blit(Texture source, RenderTexture dest) {
			// No-op in unit test stub.
		}
	}

	public class Material : Object {
		public Shader shader { get; set; }
		public Color color { get; set; } = Color.white;
		public int renderQueue { get; set; }
		public Texture mainTexture { get; set; }
		public Vector2 mainTextureScale { get; set; } = Vector2.one;
		public Vector2 mainTextureOffset { get; set; } = Vector2.zero;
		public MaterialGlobalIlluminationFlags globalIlluminationFlags { get; set; }

		public HashSet<string> SupportedStringProperties { get; } = new(StringComparer.Ordinal);
		public HashSet<int> SupportedIntProperties { get; } = new();
		public HashSet<string> EnabledKeywords { get; } = new(StringComparer.Ordinal);
		public Dictionary<int, float> FloatProperties { get; } = new();
		public Dictionary<string, float> NamedFloatProperties { get; } = new(StringComparer.Ordinal);
		public Dictionary<string, int> NamedIntProperties { get; } = new(StringComparer.Ordinal);
		public Dictionary<int, Texture> TextureProperties { get; } = new();
		public Dictionary<int, Color> ColorProperties { get; } = new();

		public Material() { }

		public Material(Shader shader) {
			this.shader = shader;
		}

		public Material(Material source) {
			if (source == null) return;
			shader = source.shader;
			color = source.color;
			renderQueue = source.renderQueue;
			mainTexture = source.mainTexture;
			mainTextureScale = source.mainTextureScale;
			mainTextureOffset = source.mainTextureOffset;
		}

		public bool HasProperty(string propertyName) => SupportedStringProperties.Contains(propertyName);
		public bool HasProperty(int nameId) => SupportedIntProperties.Contains(nameId);
		public void SetFloat(int nameId, float value) => FloatProperties[nameId] = value;
		public void SetFloat(string name, float value) => NamedFloatProperties[name] = value;
		public void SetInt(string name, int value) => NamedIntProperties[name] = value;
		public void SetTexture(int nameId, Texture value) => TextureProperties[nameId] = value;
		public void SetColor(int nameId, Color value) => ColorProperties[nameId] = value;
		public void EnableKeyword(string keyword) => EnabledKeywords.Add(keyword);
		public void DisableKeyword(string keyword) => EnabledKeywords.Remove(keyword);
	}

	public static class ImageConversion {
		public static bool LoadImage(Texture2D tex, byte[] data, bool markNonReadable = false) {
			if (tex == null || data == null || data.Length == 0) return false;
			tex.width = 4;
			tex.height = 4;
			if (markNonReadable) tex.isReadable = false;
			return true;
		}
	}

	public class AudioClip : Object {
		public int samples { get; private set; }
		public int channels { get; private set; }
		public int frequency { get; private set; }
		public float[] Data { get; private set; }

		public static AudioClip Create(string name, int lengthSamples, int channels, int frequency, bool stream) =>
			new() { name = name, samples = lengthSamples, channels = channels, frequency = frequency };

		public bool SetData(float[] data, int offsetSamples) {
			Data = data;
			return true;
		}
	}

	public class Mesh : Object {
		public Bounds bounds { get; set; }
		public bool isReadable { get; set; } = true;
		public Rendering.IndexFormat indexFormat { get; set; }
		public Vector3[] vertices { get; set; }
		public int vertexCount => vertices != null ? vertices.Length : 0;
		public Vector3[] normals { get; set; }
		public Vector4[] tangents { get; set; }
		public Vector2[] uv { get; set; }
		public Vector2[] uv2 { get; set; }
		public Color[] colors { get; set; }
		public int[] triangles {
			get => GetIndices(0);
			set => SetTriangles(value, 0);
		}
		public int subMeshCount { get; set; }
		public Dictionary<int, int[]> SubmeshTriangles { get; } = new();
		public Dictionary<int, MeshTopology> SubmeshTopologies { get; } = new();

		public void SetTriangles(int[] triangles, int submesh, bool calculateBounds = true) =>
			SubmeshTriangles[submesh] = triangles;
		public int[] GetTriangles(int submesh) => GetIndices(submesh);
		public int[] GetIndices(int submesh) =>
			SubmeshTriangles.TryGetValue(submesh, out int[] tris) ? (int[])tris.Clone() : Array.Empty<int>();
		public MeshTopology GetTopology(int submesh) =>
			SubmeshTopologies.TryGetValue(submesh, out MeshTopology topology) ? topology : MeshTopology.Triangles;
		public void SetIndices(int[] indices, MeshTopology topology, int submesh) {
			SubmeshTriangles[submesh] = indices;
			SubmeshTopologies[submesh] = topology;
		}
		public void RecalculateNormals() {
			// No-op in unit test stub.
		}
		public void RecalculateTangents() {
			// No-op in unit test stub.
		}
		public void RecalculateBounds() {
			// No-op in unit test stub.
		}
	}

	public class MeshFilter : Object {
		public GameObject gameObject { get; } = new();
		public Transform transform { get; } = new();
		public Mesh sharedMesh { get; set; }
	}
}

namespace Assets.Scripts {
	public static class Localization {
		public class LocalizationThingDat {
			public string PrefabName;
			public string Description;
		}

		public static Dictionary<int, LocalizationThingDat> ThingLocalized;
		public static Dictionary<int, LocalizationThingDat> FallbackThingsLocalized;
		public static Dictionary<int, string> SlotsName;
		public static Dictionary<int, string> FallbackSlotsName;
	}

	public static class WorldManager {
		public struct RecipeData {
			public string PrefabName;
			public Reagents.MachineTier RecipeTier;
			public Objects.Recipe Recipe;
		}
	}
}

namespace Assets.Scripts.Objects {
	public class CustomColorState {
		public bool IsSet { get; set; }
		public int Index { get; set; }
	}

	public class Thing : UnityEngine.Object {
		public string PrefabName { get; set; } = string.Empty;
		public UnityEngine.Transform transform { get; } = new();
		public UnityEngine.GameObject gameObject { get; } = new();
		public List<object> Renderers { get; } = new();
		public List<object> RocketRenderers { get; } = new();
		public CustomColorState CustomColor { get; set; }
		public UnityEngine.Material PaintableMaterial { get; set; }
		public List<UnityEngine.MeshRenderer> MeshRenderers { get; } = new();
		public UnityEngine.MeshFilter MeshFilter { get; set; }

		public T GetComponentInChildren<T>(bool includeInactive = false) where T : class {
			if (typeof(T) == typeof(UnityEngine.MeshFilter)) return MeshFilter as T;
			if (typeof(T) == typeof(UnityEngine.MeshRenderer)) return MeshRenderers.Count > 0 ? MeshRenderers[0] as T : null;
			return null;
		}

		public T[] GetComponentsInChildren<T>(bool includeInactive = false) where T : class {
			if (typeof(T) == typeof(UnityEngine.MeshRenderer)) {
				return MeshRenderers.ToArray() as T[];
			}
			return Array.Empty<T>();
		}
	}

	public class DynamicThing : Thing {
		public Reagents.MachineTier RecipeTier { get; set; }
	}

	public class Item : DynamicThing {
		public float Weight { get; set; }
	}

	public class Recipe {
		public string Label { get; set; }
	}

	public static class Prefab {
		public static Dictionary<string, Thing> Registered { get; } = new(StringComparer.Ordinal);

		public static T Find<T>(string prefabName) where T : Thing =>
			prefabName != null && Registered.TryGetValue(prefabName, out Thing found) ? found as T : null;
	}
}

namespace Assets.Scripts.Objects.Items {
	public class SprayCan : Thing {
		public UnityEngine.Material PaintMaterial { get; set; }
	}
}

namespace Assets.Scripts.Util {
	public class DynamicThingRecipeComparable {
		public Dictionary<Objects.DynamicThing, Objects.Recipe> AllRecipes { get; set; } = new();
		public bool AddRecipeReturnValue { get; set; } = true;
		public List<WorldManager.RecipeData> AddedRecipes { get; } = new();
		public int GenerateRecipeListCalls { get; private set; }

		public bool AddRecipe(WorldManager.RecipeData data, object extra) {
			AddedRecipes.Add(data);
			return AddRecipeReturnValue;
		}

		public void GenerateRecipieList() {
			GenerateRecipeListCalls++;
		}
	}

	public class ItemRecipeComparable {
		public Dictionary<Objects.Recipe, Objects.Item> AllRecipes { get; set; } = new();
		public bool AddRecipeReturnValue { get; set; } = true;
		public List<WorldManager.RecipeData> AddedRecipes { get; } = new();

		public bool AddRecipe(WorldManager.RecipeData data, object extra) {
			AddedRecipes.Add(data);
			return AddRecipeReturnValue;
		}
	}
}

namespace Reagents {
	public enum MachineTier {
		TierOne,
		TierTwo
	}
}

namespace Stationeers.PrefabKit {
	public static class PrefabRegistryHelper {
		public static bool IsHeadless { get; set; }
		public static void SetLayerRecursively(UnityEngine.GameObject root, int layer) {
			// No-op in unit test stub.
		}
		public static void StripMeshComponents(UnityEngine.GameObject root, Func<UnityEngine.Transform, bool> exclude = null) {
			// No-op in unit test stub.
		}
		public static void ApplySharedMaterials(Assets.Scripts.Objects.Thing owner, UnityEngine.MeshRenderer renderer, UnityEngine.Material[] materials) {
			if (renderer != null) {
				renderer.sharedMaterials = materials;
			}
		}
	}
}

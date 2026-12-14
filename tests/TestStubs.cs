// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using Xunit;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace UnityEngine.Rendering {
	public enum BlendMode {
		Zero = 0,
		One = 1
	}
}

namespace UnityEngine {
	public enum TextureFormat {
		RGBA32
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

	[Flags]
	public enum MaterialGlobalIlluminationFlags {
		None = 0,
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

		public bool Equals(Vector2 other) => x.Equals(other.x) && y.Equals(other.y);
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
			if (max == rgbColor.r) {
				h = ((rgbColor.g - rgbColor.b) / delta) % 6f;
			} else if (max == rgbColor.g) {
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
			r.Equals(other.r) && g.Equals(other.g) && b.Equals(other.b) && a.Equals(other.a);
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
		public static int Abs(int value) => Math.Abs(value);
		public static int RoundToInt(float f) => (int)MathF.Round(f, MidpointRounding.ToEven);
		public static float Clamp(float value, float min, float max) => Math.Clamp(value, min, max);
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
	}

	public class GameObject : Object {
		public List<MeshRenderer> MeshRenderers { get; } = new();
		public MeshFilter MeshFilter { get; set; }

		public T GetComponentInChildren<T>(bool includeInactive = false) where T : class {
			if (typeof(T) == typeof(MeshFilter)) {
				return MeshFilter as T;
			}
			return null;
		}

		public T[] GetComponentsInChildren<T>(bool includeInactive = false) where T : class {
			if (typeof(T) == typeof(MeshRenderer)) {
				return MeshRenderers.ToArray() as T[];
			}
			return Array.Empty<T>();
		}
	}

	public class MeshRenderer : Object {
		public Material[] sharedMaterials { get; set; } = Array.Empty<Material>();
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
	}

	public class Texture2D : Texture {
		private Color32[] _pixels;

		public bool isReadable { get; set; }
		public bool Applied { get; private set; }
		public bool AppliedMipmaps { get; private set; }

		public Texture2D(int width, int height, TextureFormat format = TextureFormat.RGBA32, bool mipChain = false) {
			this.width = width;
			this.height = height;
			isReadable = true;
			_pixels = new Color32[Math.Max(0, width * height)];
		}

		public Color32[] GetPixels32() => (Color32[])_pixels.Clone();

		public void SetPixels32(Color32[] colors) {
			_pixels = (Color32[])colors.Clone();
		}

		public void ReadPixels(Rect source, int destX, int destY) { }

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

		public static void ReleaseTemporary(RenderTexture temp) { }
	}

	public static class Graphics {
		public static void Blit(Texture source, RenderTexture dest) { }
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

	public class Mesh : Object { }

	public class MeshFilter : Object {
		public Mesh sharedMesh { get; set; }
	}

	public class AssetBundle : Object {
		public static List<AssetBundle> LoadedBundles { get; } = new();
		public static Func<byte[], AssetBundle> LoadFromMemoryHandler { get; set; }

		public bool isStreamedSceneAssetBundle { get; set; }
		public bool Unloaded { get; private set; }
		public Dictionary<string, Object> Assets { get; } = new(StringComparer.Ordinal);

		public static IEnumerable<AssetBundle> GetAllLoadedAssetBundles() => LoadedBundles;

		public static AssetBundle LoadFromMemory(byte[] binary) => LoadFromMemoryHandler?.Invoke(binary);

		public void Unload(bool unloadAllLoadedObjects) => Unloaded = true;

		public T LoadAsset<T>(string assetName) where T : Object =>
			assetName != null && Assets.TryGetValue(assetName, out Object value) ? value as T : null;

		public string[] GetAllAssetNames() {
			string[] names = new string[Assets.Count];
			Assets.Keys.CopyTo(names, 0);
			return names;
		}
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
		public CustomColorState CustomColor { get; set; }
		public UnityEngine.Material PaintableMaterial { get; set; }
		public List<UnityEngine.MeshRenderer> MeshRenderers { get; } = new();

		public T[] GetComponentsInChildren<T>(bool includeInactive = false) where T : class {
			if (typeof(T) == typeof(UnityEngine.MeshRenderer)) {
				return MeshRenderers.ToArray() as T[];
			}
			return Array.Empty<T>();
		}
	}

	public class DynamicThing : Thing { }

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
	}
}

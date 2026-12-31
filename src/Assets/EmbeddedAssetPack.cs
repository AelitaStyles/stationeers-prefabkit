// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Stationeers.PrefabKit;

/// <summary>
/// Embedded asset pack loading <c>.glb</c> models, <c>.dds.gz</c>/<c>.dds</c>/<c>.png</c>
/// textures, and <c>.wav</c> (PCM or IMA-ADPCM) audio clips directly from managed assembly resources.
/// </summary>
public sealed class EmbeddedAssetPack {
	private static readonly string[] ModelExtensions = { ".glb.gz", ".glb" };
	private static readonly string[] TextureExtensions = { ".dds.gz", ".dds", ".png" };
	private static readonly string[] AudioExtensions = { ".wav" };
	private static readonly string[] StrippableExtensions = {
		".glb.gz", ".dds.gz", ".dds", ".glb", ".fbx", ".obj", ".png", ".wav", ".ogg", ".mp3"
	};

	private readonly Assembly _assembly;
	private readonly string _resourcePrefix;
	private readonly List<ResourceEntry> _entries = new();
	private readonly Dictionary<string, GameObject> _modelCache = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, Mesh> _bakedMeshCache = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, Texture2D> _textureCache = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, Sprite> _iconSpriteCache = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, AudioClip> _audioCache = new(StringComparer.OrdinalIgnoreCase);
	private readonly List<Object> _trackedObjects = new();

	private GameObject _templateHost;
	private bool _indexed;

	/// <summary>Indexed metadata for a single embedded asset resource.</summary>
	private readonly struct ResourceEntry {
		public readonly string ResourceName;
		public readonly string NormalizedRelativePath;
		public readonly string StemPath;
		public readonly string FileStem;
		public readonly string Extension;

		public ResourceEntry(
			string resourceName,
			string normalizedRelativePath,
			string stemPath,
			string fileStem,
			string extension
		) {
			ResourceName = resourceName;
			NormalizedRelativePath = normalizedRelativePath;
			StemPath = stemPath;
			FileStem = fileStem;
			Extension = extension;
		}
	}

	/// <summary>
	/// Creates an asset pack scanning embedded resources in <paramref name="assembly"/> whose
	/// logical names start with <paramref name="resourcePrefix"/> (defaults to <c>{AssemblyName}.Assets.</c>).
	/// </summary>
	public EmbeddedAssetPack(Assembly assembly, string resourcePrefix = null) {
		_assembly = assembly;
		_resourcePrefix = ResolveResourcePrefix(assembly, resourcePrefix);
	}

	private static string ResolveResourcePrefix(Assembly assembly, string resourcePrefix) {
		if (!string.IsNullOrEmpty(resourcePrefix)) {
			return resourcePrefix;
		}
		return assembly != null ? assembly.GetName().Name + ".Assets." : string.Empty;
	}

	/// <summary>
	/// Reads an embedded manifest resource from <paramref name="assembly"/> into a byte array,
	/// or returns <c>null</c> if the resource does not exist.
	/// </summary>
	public static byte[] ReadEmbeddedResource(Assembly assembly, string resourceName) {
		ReadEmbeddedResourceInto(assembly, resourceName, out byte[] data);
		return data;
	}

	private static void ReadEmbeddedResourceInto(Assembly assembly, string resourceName, out byte[] data) {
		data = null;
		if (assembly == null || string.IsNullOrEmpty(resourceName)) return;
		using Stream stream = assembly.GetManifestResourceStream(resourceName);
		if (stream == null) return;

		byte[] buffer = new byte[stream.Length];
		int offset = 0;
		while (offset < buffer.Length) {
			int read = stream.Read(buffer, offset, buffer.Length - offset);
			if (read <= 0) break;
			offset += read;
		}
		data = buffer;
	}

	/// <summary>Returns <c>true</c> if any embedded resource matches <paramref name="candidates"/>.</summary>
	public bool HasAsset(params string[] candidates) {
		EnsureIndexed();
		return ResolveEntry(candidates, null, out _);
	}

	/// <summary>
	/// Resolves and caches a dormant template <see cref="GameObject"/> built from an embedded <c>.glb</c> model.
	/// Returns <c>null</c> on headless servers or when no matching model exists.
	/// </summary>
	public GameObject LoadModel(params string[] candidates) {
		if (PrefabRegistryHelper.IsHeadless) {
			return null;
		}
		EnsureIndexed();
		if (!ResolveEntry(candidates, ModelExtensions, out ResourceEntry entry)) {
			return null;
		}

		if (_modelCache.TryGetValue(entry.ResourceName, out GameObject cached) && cached != null) {
			return cached;
		}

		byte[] bytes = ReadEmbeddedResource(_assembly, entry.ResourceName);
		if (bytes == null || bytes.Length == 0) {
			return null;
		}

		GlbSceneData scene = GlbDataParser.Parse(bytes);
		GameObject host = EnsureTemplateHost();
		GameObject template = GlbUnityBuilder.BuildTemplate(scene, entry.FileStem, host.transform, _trackedObjects);
		if (template != null) {
			_modelCache[entry.ResourceName] = template;
		}
		return template;
	}

	/// <summary>
	/// Resolves an embedded <c>.glb</c> model and returns its first mesh with any root-relative
	/// node rotation, scale, and translation baked into the mesh vertices and normals.
	/// </summary>
	public Mesh LoadMesh(params string[] candidates) {
		if (PrefabRegistryHelper.IsHeadless) {
			return null;
		}
		EnsureIndexed();
		if (!ResolveEntry(candidates, ModelExtensions, out ResourceEntry entry)) {
			return null;
		}
		if (_bakedMeshCache.TryGetValue(entry.ResourceName, out Mesh cached) && cached != null) {
			return cached;
		}

		GameObject model = LoadModel(candidates);
		if (model == null) return null;
		return LoadBakedMesh(entry.ResourceName, model, model.GetComponentInChildren<MeshFilter>(true));
	}

	/// <summary>
	/// Resolves a specific named child mesh from a multi-object embedded <c>.glb</c> model
	/// with its root-relative node transform baked into the mesh vertices and normals.
	/// </summary>
	public Mesh LoadNamedMesh(string modelStem, string nodeName) {
		if (PrefabRegistryHelper.IsHeadless || string.IsNullOrEmpty(modelStem) || string.IsNullOrEmpty(nodeName)) {
			return null;
		}
		EnsureIndexed();
		if (!ResolveEntry(new[] { modelStem }, ModelExtensions, out ResourceEntry entry)) {
			return null;
		}

		string cacheKey = $"{entry.ResourceName}#{nodeName}";
		if (_bakedMeshCache.TryGetValue(cacheKey, out Mesh cached) && cached != null) {
			return cached;
		}

		GameObject model = LoadModel(modelStem);
		return LoadBakedMesh(cacheKey, model, FindNamedMeshFilter(model, nodeName));
	}

	private Mesh LoadBakedMesh(string cacheKey, GameObject model, MeshFilter mf) {
		if (model == null || mf == null || mf.sharedMesh == null) {
			return null;
		}
		Mesh mesh = GlbMeshTransformBaker.BakeToModelRoot(model.transform, mf.transform, mf.sharedMesh, out bool createdClone);
		if (createdClone) {
			_trackedObjects.Add(mesh);
		}
		_bakedMeshCache[cacheKey] = mesh;
		return mesh;
	}

	private static MeshFilter FindNamedMeshFilter(GameObject model, string nodeName) {
		if (model == null) {
			return null;
		}
		MeshFilter[] filters = model.GetComponentsInChildren<MeshFilter>(includeInactive: true);
		for (int i = 0; i < filters.Length; i++) {
			MeshFilter mf = filters[i];
			if (mf != null && mf.sharedMesh != null
				&& string.Equals(mf.gameObject.name, nodeName, StringComparison.OrdinalIgnoreCase)) {
				return mf;
			}
		}
		return null;
	}

	/// <summary>Loads and caches an embedded texture with default mipmap and GPU-only settings.</summary>
	public Texture2D LoadTexture(params string[] candidates) =>
		LoadTextureCore(mipChain: true, readable: false, linear: false, candidates);

	/// <summary>
	/// Loads and caches an embedded monochrome white-on-transparent icon PNG as a trilinear,
	/// mip-alpha-boosted <see cref="Sprite"/> owned by this pack (released on <see cref="Unload"/>).
	/// </summary>
	public Sprite LoadMonochromeIconSprite(
		string candidate,
		bool tightCrop = true,
		int padPixels = 3,
		byte alphaThreshold = 16
	) {
		if (PrefabRegistryHelper.IsHeadless || string.IsNullOrEmpty(candidate)) {
			return null;
		}
		EnsureIndexed();
		if (!ResolveEntry(new[] { candidate }, TextureExtensions, out ResourceEntry entry)) {
			return null;
		}
		string cacheKey = $"{entry.ResourceName}|{(tightCrop ? 1 : 0)}|{padPixels}|{alphaThreshold}";
		if (_iconSpriteCache.TryGetValue(cacheKey, out Sprite cached) && cached != null) {
			return cached;
		}

		byte[] bytes = ReadEmbeddedResource(_assembly, entry.ResourceName);
		Sprite sprite = PrefabTextureHelper.LoadMonochromeIconSprite(
			bytes,
			spriteName: entry.FileStem,
			pixelsPerUnit: 0f,
			tightCrop: tightCrop,
			padPixels: padPixels,
			alphaThreshold: alphaThreshold
		);
		if (sprite != null) {
			if (sprite.texture != null) {
				sprite.texture.hideFlags = HideFlags.HideAndDontSave;
				_trackedObjects.Add(sprite.texture);
			}
			_trackedObjects.Add(sprite);
			_iconSpriteCache[cacheKey] = sprite;
		}
		return sprite;
	}

	private Texture2D LoadTextureCore(bool mipChain, bool readable, bool linear, string[] candidates) {
		if (PrefabRegistryHelper.IsHeadless) {
			return null;
		}
		EnsureIndexed();
		if (!ResolveEntry(candidates, TextureExtensions, out ResourceEntry entry)) {
			return null;
		}

		string cacheKey = BuildTextureCacheKey(entry.ResourceName, mipChain, readable, linear);
		if (_textureCache.TryGetValue(cacheKey, out Texture2D cached) && cached != null) {
			return cached;
		}

		byte[] bytes = ReadEmbeddedResource(_assembly, entry.ResourceName);
		if (bytes == null || bytes.Length == 0) {
			return null;
		}

		Texture2D tex = DecodeTexture(entry, bytes, mipChain, readable, linear);
		if (tex != null) {
			tex.hideFlags = HideFlags.HideAndDontSave;
			_textureCache[cacheKey] = tex;
			_trackedObjects.Add(tex);
		}
		return tex;
	}

	private static string BuildTextureCacheKey(string resourceName, bool mipChain, bool readable, bool linear) {
		int flags = (mipChain ? 1 : 0) | (readable ? 2 : 0) | (linear ? 4 : 0);
		return $"{resourceName}|{flags}";
	}

	private static Texture2D DecodeTexture(ResourceEntry entry, byte[] bytes, bool mipChain, bool readable, bool linear) {
		if (string.Equals(entry.Extension, ".dds.gz", StringComparison.OrdinalIgnoreCase)
			|| string.Equals(entry.Extension, ".dds", StringComparison.OrdinalIgnoreCase)) {
			return DdsTextureLoader.LoadTexture(bytes, entry.FileStem, linear);
		}

		return GlbUnityMaterialBuilder.DecodePngTexture(bytes, entry.FileStem, mipChain, readable, linear);
	}

	/// <summary>
	/// Decodes and caches an embedded <c>.wav</c> (PCM or IMA-ADPCM) audio clip synchronously.
	/// </summary>
	public AudioClip LoadAudioClip(params string[] candidates) {
		if (PrefabRegistryHelper.IsHeadless) {
			return null;
		}
		EnsureIndexed();
		if (!ResolveEntry(candidates, AudioExtensions, out ResourceEntry entry)) {
			return null;
		}

		if (_audioCache.TryGetValue(entry.ResourceName, out AudioClip cached) && cached != null) {
			return cached;
		}

		byte[] bytes = ReadEmbeddedResource(_assembly, entry.ResourceName);
		if (bytes == null || bytes.Length == 0) {
			return null;
		}

		WavAudioData wav = WavAudioDecoder.Decode(bytes);
		int lengthSamples = wav.Samples.Length / wav.Channels;
		if (lengthSamples <= 0) {
			return null;
		}

		AudioClip clip = AudioClip.Create(entry.FileStem, lengthSamples, wav.Channels, wav.SampleRate, stream: false);
		clip.hideFlags = HideFlags.HideAndDontSave;
		clip.SetData(wav.Samples, 0);

		_audioCache[entry.ResourceName] = clip;
		_trackedObjects.Add(clip);
		return clip;
	}

	/// <summary>
	/// Destroys all cached models, meshes, materials, textures, and audio clips owned by this pack.
	/// </summary>
	public void Unload() {
		_modelCache.Clear();
		_bakedMeshCache.Clear();
		_textureCache.Clear();
		_iconSpriteCache.Clear();
		_audioCache.Clear();

		PrefabCacheCleanup.DestroyAndClear(_trackedObjects);
		PrefabCacheCleanup.DestroyAndNull(ref _templateHost);
	}

	private GameObject EnsureTemplateHost() {
		if (_templateHost != null) {
			return _templateHost;
		}
		_templateHost = new GameObject($"EmbeddedAssetPack_{_resourcePrefix.TrimEnd('.')}");
		_templateHost.hideFlags = HideFlags.HideAndDontSave;
		_templateHost.SetActive(false);
		return _templateHost;
	}

	private void EnsureIndexed() {
		if (_indexed) return;
		_indexed = true;
		if (_assembly == null) return;

		string[] names = _assembly.GetManifestResourceNames();
		for (int i = 0; i < names.Length; i++) {
			string resName = names[i];
			if (!string.IsNullOrEmpty(_resourcePrefix)
				&& !resName.StartsWith(_resourcePrefix, StringComparison.OrdinalIgnoreCase)) {
				continue;
			}

			string rel = !string.IsNullOrEmpty(_resourcePrefix)
				? resName.Substring(_resourcePrefix.Length)
				: resName;
			string norm = NormalizePath(rel);
			string ext = DetectExtension(norm);
			string stemPath = ext.Length > 0 ? norm.Substring(0, norm.Length - ext.Length) : norm;
			int lastSlash = stemPath.LastIndexOf('/');
			string fileStem = lastSlash >= 0 ? stemPath.Substring(lastSlash + 1) : stemPath;

			_entries.Add(new ResourceEntry(resName, norm, stemPath, fileStem, ext));
		}
	}

	private bool ResolveEntry(string[] candidates, string[] preferredExtensions, out ResourceEntry matched) {
		matched = default;
		if (candidates == null || candidates.Length == 0 || _entries.Count == 0) {
			return false;
		}

		// When preferredExtensions is provided, iterate in priority order (e.g. .dds.gz before .dds before .png).
		if (preferredExtensions != null && preferredExtensions.Length > 0) {
			for (int e = 0; e < preferredExtensions.Length; e++) {
				string ext = preferredExtensions[e];
				if (MatchCandidates(candidates, ext, out matched)) {
					return true;
				}
			}
			return false;
		}

		return MatchCandidates(candidates, requiredExtension: null, out matched);
	}

	private bool MatchCandidates(string[] candidates, string requiredExtension, out ResourceEntry matched) {
		matched = default;
		for (int c = 0; c < candidates.Length; c++) {
			string raw = candidates[c];
			if (string.IsNullOrEmpty(raw)) continue;

			string norm = NormalizeCandidate(raw);
			string stem = StripKnownExtension(norm);
			int lastSlash = stem.LastIndexOf('/');
			string bareStem = lastSlash >= 0 ? stem.Substring(lastSlash + 1) : stem;

			if (TryMatchExact(norm, stem, requiredExtension, out matched)
				|| TryMatchFileStem(bareStem, requiredExtension, out matched)) {
				return true;
			}
		}
		return false;
	}

	private bool TryMatchExact(string norm, string stem, string requiredExtension, out ResourceEntry matched) {
		for (int i = 0; i < _entries.Count; i++) {
			ResourceEntry entry = _entries[i];
			if (!MatchesExtension(entry, requiredExtension)) continue;
			if (string.Equals(entry.NormalizedRelativePath, norm, StringComparison.OrdinalIgnoreCase)
				|| string.Equals(entry.StemPath, stem, StringComparison.OrdinalIgnoreCase)) {
				matched = entry;
				return true;
			}
		}
		matched = default;
		return false;
	}

	private bool TryMatchFileStem(string bareStem, string requiredExtension, out ResourceEntry matched) {
		for (int i = 0; i < _entries.Count; i++) {
			ResourceEntry entry = _entries[i];
			if (!MatchesExtension(entry, requiredExtension)) continue;
			if (string.Equals(entry.FileStem, bareStem, StringComparison.OrdinalIgnoreCase)) {
				matched = entry;
				return true;
			}
		}
		matched = default;
		return false;
	}

	private static bool MatchesExtension(ResourceEntry entry, string requiredExtension) =>
		requiredExtension == null || string.Equals(entry.Extension, requiredExtension, StringComparison.OrdinalIgnoreCase);

	private static string NormalizePath(string path) =>
		path.Replace('\\', '/').TrimStart('/');

	private static string NormalizeCandidate(string candidate) {
		string norm = NormalizePath(candidate);
		if (norm.StartsWith("assets/", StringComparison.OrdinalIgnoreCase)) {
			norm = norm.Substring("assets/".Length);
		}
		return norm;
	}

	private static string DetectExtension(string path) {
		for (int i = 0; i < StrippableExtensions.Length; i++) {
			if (path.EndsWith(StrippableExtensions[i], StringComparison.OrdinalIgnoreCase)) {
				return StrippableExtensions[i];
			}
		}
		int dot = path.LastIndexOf('.');
		int slash = path.LastIndexOf('/');
		return dot > slash ? path.Substring(dot).ToLowerInvariant() : string.Empty;
	}

	private static string StripKnownExtension(string path) {
		for (int i = 0; i < StrippableExtensions.Length; i++) {
			if (path.EndsWith(StrippableExtensions[i], StringComparison.OrdinalIgnoreCase)) {
				return path.Substring(0, path.Length - StrippableExtensions[i].Length);
			}
		}
		return path;
	}
}

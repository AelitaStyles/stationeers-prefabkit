// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Stationeers.PrefabKit;

/// <summary>
/// Unity-free embedded asset pack loading <c>.glb</c> models, <c>.dds.gz</c>/<c>.dds</c>/<c>.png</c>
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
	private readonly Dictionary<string, Texture2D> _textureCache = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, AudioClip> _audioCache = new(StringComparer.OrdinalIgnoreCase);
	private readonly List<Object> _trackedObjects = new();

	private GameObject _templateHost;
	private bool _indexed;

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
		_resourcePrefix = !string.IsNullOrEmpty(resourcePrefix)
			? resourcePrefix
			: (assembly != null ? assembly.GetName().Name + ".Assets." : string.Empty);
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

		byte[] bytes = EmbeddedBundleLoader.ReadEmbeddedResource(_assembly, entry.ResourceName);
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
	/// Resolves an embedded <c>.glb</c> model and returns its first <see cref="MeshFilter.sharedMesh"/>.
	/// </summary>
	public Mesh LoadMesh(params string[] candidates) {
		GameObject model = LoadModel(candidates);
		if (model == null) return null;
		MeshFilter mf = model.GetComponentInChildren<MeshFilter>(true);
		return mf != null ? mf.sharedMesh : null;
	}

	/// <summary>
	/// Loads and caches an embedded texture, preferring pre-compressed <c>.dds.gz</c>/<c>.dds</c>
	/// and falling back to <c>.png</c> (with runtime DXT compression when <paramref name="readable"/> is <c>false</c>).
	/// </summary>
	public Texture2D LoadTexture(bool mipChain = true, bool readable = false, params string[] candidates) {
		if (PrefabRegistryHelper.IsHeadless) {
			return null;
		}
		EnsureIndexed();
		if (!ResolveEntry(candidates, TextureExtensions, out ResourceEntry entry)) {
			return null;
		}

		string cacheKey = $"{entry.ResourceName}|{(mipChain ? '1' : '0')}|{(readable ? '1' : '0')}";
		if (_textureCache.TryGetValue(cacheKey, out Texture2D cached) && cached != null) {
			return cached;
		}

		byte[] bytes = EmbeddedBundleLoader.ReadEmbeddedResource(_assembly, entry.ResourceName);
		if (bytes == null || bytes.Length == 0) {
			return null;
		}

		Texture2D tex;
		if (entry.Extension == ".dds.gz" || entry.Extension == ".dds") {
			tex = DdsTextureLoader.LoadTexture(bytes, entry.FileStem);
		} else {
			tex = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain) {
				name = entry.FileStem
			};
			if (!ImageConversion.LoadImage(tex, bytes, markNonReadable: false)) {
				Object.Destroy(tex);
				return null;
			}
			if (!readable && (tex.width & 3) == 0 && (tex.height & 3) == 0) {
				tex.Compress(highQuality: true);
			}
			tex.Apply(updateMipmaps: mipChain, makeNoLongerReadable: !readable);
		}

		if (tex != null) {
			tex.hideFlags = HideFlags.HideAndDontSave;
			_textureCache[cacheKey] = tex;
			_trackedObjects.Add(tex);
		}
		return tex;
	}

	/// <summary>Loads and caches an embedded texture with default mipmap and GPU-only settings.</summary>
	public Texture2D LoadTexture(params string[] candidates) =>
		LoadTexture(mipChain: true, readable: false, candidates);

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

		byte[] bytes = EmbeddedBundleLoader.ReadEmbeddedResource(_assembly, entry.ResourceName);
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
		_textureCache.Clear();
		_audioCache.Clear();

		for (int i = _trackedObjects.Count - 1; i >= 0; i--) {
			if (_trackedObjects[i] != null) {
				Object.Destroy(_trackedObjects[i]);
			}
		}
		_trackedObjects.Clear();

		if (_templateHost != null) {
			Object.Destroy(_templateHost);
			_templateHost = null;
		}
	}

	internal bool TryResolveResourceName(string[] candidates, string[] preferredExtensions, out string resourceName) {
		EnsureIndexed();
		if (ResolveEntry(candidates, preferredExtensions, out ResourceEntry entry)) {
			resourceName = entry.ResourceName;
			return true;
		}
		resourceName = null;
		return false;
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

			// Pass 1: exact relative path or stem path match.
			for (int i = 0; i < _entries.Count; i++) {
				ResourceEntry entry = _entries[i];
				if (requiredExtension != null && !string.Equals(entry.Extension, requiredExtension, StringComparison.OrdinalIgnoreCase)) {
					continue;
				}
				if (string.Equals(entry.NormalizedRelativePath, norm, StringComparison.OrdinalIgnoreCase)
					|| string.Equals(entry.StemPath, stem, StringComparison.OrdinalIgnoreCase)) {
					matched = entry;
					return true;
				}
			}

			// Pass 2: case-insensitive filename stem match.
			for (int i = 0; i < _entries.Count; i++) {
				ResourceEntry entry = _entries[i];
				if (requiredExtension != null && !string.Equals(entry.Extension, requiredExtension, StringComparison.OrdinalIgnoreCase)) {
					continue;
				}
				if (string.Equals(entry.FileStem, bareStem, StringComparison.OrdinalIgnoreCase)) {
					matched = entry;
					return true;
				}
			}
		}
		return false;
	}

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

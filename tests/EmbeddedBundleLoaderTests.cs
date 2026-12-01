// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System.Reflection;
using System.Text;
using UnityEngine;
using Xunit;

namespace Stationeers.PrefabKit.Tests;

public sealed class EmbeddedBundleLoaderTests {
	private const string SampleResourceName = "StationeersPrefabKit.Tests.Fixtures.sample-resource.txt";

	[Fact]
	public void ReadEmbeddedResource_ExistingResource_ReturnsExactBytes() {
		Assembly asm = typeof(EmbeddedBundleLoaderTests).Assembly;

		byte[] data = EmbeddedBundleLoader.ReadEmbeddedResource(asm, SampleResourceName);

		Assert.NotNull(data);
		Assert.Equal("PrefabKitEmbeddedFixture", Encoding.UTF8.GetString(data));
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("StationeersPrefabKit.Tests.Fixtures.does-not-exist.bin")]
	public void ReadEmbeddedResource_MissingOrInvalidName_ReturnsNull(string resourceName) {
		Assembly asm = typeof(EmbeddedBundleLoaderTests).Assembly;

		Assert.Null(EmbeddedBundleLoader.ReadEmbeddedResource(asm, resourceName));
		Assert.Null(EmbeddedBundleLoader.ReadEmbeddedResource(null, SampleResourceName));
	}

	[Fact]
	public void LoadEmbedded_ReturnsAlreadyLoadedBundleCaseInsensitively() {
		AssetBundle.LoadedBundles.Clear();
		AssetBundle.LoadFromMemoryHandler = null;
		AssetBundle existing = new() { name = "SprayerMkII.Assets" };
		AssetBundle.LoadedBundles.Add(existing);

		AssetBundle loaded = EmbeddedBundleLoader.LoadEmbedded(
			typeof(EmbeddedBundleLoaderTests).Assembly,
			"sprayermkii.assets",
			SampleResourceName
		);

		Assert.Same(existing, loaded);
	}

	[Fact]
	public void LoadEmbedded_NotLoaded_ReadsResourceAndCallsLoadFromMemory() {
		AssetBundle.LoadedBundles.Clear();
		byte[] received = null;
		AssetBundle created = new() { name = "FreshBundle" };
		AssetBundle.LoadFromMemoryHandler = bytes => {
			received = bytes;
			return created;
		};

		AssetBundle loaded = EmbeddedBundleLoader.LoadEmbedded(
			typeof(EmbeddedBundleLoaderTests).Assembly,
			"nonexistent",
			SampleResourceName
		);

		Assert.Same(created, loaded);
		Assert.NotNull(received);
		Assert.Equal("PrefabKitEmbeddedFixture", Encoding.UTF8.GetString(received));
	}

	[Fact]
	public void FindAssetByNames_PrefersDirectMatchThenCaseInsensitiveFilename() {
		GameObject directObj = new() { name = "DirectHit" };
		GameObject pathObj = new() { name = "PathHit" };
		AssetBundle bundle = new();
		bundle.Assets["DirectModel"] = directObj;
		bundle.Assets["assets/prefabs/SprayerMkII.prefab"] = pathObj;

		Assert.Same(directObj, EmbeddedBundleLoader.FindAssetByNames(bundle, "", "DirectModel", "SprayerMkII"));
		Assert.Same(pathObj, EmbeddedBundleLoader.FindAssetByNames(bundle, "missing", "sprayermkii"));
		Assert.Null(EmbeddedBundleLoader.FindAssetByNames(bundle, "missing"));
		Assert.Null(EmbeddedBundleLoader.FindAssetByNames(null, "DirectModel"));
		Assert.Null(EmbeddedBundleLoader.FindAssetByNames(bundle));
	}
}

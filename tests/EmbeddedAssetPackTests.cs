// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System.Reflection;
using System.Text;
using Xunit;

namespace Stationeers.PrefabKit.Tests;

public sealed class EmbeddedAssetPackTests {
	private const string SampleResourceName = "StationeersPrefabKit.Tests.Fixtures.sample-resource.txt";

	[Fact]
	public void ReadEmbeddedResource_ExistingResource_ReturnsExactBytes() {
		Assembly asm = typeof(EmbeddedAssetPackTests).Assembly;

		byte[] data = EmbeddedAssetPack.ReadEmbeddedResource(asm, SampleResourceName);

		Assert.NotNull(data);
		Assert.Equal("PrefabKitEmbeddedFixture", Encoding.UTF8.GetString(data));
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("StationeersPrefabKit.Tests.Fixtures.does-not-exist.bin")]
	public void ReadEmbeddedResource_MissingOrInvalidName_ReturnsNull(string resourceName) {
		Assembly asm = typeof(EmbeddedAssetPackTests).Assembly;

		Assert.Null(EmbeddedAssetPack.ReadEmbeddedResource(asm, resourceName));
		Assert.Null(EmbeddedAssetPack.ReadEmbeddedResource(null, SampleResourceName));
	}

	[Fact]
	public void HasAsset_MatchesEmbeddedFixtureByStemOrRelativePath() {
		EmbeddedAssetPack pack = new(
			Assembly.GetExecutingAssembly(),
			resourcePrefix: "StationeersPrefabKit.Tests.Fixtures."
		);

		Assert.True(pack.HasAsset("sample-resource"));
		Assert.True(pack.HasAsset("SAMPLE-RESOURCE.txt"));
		Assert.False(pack.HasAsset("does-not-exist"));
	}

	[Fact]
	public void LoadMethods_ReturnNullWhenHeadless() {
		PrefabRegistryHelper.IsHeadless = true;
		try {
			EmbeddedAssetPack pack = new(
				Assembly.GetExecutingAssembly(),
				resourcePrefix: "StationeersPrefabKit.Tests.Fixtures."
			);

			Assert.Null(pack.LoadModel("sample-resource"));
			Assert.Null(pack.LoadMesh("sample-resource"));
			Assert.Null(pack.LoadTexture("sample-resource"));
			Assert.Null(pack.LoadAudioClip("sample-resource"));
		} finally {
			PrefabRegistryHelper.IsHeadless = false;
		}
	}
}

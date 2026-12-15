// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System.Reflection;
using Xunit;

namespace Stationeers.PrefabKit.Tests;

public sealed class EmbeddedAssetPackTests {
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

# Stationeers Prefab Kit

Zero-dependency source package for Stationeers BepInEx / StationeersLaunchPad mods providing reusable, headless-safe prefab cloning, registration, off-screen 3D thumbnail rendering, embedded AssetBundle loading, texture/recolour utilities, and localisation helpers.

## Usage
Import in your mod's `.csproj`:
```xml
<Import Project="../stationeers-prefabkit/StationeersPrefabKit.props" />
```

Call `PrefabThumbnailRenderer.Reset()` and `PrefabTextureHelper.Reset()` in your `Prefab.Clear` postfix to dispose tracked runtime assets.

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md). AI tools are used for C# coding assistance only; design, review, and in-game testing are human-led. No AI-generated art, models, or audio.

## Licence

[MIT License](LICENSE).

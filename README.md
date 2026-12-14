# Stationeers Prefab Kit

Zero-dependency source package for Stationeers BepInEx / StationeersLaunchPad mods providing reusable, headless-safe prefab cloning, registration, off-screen 3D thumbnail rendering, embedded AssetBundle loading, texture/recolour utilities, and localisation helpers.

## Usage

Import in your mod's `.csproj`:
```xml
<Import Project="../stationeers-prefabkit/StationeersPrefabKit.props" />
```

Call `PrefabCloneHelper.Reset()` in your `Prefab.Clear` postfix (or `ModLifecycle.OnClearPrefabs`) to dispose tracked runtime textures, thumbnails, and mesh caches.

## Modules

- **`PrefabCloneHelper`** (`src/PrefabCloneHelper.cs`): Dormant prefab cloning (`CloneDormant`, `CloneDormantWithSwap<TSource, TTarget>` with shared-field copy and `Interactables`/`Slots` parent rebinding), `CloneAndRegister`, and unified `Reset()`.
- **`PrefabRegistryHelper`** (`src/PrefabRegistryHelper.cs`): `RegisterCraftableDynamicThing`, `RegisterStructurePrefab`, `RegisterSourcePrefab`, `CloneKit`, `InputPrefabs` entry/thumbnail sync, `StripMeshComponents` (with exclusion predicate and LOD stripping), build-state visual/renderer helpers, constructable kit helpers (`AttachConstructable`, `DetachConstructable`, `MergeConstructables`), and mesh/child inspection (`FindChildByNames`, `FindRendererByChildNames`, `MeasureSubmeshUvAspect`).
- **`EmbeddedBundleLoader` & `EmbeddedBundleHandle`** (`src/EmbeddedBundleLoader.cs`): Embedded resource reading, cached/CAB-safe AssetBundle loading with sentinel asset lookup and ownership-safe unloading, asset lookup (`FindAssetByNames`), and `LoadMesh`.
- **`PrefabLocalization`** (`src/PrefabLocalization.cs`, `PrefabLocalization.Harmony.cs`): Thing and slot localisation registration that automatically reapplies cached entries whenever Stationeers reloads XML language files.
- **`PrefabRecipeHelper`** (`src/PrefabRecipeHelper.cs`): Safe fabricator recipe injection (`TryInjectRecipe` / `InjectRecipe`).
- **`PrefabMaterialHelper` & `PrefabTextureHelper`** (`src/PrefabMaterialHelper.cs`, `src/PrefabTextureHelper.cs`, `src/PrefabTextureHelper.Sprites.cs`): Vanilla shader resolution/rebinding, cutout decal materials, HSV PCB accent recolouring, emission helpers, and headless-safe PNG/JPEG-to-`Sprite` loading (`LoadPngSprite`, `LoadPngSpriteFromFile`).
- **`PrefabThumbnailRenderer`** (`src/PrefabThumbnailRenderer.cs`): Off-screen 3D icon rendering and `InputPrefabs` thumbnail synchronisation.
- **`StandaloneCircuitboardHelper`** (`src/StandaloneCircuitboardHelper.cs`): Suppresses vanilla `GasDisplay` / `Circuitboard` / `Motherboard` logic for custom standalone Console circuitboards.

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md). AI tools are used for C# coding assistance only; design, review, and in-game testing are human-led. No AI-generated art, models, or audio.

## Licence

[MIT License](LICENSE).

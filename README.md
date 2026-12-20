# Stationeers Prefab Kit

Source-only MSBuild package for Stationeers BepInEx / StationeersLaunchPad mods: headless-safe prefab cloning, registration, kit retirement, localisation, Stationpedia pages, recipes, embedded assets, materials, clothing, mesh repair, and off-screen 3D thumbnails.

## Usage

Import in your mod's `.csproj`:
```xml
<Import Project="../stationeers-prefabkit/StationeersPrefabKit.props" />
```

Call `PrefabCloneHelper.Reset()` in a `Prefab.Clear` postfix (or `ModLifecycle.OnClearPrefabs`) to dispose tracked textures, thumbnails, and mesh caches.

## Modules

- **`PrefabCloneHelper`** (`src/PrefabCloneHelper.cs`): Dormant cloning (`CloneDormant`, `CloneDormantWithSwap<TSource, TTarget>` with shared-field copy and `Interactables`/`Slots` parent rebinding), `CloneAndRegister`, and unified `Reset()`.
- **`PrefabRegistryHelper`** (`src/PrefabRegistryHelper.cs`): `RegisterCraftableDynamicThing`, `RegisterStructurePrefab`, `RegisterSourcePrefab`, `CloneKit`, `InputPrefabs` sync, `StripMeshComponents` (with exclusion predicate and LOD stripping), build-state/renderer setup, constructable kit helpers (`AttachConstructable`, `DetachConstructable`, `MergeConstructables`), bounds fitting, and mesh/child inspection (`FindChildByNames`, `FindRendererByChildNames`, `MeasureSubmeshUvAspect`).
- **`PrefabKitRetirer`** (`src/PrefabKitRetirer.cs`): Retires superseded kits and prefabs from spawn menus, fabricators, and Stationpedia while preserving save compatibility.
- **`EmbeddedAssetPack`** (`src/Assets/EmbeddedAssetPack.cs`): Embedded resource reading (`ReadEmbeddedResource`) and cached loading of `.glb.gz`/`.glb` models and baked meshes, `.dds.gz`/`.dds`/`.png` textures, and `.wav` (PCM or IMA-ADPCM) audio clips.
- **`PrefabLocalization`** (`src/PrefabLocalization.cs`, `PrefabLocalization.Harmony.cs`): Thing and slot localisation; reapplies cached entries on XML language reload.
- **`PrefabStationpedia`** (`src/PrefabStationpedia.cs`): Declarative custom Stationpedia guide, lore, and filtered pages; reapplies on `Stationpedia.Regenerate`.
- **`PrefabRecipeHelper`** (`src/PrefabRecipeHelper.cs`): Duplicate-guarded fabricator recipe injection (`TryInjectRecipe`, `InjectRecipe`).
- **`PrefabMaterialHelper`, `PrefabSurfaceHelper`, `MaterialVariantCache<TKey>` & `PrefabTextureHelper`** (`src/PrefabMaterialHelper.cs`, `src/PrefabSurfaceHelper.cs`, `src/MaterialVariantCache.cs`, `src/PrefabTextureHelper.cs`, `src/PrefabTextureHelper.Sprites.cs`): Vanilla shader resolution/rebinding, surface and cutout decal materials, material variant caching, HSV PCB accent recolouring, emission control, and headless-safe PNG/JPEG/monochrome `Sprite` loading (`LoadPngSprite`, `LoadMonochromeIconSprite`, `LoadPngSpriteFromFile`).
- **`PrefabClothingHelper`, `PrefabMeshNormalRepair`, `SwatchPaletteSampler` & `PrefabCacheCleanup`**: Equipment/worn clothing re-texturing, mesh normal repair, 4x4 `ColorSwatch` sampling, and cache disposal helpers.
- **`PrefabThumbnailRenderer`** (`src/PrefabThumbnailRenderer.cs`): Off-screen 3D icon rendering and `InputPrefabs` thumbnail sync.
- **`StandaloneCircuitboardHelper`** (`src/StandaloneCircuitboardHelper.cs`): Suppresses vanilla `GasDisplay` / `Circuitboard` / `Motherboard` logic for custom standalone Console circuitboards.

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md). AI tools are used for C# coding assistance only; design, review, and in-game testing are human-led. No AI-generated art, models, or audio.

## Licence

[MIT License](LICENSE).

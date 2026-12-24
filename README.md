# Stationeers Prefab Kit

Source-only MSBuild package for Stationeers BepInEx / StationeersLaunchPad mods: headless-safe prefab cloning, registration, kit retirement, localisation, Stationpedia pages, recipes, embedded assets, materials, clothing, mesh repair, and off-screen 3D thumbnails.

## Usage

Import in your mod's `.csproj`:
```xml
<Import Project="../stationeers-prefabkit/StationeersPrefabKit.props" />
```

Call `PrefabCloneHelper.Reset()` in a `Prefab.Clear` postfix (or `ModLifecycle.OnClearPrefabs`) to dispose tracked textures, thumbnails, and mesh caches.

## Modules

- **`Assets/`** (`EmbeddedAssetPack`, `GlbDataParser`, `GlbMeshTransformBaker`, `GlbUnityBuilder`, `DdsTextureLoader`, `WavAudioDecoder`, `MinimalJson`, `BinaryAssetHelper`): Embedded resource reading (`ReadEmbeddedResource`) and cached loading of `.glb.gz`/`.glb` models and baked meshes, `.dds.gz`/`.dds`/`.png` textures, and `.wav` (PCM or IMA-ADPCM) audio clips.
- **`Cloning/`** (`PrefabCloneHelper`, `PrefabRegistryHelper`, `PrefabRegistrationCore`, `PrefabStructureHelper`, `PrefabGeometryHelper`): Dormant cloning (`CloneDormant`, `CloneDormantWithSwap<TSource, TTarget>`), `CloneAndRegister`, craftable/structure/kit registration, constructable kit helpers, bounds fitting, and unified `Reset()`.
- **`Materials/`** (`PrefabMaterialHelper`, `PrefabGlossyMaterialHelper`, `BundleModelHelper`, `PrefabSurfaceHelper`, `MaterialVariantCache<TKey>`, `MaterialTintHelper`, `PrefabSwatchHelper`, `PrefabTextureHelper`, `SwatchPaletteSampler`): Vanilla shader resolution/rebinding, glossy/emissive/surface/cutout materials, material variant caching, HSV PCB accent recolouring, 4x4 `ColorSwatch` sampling, and headless-safe PNG/monochrome `Sprite` loading.
- **`Meshes/`** (`PrefabMeshNormalRepair`, `MeshPlaneSplitter`, `PrefabMeshOverrideHelper`, `PrefabWorldUvHelper`): Mesh normal repair, Z-plane submesh splitting, live mesh overrides, paintable renderer registration, and world-aligned box UV projection.
- **`LogicUnits/`** (`LogicUnitPrefabBuilder`, `LogicUnitFaceLayout`, `LogicUnitVectorFont`, `LogicUnitHousingMeshBuilder`, `LogicUnitBlueprintBuilder`, `LogicUnitConnectionWiring`): Programmatic `LogicUnitBase` prefabs with vector-font faceplate titles and labelled screw terminals.
- **`Prefabs/`** (`CircuitboardPrefabRegistrar`, `StandaloneCircuitboardHelper`, `FirmwareDiskPrefabHelper`, `PrefabClothingHelper`, `PrefabSlotHelper`): Standalone console circuitboard registration (with lazy Harmony patching), firmware disk prefabs, worn clothing re-texturing, and storage slots/hinged doors.
- **`Metadata/`** (`PrefabRecipeHelper`, `PrefabKitRetirer`, `PrefabLocalization`, `PrefabStationpedia`, `TraderRegistrationHelper`): Duplicate-guarded fabricator and chemistry station recipe injection (`TryInjectRecipe`, `TryInjectItemRecipe`), kit retirement, auto-reapplied localisation, Stationpedia pages, and trader catalogue registration.
- **`Thumbnails/`** (`PrefabThumbnailRenderer`, `ThumbnailRenderPipeline`, `PrefabCacheCleanup`): Off-screen 3D icon rendering, `InputPrefabs` thumbnail sync, and cache disposal helpers.

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md). AI tools are used for C# coding assistance only; design, review, and in-game testing are human-led. No AI-generated art, models, or audio.

## Licence

[MIT Licence](LICENSE).

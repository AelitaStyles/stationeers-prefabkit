# Stationeers Prefab Kit Agent Notes

## Structure & Consumption
- Source-only MSBuild `.props` package (`StationeersPrefabKit.props`); compiles `src/**/*.cs` with `LinkBase="StationeersPrefabKit"` directly into consuming mods' assemblies with zero extra runtime DLLs or BepInEx dependency collisions.
- Layout under `src/`:
  - `Assets/`: `EmbeddedAssetPack` (`.glb.gz`/`.glb`, `.dds.gz`/`.dds`/`.png`, `.wav`), `GlbDataParser`, `GlbMeshTransformBaker`, `GlbUnityBuilder`, `DdsTextureLoader`, `WavAudioDecoder`, `MinimalJson`, `BinaryAssetHelper`.
  - `Cloning/`: `PrefabCloneHelper` (`CloneDormant`, `CloneDormantWithSwap<TSource, TTarget>`, `CloneAndRegister`, `Reset`), `PrefabRegistryHelper`, `PrefabRegistrationCore`, `PrefabStructureHelper`, `PrefabGeometryHelper`.
  - `Materials/`: `PrefabMaterialHelper`, `PrefabGlossyMaterialHelper`, `BundleModelHelper`, `PrefabSurfaceHelper`, `MaterialVariantCache<TKey>`, `MaterialTintHelper`, `PrefabSwatchHelper`, `PrefabTextureHelper`, `SwatchPaletteSampler`.
  - `Meshes/`: `PrefabMeshNormalRepair`, `MeshPlaneSplitter`, `PrefabMeshOverrideHelper`, `PrefabWorldUvHelper`, `OdaBannerMeshHelper`.
  - `LogicUnits/`: `LogicUnitPrefabBuilder`, `LogicUnitFaceLayout`, `LogicUnitVectorFont`, `LogicUnitHousingMeshBuilder`, `LogicUnitBlueprintBuilder`, `LogicUnitConnectionWiring`.
  - `Prefabs/`: `CircuitboardPrefabRegistrar`, `StandaloneCircuitboardHelper` (lazily patched on first `Register`, unpatched via `Shutdown()`), `FirmwareDiskPrefabHelper`, `PrefabClothingHelper`, `PrefabSlotHelper`.
  - `Metadata/`: `PrefabRecipeHelper` (`TryInjectRecipe`, `TryInjectItemRecipe`), `PrefabKitRetirer`, `PrefabLocalization`, `PrefabLocalizationReloadPatch`, `PrefabStationpedia`, `TraderRegistrationHelper`.
  - `Thumbnails/`: `PrefabThumbnailRenderer`, `ThumbnailRenderPipeline`, `PrefabCacheCleanup`.

## Design Invariants
- Target `net48` with `LangVersion latest`; avoid nullable reference type syntax or .NET 5+ APIs so any Stationeers mod project can import it cleanly.
- Guard all thumbnail rendering, materials, textures, and embedded asset visuals with `GameManager.IsBatchMode` for headless servers.
- Always clone prefabs under an inactive temporary parent while keeping the clone itself `activeSelf == true` (matching vanilla; `activeSelf == false` skips `Awake()` on spawned instances).
- Consuming mods must call `PrefabCloneHelper.Reset()` in their `Prefab.Clear` postfix (or `ModLifecycle.OnClearPrefabs`) to dispose tracked thumbnails, textures, and mesh caches, and call `Unload()` on any `EmbeddedAssetPack` instances on plugin shutdown.

## Conventions
- Tabs, file-scoped namespace `Stationeers.PrefabKit`, `// SPDX-License-Identifier: MIT` header on `.cs` files, British English in comments/docs, concise XML `<summary>` docs on all public types and members.

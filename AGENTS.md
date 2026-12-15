# Stationeers Prefab Kit Agent Notes

## Structure & Consumption
- Source-only MSBuild `.props` package (`StationeersPrefabKit.props`); compiles `src/**/*.cs` with `LinkBase="StationeersPrefabKit"` directly into consuming mods' assemblies with zero extra runtime DLLs or BepInEx dependency collisions.
- Modules: `PrefabCloneHelper` (`CloneDormant`, `CloneDormantWithSwap<TSource, TTarget>`, `CloneAndRegister`, `Reset`), `PrefabRegistryHelper` (WorldManager, Prefab, Structure, DynamicThing, InputPrefabs registration, constructable helpers, `StripMeshComponents`, mesh/child inspection), `PrefabRecipeHelper` (fabricator recipe registration + `GenerateRecipieList()`), `PrefabThumbnailRenderer` (off-screen 3D icon rendering), `PrefabMaterialHelper` (vanilla shader resolution, material setup, `InstantiateBundleModel`), `PrefabTextureHelper` (pixel-level recolouring + `LoadPngSprite` / `LoadPngSpriteFromFile`), `EmbeddedBundleLoader` / `EmbeddedBundleHandle` (managed CAB-safe AssetBundle handle + `LoadMesh`), `PrefabLocalization` (auto-reapplied on XML language reloads via `PrefabLocalization.Harmony.cs`), `PrefabStationpedia` (declarative custom Guides/Lore pages auto-reapplied on `Stationpedia.Regenerate`), and `StandaloneCircuitboardHelper`.

## Design Invariants
- Target `net48` with `LangVersion latest`; avoid nullable reference type syntax or .NET 5+ APIs so any Stationeers mod project can import it cleanly.
- Guard all thumbnail rendering, materials, textures, and AssetBundle visuals with `GameManager.IsBatchMode` for headless servers.
- Always clone prefabs under an inactive temporary parent while keeping the clone itself `activeSelf == true` (matching vanilla; `activeSelf == false` skips `Awake()` on spawned instances).
- Consuming mods must call `PrefabCloneHelper.Reset()` in their `Prefab.Clear` postfix (or `ModLifecycle.OnClearPrefabs`) to dispose tracked thumbnails, textures, and mesh caches, and unload any `EmbeddedBundleHandle` instances on plugin shutdown.

## Conventions
- Tabs, file-scoped namespace `Stationeers.PrefabKit`, `// SPDX-License-Identifier: MIT` header on `.cs` files, British English in comments/docs, concise XML `<summary>` docs on all public types and members.

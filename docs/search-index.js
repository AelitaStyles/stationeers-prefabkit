/* Auto-generated static search index for local file:// and GitHub Pages docs. */
window.DOCS_INDEX = [
	{
		"title": "Classes",
		"page": "Overview",
		"href": "./index.html#classes",
		"summary": ""
	},
	{
		"title": "Installation",
		"page": "Overview",
		"href": "./index.html#installation",
		"summary": "Clone stationeers-prefabkit beside your mod repository (e.g. ../stationeers-prefabkit) and import StationeersPrefabKit.props in…"
	},
	{
		"title": "Quick start",
		"page": "Overview",
		"href": "./index.html#quick-start",
		"summary": "Clone a vanilla circuitboard, shift its PCB hue, render a 3D thumbnail, register localisation, inject an Electronics Printer…"
	},
	{
		"title": "Stationeers invariants",
		"page": "Overview",
		"href": "./index.html#invariants",
		"summary": "Call PrefabCloneHelper.Reset() in a Prefab.Clear postfix (or ModLifecycle.OnClearPrefabs) to dispose tracked assets across…"
	},
	{
		"title": "PrefabCloneHelper",
		"page": "Prefabs",
		"href": "./prefabs.html#prefab-clone-helper",
		"summary": "Clones a vanilla DynamicThing under Prefab.PrefabsGameObject, applies optional PCB HSV accent recolouring and a 3D thumbnail on…"
	},
	{
		"title": "CloneDormant<T>(T source, string prefabName, Action<T> configure = null) where T : Thing",
		"page": "Prefabs · PrefabCloneHelper",
		"href": "./prefabs.html#prefab-clone-helper",
		"summary": "Clones source under an inactive temporary parent so Awake() stays dormant during configure, keeping activeSelf matching vanilla…"
	},
	{
		"title": "CloneDormantWithSwap<TSource, TTarget>(TSource source, string prefabName, Action<TTarget> configure = null) where TSource : Thing where TTarget : Thing",
		"page": "Prefabs · PrefabCloneHelper",
		"href": "./prefabs.html#prefab-clone-helper",
		"summary": "Dormant-clones source, adds TTarget, copies all shared instance fields up the common base hierarchy, rebinds…"
	},
	{
		"title": "CloneAndRegister<T>(string sourceName, string prefabName, int prefabHash, string displayName, float? targetAccentHue, string thumbnailName, out Sprite generatedThumbnail, Action<T> configure = null, MachineTier tier = MachineTier.TierOne, Vector3? thumbnailViewDir = null, float thumbnailRollDeg = 0f, int thumbnailSize = 256) where T : DynamicThing",
		"page": "Prefabs · PrefabCloneHelper",
		"href": "./prefabs.html#prefab-clone-helper",
		"summary": "Finds sourceName via Prefab.Find<T>, dormant-clones under Prefab.PrefabsGameObject, sets PrefabHash and CustomName, and runs…"
	},
	{
		"title": "EnsureInputPrefabsEntry(DynamicThing prefab, Sprite thumbnail)",
		"page": "Prefabs · PrefabCloneHelper",
		"href": "./prefabs.html#prefab-clone-helper",
		"summary": "Forwards to PrefabRegistryHelper.EnsureInputPrefabsEntry to add a PrefabReference to the fabricator UI list if already built."
	},
	{
		"title": "SyncThumbnail(int prefabHash, Sprite thumbnail)",
		"page": "Prefabs · PrefabCloneHelper",
		"href": "./prefabs.html#prefab-clone-helper",
		"summary": "Forwards to PrefabRegistryHelper.SyncInputPrefabsThumbnail to update an existing InputPrefabs UI entry's sprite."
	},
	{
		"title": "Reset()",
		"page": "Prefabs · PrefabCloneHelper",
		"href": "./prefabs.html#prefab-clone-helper",
		"summary": "Resets PrefabThumbnailRenderer, PrefabTextureHelper, SwatchPaletteSampler, PrefabMaterialHelper, PrefabClothingHelper…"
	},
	{
		"title": "PrefabRegistryHelper",
		"page": "Prefabs",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Registration and geometry helpers for items, kits, and structures: headless detection, WorldManager.SourcePrefabs…"
	},
	{
		"title": "bool IsHeadless { get; }",
		"page": "Prefabs · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "GameManager.IsBatchMode || Application.isBatchMode. Guard client-only visuals, materials, thumbnails, and UI on dedicated servers."
	},
	{
		"title": "CloneKit(MultiConstructor source, string prefabName, string displayName)",
		"page": "Prefabs · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Dormant-clones a MultiConstructor kit via PrefabCloneHelper.CloneDormant, sets CustomName = displayName, clears Constructables to…"
	},
	{
		"title": "RegisterCraftableDynamicThing(DynamicThing prefab, MachineTier tier, Sprite thumbnail = null)",
		"page": "Prefabs · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Sets _originalPrefab = prefab and RecipeTier = tier, ensures localisation via PrefabLocalization.EnsureThingRegistered when…"
	},
	{
		"title": "RegisterSourcePrefab(Thing prefab)",
		"page": "Prefabs · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Adds prefab to WorldManager.Instance.SourcePrefabs if absent (no-op if WorldManager.Instance is null)."
	},
	{
		"title": "RegisterStructurePrefab(Structure structure)",
		"page": "Prefabs · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Sets _originalPrefab = structure, ensures localisation via PrefabLocalization.EnsureThingRegistered when CustomName is non-empty…"
	},
	{
		"title": "EnsureInputPrefabsEntry(DynamicThing prefab, Sprite thumbnail = null)",
		"page": "Prefabs · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "If InputPrefabs.PrefabReferences is already built, syncs an existing entry's thumbnail or instantiates a hidden PrefabReference…"
	},
	{
		"title": "SyncInputPrefabsThumbnail(int prefabHash, Sprite thumbnail)",
		"page": "Prefabs · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Sets prefabRef.Thumbnail.sprite for prefabHash in InputPrefabs.PrefabReferences. No-op when headless or thumbnail is null."
	},
	{
		"title": "SyncInputPrefabsThumbnail(Thing prefab)",
		"page": "Prefabs · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Forwards prefab.PrefabHash and prefab.Thumbnail to SyncInputPrefabsThumbnail(int, Sprite)."
	},
	{
		"title": "StripMeshComponents(GameObject root, Func<Transform, bool> exclude = null, bool stripLodGroups = false)",
		"page": "Prefabs · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Destroys (DestroyImmediate) MeshRenderer, paired MeshFilter, and optionally LODGroup components beneath root (including inactive…"
	},
	{
		"title": "ClearVanillaBuildStateVisuals(Structure structure, MeshRenderer primaryVisualizer, bool preserveLinkedObjects = false, bool visualizerOnAllStates = false, bool clearBlueprint = false)",
		"page": "Prefabs · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Sets structure.structureRenderMode = StructureRenderMode.Standard, optionally clears Blueprint and Wireframe when clearBlueprint…"
	},
	{
		"title": "AddFaceConnection(SmallGrid target, Vector3 outwardDirection, NetworkType connectionType = NetworkType.Power, ConnectionRole role = ConnectionRole.None, float cellHalfSize = 0.25f, float outsideOffset = 0.06f, string objectName = \"PowerConnection\")",
		"page": "Prefabs · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Creates a child connection transform positioned at outward * (cellHalfSize + outsideOffset) with +Z pointing back into target…"
	},
	{
		"title": "RebindOpenEnd(SmallGrid target, SmallGrid source, string triggerChildName, NetworkType fallbackType = NetworkType.PowerAndData, ConnectionRole fallbackRole = ConnectionRole.None)",
		"page": "Prefabs · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Replaces target.OpenEnds with a fresh Connection bound to the named trigger child under target (activating it and binding its…"
	},
	{
		"title": "RebuildThingRenderers(Thing thing, params MeshRenderer[] renderers)",
		"page": "Prefabs · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Replaces thing.Renderers with a fresh List<ThingRenderer> wrapping each non-null MeshRenderer and calls…"
	},
	{
		"title": "FindThingRenderer(Thing thing, Renderer target)",
		"page": "Prefabs · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Finds the ThingRenderer in thing.Renderers wrapping target, or null."
	},
	{
		"title": "ApplySharedMaterials(Thing thing, Renderer renderer, Material[] materials, bool notifyRenderStateChanged = false)",
		"page": "Prefabs · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Assigns materials to renderer.sharedMaterials and synchronises the matching ThingRenderer.sharedMaterials on thing, optionally…"
	},
	{
		"title": "BindBuildStateRenderers(Structure structure, params Renderer[] stateRenderers)",
		"page": "Prefabs · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Binds each BuildState.Visualizer and BuildState.RendererInstance to the corresponding renderer in stateRenderers (falling back to…"
	},
	{
		"title": "EnsureRendererPropertyDictionaries(Thing thing)",
		"page": "Prefabs · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Initialises _vectorProperties and _floatProperties on every ThingRenderer in thing.Renderers if null, preventing…"
	},
	{
		"title": "SetLayerRecursively(GameObject root, int layer)",
		"page": "Prefabs · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Sets gameObject.layer = layer on root and all descendants."
	},
	{
		"title": "TransformBounds(Transform source, Transform targetSpace, Bounds localBounds)",
		"page": "Prefabs · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Transforms all eight corners of localBounds from source's local space into targetSpace's local space and returns the enclosing…"
	},
	{
		"title": "FitBoundsToModel(Thing target, GameObject modelRoot, bool stripMeshColliders = false, bool addBoxColliderIfMissing = false)",
		"page": "Prefabs · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Computes combined local bounds of all MeshFilters under modelRoot relative to target.transform, optionally strips non-trigger…"
	},
	{
		"title": "ReplaceBlueprintMesh(Thing target, Thing source, GameObject modelRoot = null)",
		"page": "Prefabs · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Clones source.Blueprint, keeps it inactive under Prefab.PrefabsGameObject, and swaps its mesh to the first MeshFilter under…"
	},
	{
		"title": "AttachConstructable(MultiConstructor targetKit, Structure variant)",
		"page": "Prefabs · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Updates variant's BuildState 0 ToolEntry to targetKit and adds variant to targetKit.Constructables if not already present.…"
	},
	{
		"title": "DetachConstructable(MultiConstructor sourceKit, Structure variant)",
		"page": "Prefabs · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Removes variant from sourceKit.Constructables. Returns true if removed."
	},
	{
		"title": "MergeConstructables(MultiConstructor sourceKit, MultiConstructor targetKit)",
		"page": "Prefabs · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Attaches all constructable variants from sourceKit onto targetKit without removing them from sourceKit. Returns the number of…"
	},
	{
		"title": "FindChildByNames(Transform root, params string[] names)",
		"page": "Prefabs · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Finds the first descendant transform under root (excluding root itself) matching any candidate name case-insensitively."
	},
	{
		"title": "FindRendererByChildNames(Transform root, params string[] names)",
		"page": "Prefabs · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Finds the first MeshRenderer on or under a descendant transform matching any candidate name case-insensitively."
	},
	{
		"title": "MeasureSubmeshUvAspect(MeshRenderer renderer, int submeshIndex, float minAspect, float maxAspect, float defaultAspect)",
		"page": "Prefabs · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Measures and caches the physical UV aspect ratio (|dP/du| / |dP/dv|) of a readable mesh submesh. Cache is cleared by Reset()."
	},
	{
		"title": "Reset()",
		"page": "Prefabs · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Clears static mesh inspection caches (called by PrefabCloneHelper.Reset())."
	},
	{
		"title": "PrefabKitRetirer",
		"page": "Prefabs",
		"href": "./prefabs.html#prefab-kit-retirer",
		"summary": "Hides superseded kits and prefabs from the Creative Spawn Menu, fabricators, and Stationpedia while keeping them registered so…"
	},
	{
		"title": "const string NotSpawnableTag",
		"page": "Prefabs · PrefabKitRetirer",
		"href": "./prefabs.html#prefab-kit-retirer",
		"summary": "Unity tag value \"NotSpawnable\" used by Stationeers to exclude prefabs from spawn and inventory lists."
	},
	{
		"title": "RetireKit(MultiConstructor retiredKit, MultiConstructor replacementKit = null, params DynamicThingRecipeComparable[] fabricators)",
		"page": "Prefabs · PrefabKitRetirer",
		"href": "./prefabs.html#prefab-kit-retirer",
		"summary": "Tags retiredKit as NotSpawnable, hides it in Stationpedia, removes it from spawn and fabricator menus, strips its recipe from any…"
	},
	{
		"title": "TagAsNotSpawnable(Thing prefab)",
		"page": "Prefabs · PrefabKitRetirer",
		"href": "./prefabs.html#prefab-kit-retirer",
		"summary": "Sets tag = NotSpawnableTag and HideInStationpedia = true on prefab and any matching entries in…"
	},
	{
		"title": "RemoveFromSpawnMenus(Thing prefab)",
		"page": "Prefabs · PrefabKitRetirer",
		"href": "./prefabs.html#prefab-kit-retirer",
		"summary": "Removes prefab from ImguiCreativeSpawnMenu.Spawnable, ImguiCreativeSpawnMenu.Focused, and InventoryManager.DynamicThingPrefabs."
	},
	{
		"title": "RemoveFromFabricatorPrefabs(int prefabHash)",
		"page": "Prefabs · PrefabKitRetirer",
		"href": "./prefabs.html#prefab-kit-retirer",
		"summary": "Removes prefabHash from DynamicThing.DynamicThingPrefabs and InputPrefabs UI reference dictionaries, destroying the associated…"
	},
	{
		"title": "StripRecipeFromComparable(DynamicThingRecipeComparable comparable, string prefabName, bool refreshList = false)",
		"page": "Prefabs · PrefabKitRetirer",
		"href": "./prefabs.html#prefab-kit-retirer",
		"summary": "Strips recipes matching prefabName from comparable.AllRecipes and comparable._initialAllRecipes, calling GenerateRecipieList()…"
	},
	{
		"title": "StripRecipeFromComparable(DynamicThingRecipeComparable comparable, int prefabHash, bool refreshList = false)",
		"page": "Prefabs · PrefabKitRetirer",
		"href": "./prefabs.html#prefab-kit-retirer",
		"summary": "Hash-based overload of StripRecipeFromComparable removing recipes matching prefabHash from AllRecipes and _initialAllRecipes."
	},
	{
		"title": "RebindConstructorLookup(Structure variant, MultiConstructor addKit, MultiConstructor removeKit = null)",
		"page": "Prefabs · PrefabKitRetirer",
		"href": "./prefabs.html#prefab-kit-retirer",
		"summary": "Updates ElectronicReader._constructKitLookup so Stationpedia's \"Constructed By\" list for variant removes removeKit and includes…"
	},
	{
		"title": "PrefabLocalization",
		"page": "Recipes & Metadata",
		"href": "./recipes-metadata.html#prefab-localization",
		"summary": "Writes display names, descriptions, and slot labels into active and fallback Localization tables, caching entries and reapplying…"
	},
	{
		"title": "RegisterThing(int prefabHash, string displayName, string description = null)",
		"page": "Recipes & Metadata · PrefabLocalization",
		"href": "./recipes-metadata.html#prefab-localization",
		"summary": "Creates a Localization.LocalizationThingDat with PrefabName = displayName and Description = description ?? string.Empty, then…"
	},
	{
		"title": "RenameThing(int prefabHash, string newDisplayName)",
		"page": "Recipes & Metadata · PrefabLocalization",
		"href": "./recipes-metadata.html#prefab-localization",
		"summary": "Renames an existing vanilla or modded thing while preserving its localised description (looked up via GetExistingDescription)…"
	},
	{
		"title": "GetExistingDescription(int prefabHash)",
		"page": "Recipes & Metadata · PrefabLocalization",
		"href": "./recipes-metadata.html#prefab-localization",
		"summary": "Returns the currently registered description for prefabHash from Localization.ThingLocalized or…"
	},
	{
		"title": "EnsureThingRegistered(int prefabHash, string displayName, string description = null)",
		"page": "Recipes & Metadata · PrefabLocalization",
		"href": "./recipes-metadata.html#prefab-localization",
		"summary": "Registers a display name and description only if no entry has already been registered for prefabHash, preventing implicit…"
	},
	{
		"title": "RegisterSlot(string slotKey, string displayName)",
		"page": "Recipes & Metadata · PrefabLocalization",
		"href": "./recipes-metadata.html#prefab-localization",
		"summary": "Hashes slotKey with Animator.StringToHash(slotKey) and writes displayName into both Localization.SlotsName and…"
	},
	{
		"title": "ReapplyAll()",
		"page": "Recipes & Metadata · PrefabLocalization",
		"href": "./recipes-metadata.html#prefab-localization",
		"summary": "Reapplies cached thing and slot entries to active and fallback Localization tables (runs automatically after XML language loads)."
	},
	{
		"title": "Reset()",
		"page": "Recipes & Metadata · PrefabLocalization",
		"href": "./recipes-metadata.html#prefab-localization",
		"summary": "Clears cached localisation entries on plugin shutdown."
	},
	{
		"title": "PrefabStationpedia",
		"page": "Recipes & Metadata",
		"href": "./recipes-metadata.html#prefab-stationpedia",
		"summary": "Declarative registry for custom Stationpedia guide, lore, and filtered pages. Cached entries reapply via a Harmony postfix on…"
	},
	{
		"title": "RegisterGuide(string key, string title, Func<string> bodyFactory, bool importantPage = true, int sortPriority = 10)",
		"page": "Recipes & Metadata · PrefabStationpedia",
		"href": "./recipes-metadata.html#prefab-stationpedia",
		"summary": "Registers and caches a custom guide page (SPDAEntryType.Guides) for reapplication on Stationpedia.Regenerate."
	},
	{
		"title": "RegisterLore(string key, string title, Func<string> bodyFactory, bool importantPage = false, int sortPriority = 10)",
		"page": "Recipes & Metadata · PrefabStationpedia",
		"href": "./recipes-metadata.html#prefab-stationpedia",
		"summary": "Registers and caches a custom lore page (SPDAEntryType.Lore) for reapplication on Stationpedia.Regenerate."
	},
	{
		"title": "RegisterPage(string key, string title, Func<string> bodyFactory, SPDAEntryType displayFilter, bool importantPage = false, int sortPriority = 10)",
		"page": "Recipes & Metadata · PrefabStationpedia",
		"href": "./recipes-metadata.html#prefab-stationpedia",
		"summary": "Registers a custom page with explicit displayFilter, importantPage, and sortPriority. Ignores null/empty keys or titles, and null…"
	},
	{
		"title": "ReapplyAll()",
		"page": "Recipes & Metadata · PrefabStationpedia",
		"href": "./recipes-metadata.html#prefab-stationpedia",
		"summary": "Evaluates each bodyFactory, parses the page, and calls Stationpedia.Register (runs automatically after Stationpedia.Regenerate).…"
	},
	{
		"title": "Reset()",
		"page": "Recipes & Metadata · PrefabStationpedia",
		"href": "./recipes-metadata.html#prefab-stationpedia",
		"summary": "Clears cached Stationpedia page registrations (call on plugin shutdown)."
	},
	{
		"title": "PrefabRecipeHelper",
		"page": "Recipes & Metadata",
		"href": "./recipes-metadata.html#prefab-recipe-helper",
		"summary": "Injects recipes into a fabricator's DynamicThingRecipeComparable table (e.g. ToolManufactory.RecipeComparable…"
	},
	{
		"title": "TryInjectRecipe(DynamicThingRecipeComparable target, string prefabName, Recipe recipe, MachineTier tier = MachineTier.TierOne, bool refreshList = false)",
		"page": "Recipes & Metadata · PrefabRecipeHelper",
		"href": "./recipes-metadata.html#prefab-recipe-helper",
		"summary": "Checks target != null, finds prefabName via Prefab.Find<DynamicThing>, and guards against duplicates via…"
	},
	{
		"title": "InjectRecipe(DynamicThingRecipeComparable target, string prefabName, Recipe recipe, MachineTier tier = MachineTier.TierOne, bool refreshList = false)",
		"page": "Recipes & Metadata · PrefabRecipeHelper",
		"href": "./recipes-metadata.html#prefab-recipe-helper",
		"summary": "Void wrapper around TryInjectRecipe."
	},
	{
		"title": "StandaloneCircuitboardHelper",
		"page": "Recipes & Metadata",
		"href": "./recipes-metadata.html#standalone-circuitboard-helper",
		"summary": "Suppresses vanilla GasDisplay, Circuitboard, and Motherboard device-linking logic for custom standalone Console circuitboards…"
	},
	{
		"title": "Register(string prefabName, bool blockConfigMode = false)",
		"page": "Recipes & Metadata · StandaloneCircuitboardHelper",
		"href": "./recipes-metadata.html#standalone-circuitboard-helper",
		"summary": "Marks prefabName as a standalone circuitboard so vanilla patches treat it as operable without linked devices (and optionally…"
	},
	{
		"title": "IsRegistered(Motherboard board)",
		"page": "Recipes & Metadata · StandaloneCircuitboardHelper",
		"href": "./recipes-metadata.html#standalone-circuitboard-helper",
		"summary": "Returns true if board matches a registered standalone circuitboard prefab name."
	},
	{
		"title": "EmbeddedAssetPack",
		"page": "Assets & Materials",
		"href": "./materials-assets.html#embedded-asset-pack",
		"summary": "Loads assets embedded in your mod DLL from Assets/Build/ (.glb.gz/.glb, .dds.gz/.dds/.png, PCM or IMA-ADPCM .wav) for atomic…"
	},
	{
		"title": "EmbeddedAssetPack(Assembly assembly, string resourcePrefix = null)",
		"page": "Assets & Materials · EmbeddedAssetPack",
		"href": "./materials-assets.html#embedded-asset-pack",
		"summary": "Scans embedded resources in assembly whose logical names start with resourcePrefix (defaults to \"{AssemblyName}.Assets.\")."
	},
	{
		"title": "static ReadEmbeddedResource(Assembly assembly, string resourceName)",
		"page": "Assets & Materials · EmbeddedAssetPack",
		"href": "./materials-assets.html#embedded-asset-pack",
		"summary": "Reads the manifest resource stream from assembly into a byte array, or null if missing or empty args."
	},
	{
		"title": "HasAsset(params string[] candidates)",
		"page": "Assets & Materials · EmbeddedAssetPack",
		"href": "./materials-assets.html#embedded-asset-pack",
		"summary": "Returns true if any embedded resource matches candidates by relative path or stem."
	},
	{
		"title": "LoadModel(params string[] candidates)",
		"page": "Assets & Materials · EmbeddedAssetPack",
		"href": "./materials-assets.html#embedded-asset-pack",
		"summary": "Parses and caches a dormant template GameObject from an embedded .glb.gz/.glb. Returns null when headless or absent."
	},
	{
		"title": "LoadMesh(params string[] candidates)",
		"page": "Assets & Materials · EmbeddedAssetPack",
		"href": "./materials-assets.html#embedded-asset-pack",
		"summary": "Loads an embedded .glb.gz/.glb and returns its first mesh with root-relative node transforms baked into vertices and normals."
	},
	{
		"title": "LoadTexture(params string[] candidates) / LoadTexture(bool mipChain = true, bool readable = false, params string[] candidates)",
		"page": "Assets & Materials · EmbeddedAssetPack",
		"href": "./materials-assets.html#embedded-asset-pack",
		"summary": "Loads and caches an embedded texture, preferring pre-compressed .dds.gz/.dds (DXT1/DXT5) over .png (runtime DXT compression when…"
	},
	{
		"title": "LoadAudioClip(params string[] candidates)",
		"page": "Assets & Materials · EmbeddedAssetPack",
		"href": "./materials-assets.html#embedded-asset-pack",
		"summary": "Decodes and caches an embedded .wav synchronously (8/16/24-bit PCM, 4-bit Microsoft IMA-ADPCM mono/stereo…"
	},
	{
		"title": "Unload()",
		"page": "Assets & Materials · EmbeddedAssetPack",
		"href": "./materials-assets.html#embedded-asset-pack",
		"summary": "Destroys all cached models, baked meshes, materials, textures, and audio clips owned by this pack. Call on shutdown."
	},
	{
		"title": "PrefabMaterialHelper",
		"page": "Assets & Materials",
		"href": "./materials-assets.html#prefab-material-helper",
		"summary": "Resolves Stationeers' surface shader from vanilla prefabs, creates matte and cutout decal materials, configures Unity Standard…"
	},
	{
		"title": "StandardBlendMode",
		"page": "Assets & Materials · PrefabMaterialHelper",
		"href": "./materials-assets.html#standard-blend-mode",
		"summary": "Enum values for StandardBlendMode."
	},
	{
		"title": "Cutout",
		"page": "Assets & Materials · StandardBlendMode",
		"href": "./materials-assets.html#standard-blend-mode",
		"summary": "Alpha-tested cutout (_Mode = 1, depth write enabled, default render queue 2450)."
	},
	{
		"title": "Fade",
		"page": "Assets & Materials · StandardBlendMode",
		"href": "./materials-assets.html#standard-blend-mode",
		"summary": "Standard alpha fade (_Mode = 2, depth write disabled, default render queue 3000)."
	},
	{
		"title": "Transparent",
		"page": "Assets & Materials · StandardBlendMode",
		"href": "./materials-assets.html#standard-blend-mode",
		"summary": "Premultiplied alpha transparency (_Mode = 3, depth write disabled, default render queue 3000)."
	},
	{
		"title": "CreateMatteMaterial(Thing owner, string name = null, float glossiness = 0.15f, float metallic = 0f)",
		"page": "Assets & Materials · PrefabMaterialHelper",
		"href": "./materials-assets.html#prefab-material-helper",
		"summary": "Creates an opaque matte material bound to ResolveStationeersShader(owner) (falling back to Unlit/Texture), ready for dynamic…"
	},
	{
		"title": "CreateCutoutDecalMaterial(Material sourceTemplate = null, float cutoff = 0.35f, float glossiness = 0.15f, float metallic = 0f, HideFlags hideFlags = HideFlags.None)",
		"page": "Assets & Materials · PrefabMaterialHelper",
		"href": "./materials-assets.html#prefab-material-helper",
		"summary": "Creates a deferred-lit Standard Cutout material for flush decals and icons (receives room lighting/shadows, discards transparent…"
	},
	{
		"title": "ConfigureStandardBlendMode(Material mat, StandardBlendMode mode, float cutoff = 0.35f, int? renderQueueOverride = null)",
		"page": "Assets & Materials · PrefabMaterialHelper",
		"href": "./materials-assets.html#prefab-material-helper",
		"summary": "Configures Unity's Standard shader _Mode, blend factors, _ZWrite, alpha keywords, optional _Cutoff, and render queue."
	},
	{
		"title": "ConfigureMatteMaterial(Material mat, float glossiness = 0.12f, float metallic = 0f, bool clearMapsAndKeywords = true)",
		"page": "Assets & Materials · PrefabMaterialHelper",
		"href": "./materials-assets.html#prefab-material-helper",
		"summary": "Sets _Metallic, _Glossiness, and _GlossMapScale when present, and optionally clears inherited bump/metallic/spec/occlusion maps…"
	},
	{
		"title": "ResolveStationeersShader(Thing vanillaTemplate = null)",
		"page": "Assets & Materials · PrefabMaterialHelper",
		"href": "./materials-assets.html#prefab-material-helper",
		"summary": "Finds a valid (non-null, non-Hidden/InternalErrorShader) shader in order: (1) vanillaTemplate.PaintableMaterial?.shader, (2)…"
	},
	{
		"title": "RebindBundleShaders(GameObject root, Shader targetShader = null, float? metallic = null, float? glossiness = null)",
		"page": "Assets & Materials · PrefabMaterialHelper",
		"href": "./materials-assets.html#prefab-material-helper",
		"summary": "Deduplicates all MeshRenderer.sharedMaterials beneath root. For each material whose shader is null, \"Standard\", or…"
	},
	{
		"title": "RemapPixels(Texture source, Func<Color32, Color32> remap, bool mipChain = false)",
		"page": "Assets & Materials · PrefabMaterialHelper",
		"href": "./materials-assets.html#prefab-material-helper",
		"summary": "Reads source directly if readable or via a temporary PrefabTextureHelper.CopyToReadable blit, applies remap per pixel, and…"
	},
	{
		"title": "IsWithinColorBand(Color32 pixel, Color32 targetRgb, int channelTolerance)",
		"page": "Assets & Materials · PrefabMaterialHelper",
		"href": "./materials-assets.html#prefab-material-helper",
		"summary": "Returns true when |pixel.r - targetRgb.r|, |pixel.g - targetRgb.g|, and |pixel.b - targetRgb.b| are all <= max(0…"
	},
	{
		"title": "RemapColorBand(Texture source, Color32 targetRgb, int channelTolerance, Color32 replacementRgb, bool mipChain = false)",
		"page": "Assets & Materials · PrefabMaterialHelper",
		"href": "./materials-assets.html#prefab-material-helper",
		"summary": "RemapPixels wrapper replacing pixels matching IsWithinColorBand(p, targetRgb, channelTolerance) with replacementRgb. Caller owns…"
	},
	{
		"title": "ApplyBundleMeshAndMaterials(GameObject target, GameObject bundleModel, Thing vanillaTemplate = null, bool trackForReset = true)",
		"page": "Assets & Materials · PrefabMaterialHelper",
		"href": "./materials-assets.html#prefab-material-helper",
		"summary": "Copies the first MeshFilter.sharedMesh and mapped MeshRenderer.sharedMaterials from bundleModel onto target, rebinding shaders to…"
	},
	{
		"title": "InstantiateBundleModel(Thing target, GameObject bundleModel, Thing vanillaTemplate = null, Vector3? eulerCorrection = null, bool alignToVanillaBounds = true, bool trackForReset = true, bool preserveBundleTransform = false)",
		"page": "Assets & Materials · PrefabMaterialHelper",
		"href": "./materials-assets.html#prefab-material-helper",
		"summary": "Instantiates bundleModel as a child of target, strips cloned vanilla meshes, maps untextured materials onto vanillaTemplate's…"
	},
	{
		"title": "Reset()",
		"page": "Assets & Materials · PrefabMaterialHelper",
		"href": "./materials-assets.html#prefab-material-helper",
		"summary": "Destroys cloned materials tracked by ApplyBundleMeshAndMaterials and InstantiateBundleModel (called by PrefabCloneHelper.Reset())."
	},
	{
		"title": "PrefabSurfaceHelper",
		"page": "Assets & Materials",
		"href": "./materials-assets.html#prefab-surface-helper",
		"summary": "Creates StandardInstanced textured/normal-mapped surface materials, strips Blender numeric suffixes, remaps model materials from…"
	},
	{
		"title": "CreateSurfaceMaterial(string materialName, Texture2D albedo, Texture2D normalMap = null, float glossiness = 0.15f, float bumpScale = 1f, Thing fallbackOwner = null)",
		"page": "Assets & Materials · PrefabSurfaceHelper",
		"href": "./materials-assets.html#prefab-surface-helper",
		"summary": "Clones ItemSprayCanWhite.PaintMaterial (or resolves a shader via PrefabMaterialHelper.ResolveStationeersShader), clears inherited…"
	},
	{
		"title": "StripBlenderSuffix(string rawName)",
		"page": "Assets & Materials · PrefabSurfaceHelper",
		"href": "./materials-assets.html#prefab-surface-helper",
		"summary": "Removes Unity's \" (Instance)\" suffix and Blender's numeric .001 to .999 duplicate material suffix from rawName."
	},
	{
		"title": "RemapModelMaterials(GameObject modelRoot, params Thing[] vanillaSources)",
		"page": "Assets & Materials · PrefabSurfaceHelper",
		"href": "./materials-assets.html#prefab-surface-helper",
		"summary": "Remaps materials on all MeshRenderers beneath modelRoot onto matching vanilla materials collected from vanillaSources (including…"
	},
	{
		"title": "ReplaceMatchingMaterials(Thing thing, Material replacement, Func<string, bool> namePredicate)",
		"page": "Assets & Materials · PrefabSurfaceHelper",
		"href": "./materials-assets.html#prefab-surface-helper",
		"summary": "Replaces every material slot on thing's MeshRenderers whose cleaned name matches namePredicate with replacement, syncing…"
	},
	{
		"title": "MaterialVariantCache<TKey>",
		"page": "Assets & Materials",
		"href": "./materials-assets.html#material-variant-cache",
		"summary": "Caches cloned Material variants keyed by (BaseMaterial, TKey) with paired owned Texture2D tracking. Marks owned assets…"
	},
	{
		"title": "GetOrCreate(Material baseMaterial, TKey variantKey, string variantName, Action<Material> configure)",
		"page": "Assets & Materials · MaterialVariantCache<TKey>",
		"href": "./materials-assets.html#material-variant-cache",
		"summary": "Returns a cached variant for (baseMaterial, variantKey), or clones baseMaterial (HideAndDontSave), runs configure, and caches it.…"
	},
	{
		"title": "GetOrCreateWithTexture(Material baseMaterial, TKey variantKey, string variantName, Func<Material, Texture2D> configure)",
		"page": "Assets & Materials · MaterialVariantCache<TKey>",
		"href": "./materials-assets.html#material-variant-cache",
		"summary": "Like GetOrCreate, and tracks any Texture2D returned by configure via TrackOwnedTexture for disposal on Clear()."
	},
	{
		"title": "TrackOwnedTexture(Texture2D texture)",
		"page": "Assets & Materials · MaterialVariantCache<TKey>",
		"href": "./materials-assets.html#material-variant-cache",
		"summary": "Marks texture as HideAndDontSave and registers it for destruction on Clear(). Returns texture for fluent assignment."
	},
	{
		"title": "ContainsMaterial(Material material)",
		"page": "Assets & Materials · MaterialVariantCache<TKey>",
		"href": "./materials-assets.html#material-variant-cache",
		"summary": "Returns true if material is a cached variant owned by this cache."
	},
	{
		"title": "Clear()",
		"page": "Assets & Materials · MaterialVariantCache<TKey>",
		"href": "./materials-assets.html#material-variant-cache",
		"summary": "Destroys cached material clones and tracked textures, then clears the cache. Call on Prefab.Clear and shutdown."
	},
	{
		"title": "PrefabClothingHelper",
		"page": "Assets & Materials",
		"href": "./materials-assets.html#prefab-clothing-helper",
		"summary": "Re-textures cloned equipment hierarchies and clones worn ClothingItem meshes under a dormant root without mutating vanilla…"
	},
	{
		"title": "TrackAsset(Object asset)",
		"page": "Assets & Materials · PrefabClothingHelper",
		"href": "./materials-assets.html#prefab-clothing-helper",
		"summary": "Tracks a runtime Unity Object for disposal on Reset()."
	},
	{
		"title": "ApplyTextureToHierarchy(GameObject root, Texture2D texture, string materialHint, bool fallbackIndexZero = false)",
		"page": "Assets & Materials · PrefabClothingHelper",
		"href": "./materials-assets.html#prefab-clothing-helper",
		"summary": "Clones materials matching materialHint (against material or main texture name) on all Renderers under root, assigns texture to…"
	},
	{
		"title": "ReplaceClothingItemTextureInPlace(ClothingItem item, Texture2D texture)",
		"page": "Assets & Materials · PrefabClothingHelper",
		"href": "./materials-assets.html#prefab-clothing-helper",
		"summary": "Clones and re-textures non-skin materials on item.SkinnedMeshRenderer in place, skipping item.SkinMaterialIndex. No-op on…"
	},
	{
		"title": "CloneClothingItemWithTexture(ClothingItem sourceItem, string cloneName, Texture2D texture, params string[] materialHints)",
		"page": "Assets & Materials · PrefabClothingHelper",
		"href": "./materials-assets.html#prefab-clothing-helper",
		"summary": "Clones sourceItem and its worn SkinnedMeshRenderer under a hidden dormant holder, applying texture to matching non-skin materials…"
	},
	{
		"title": "Reset()",
		"page": "Assets & Materials · PrefabClothingHelper",
		"href": "./materials-assets.html#prefab-clothing-helper",
		"summary": "Destroys tracked materials, cloned clothing items, and the hidden worn-mesh holder (called by PrefabCloneHelper.Reset())."
	},
	{
		"title": "PrefabMeshNormalRepair",
		"page": "Assets & Materials",
		"href": "./materials-assets.html#prefab-mesh-normal-repair",
		"summary": "Repairs inverted or degenerate vertex normals on readable meshes; caches owned clones for disposal via Reset() (called by…"
	},
	{
		"title": "RepairMesh(Mesh source, int subMeshIndex = -1)",
		"page": "Assets & Materials · PrefabMeshNormalRepair",
		"href": "./materials-assets.html#prefab-mesh-normal-repair",
		"summary": "Repairs inverted or degenerate normals on source for subMeshIndex (or all submeshes when negative), recalculating normals if…"
	},
	{
		"title": "RepairRendererMeshes(GameObject modelRoot, int subMeshIndex = -1)",
		"page": "Assets & Materials · PrefabMeshNormalRepair",
		"href": "./materials-assets.html#prefab-mesh-normal-repair",
		"summary": "Repairs every MeshFilter under modelRoot (including inactive children) and replaces sharedMesh when a repaired clone is produced.…"
	},
	{
		"title": "Reset()",
		"page": "Assets & Materials · PrefabMeshNormalRepair",
		"href": "./materials-assets.html#prefab-mesh-normal-repair",
		"summary": "Destroys all owned repaired mesh clones and clears the repair cache."
	},
	{
		"title": "PrefabTextureHelper",
		"page": "Textures & Thumbnails",
		"href": "./textures-thumbnails.html#prefab-texture-helper",
		"summary": "GPU-to-CPU texture readback, aspect-preserving downscaling, HSV PCB solder-mask recolouring, centre-cropped cover UV tiling…"
	},
	{
		"title": "static readonly int EmissionColorId",
		"page": "Textures & Thumbnails · PrefabTextureHelper",
		"href": "./textures-thumbnails.html#prefab-texture-helper",
		"summary": "Cached Shader.PropertyToID(\"_EmissionColor\")."
	},
	{
		"title": "static readonly int EmissionMapId",
		"page": "Textures & Thumbnails · PrefabTextureHelper",
		"href": "./textures-thumbnails.html#prefab-texture-helper",
		"summary": "Cached Shader.PropertyToID(\"_EmissionMap\")."
	},
	{
		"title": "CopyToReadable(Texture source)",
		"page": "Textures & Thumbnails · PrefabTextureHelper",
		"href": "./textures-thumbnails.html#prefab-texture-helper",
		"summary": "Copies any GPU texture (including non-readable) at native resolution into a readable RGBA32 Texture2D via BlitToReadable. Caller…"
	},
	{
		"title": "BlitToReadable(Texture source, int width, int height, bool mipChain = false, bool makeNoLongerReadable = false, RenderTextureReadWrite readWrite = RenderTextureReadWrite.sRGB)",
		"page": "Textures & Thumbnails · PrefabTextureHelper",
		"href": "./textures-thumbnails.html#prefab-texture-helper",
		"summary": "Blits source into a temporary ARGB32 RenderTexture (width × height), reads back an RGBA32 Texture2D, restores…"
	},
	{
		"title": "ResizeIfLarger(Texture2D source, int maxDimension, bool destroySource = false, bool mipChain = false)",
		"page": "Textures & Thumbnails · PrefabTextureHelper",
		"href": "./textures-thumbnails.html#prefab-texture-helper",
		"summary": "If max(width, height) > maxDimension, downscales proportionally via BlitToReadable and calls Object.Destroy(source) when…"
	},
	{
		"title": "ApplyPcbAccentRecolour(GameObject root, float targetHue)",
		"page": "Textures & Thumbnails · PrefabTextureHelper",
		"href": "./textures-thumbnails.html#prefab-texture-helper",
		"summary": "Clones _MainTex materials on all child MeshRenderers under root and shifts green/cyan/blue solder-mask pixels (h ∈ (0.20, 0.72)…"
	},
	{
		"title": "ApplyCoverTiling(Material material, Texture texture, float targetAspect)",
		"page": "Textures & Thumbnails · PrefabTextureHelper",
		"href": "./textures-thumbnails.html#prefab-texture-helper",
		"summary": "Sets material.mainTextureScale and mainTextureOffset so texture fills a surface of aspect ratio targetAspect (width / height)…"
	},
	{
		"title": "GetLuminance(Color color)",
		"page": "Textures & Thumbnails · PrefabTextureHelper",
		"href": "./textures-thumbnails.html#prefab-texture-helper",
		"summary": "Returns Rec.601 perceived luminance: 0.299f * r + 0.587f * g + 0.114f * b."
	},
	{
		"title": "GetCustomColorIndex(Thing thing)",
		"page": "Textures & Thumbnails · PrefabTextureHelper",
		"href": "./textures-thumbnails.html#prefab-texture-helper",
		"summary": "Returns thing.CustomColor.Index when CustomColor is set, or -1 if unpainted or null."
	},
	{
		"title": "SetEmission(Material material, Color color, Texture emissionMap = null, bool emissiveIsBlack = true)",
		"page": "Textures & Thumbnails · PrefabTextureHelper",
		"href": "./textures-thumbnails.html#prefab-texture-helper",
		"summary": "Enables the _EMISSION keyword, sets globalIlluminationFlags (EmissiveIsBlack when emissiveIsBlack is true, otherwise None), and…"
	},
	{
		"title": "ClearEmission(Material material)",
		"page": "Textures & Thumbnails · PrefabTextureHelper",
		"href": "./textures-thumbnails.html#prefab-texture-helper",
		"summary": "Sets _EmissionColor to Color.black, clears _EmissionMap to null, and disables the _EMISSION keyword."
	},
	{
		"title": "LoadPngSprite(byte[] imageBytes, string spriteName = null, float pixelsPerUnit = 100f, bool tightCrop = false, byte alphaThreshold = 12, FilterMode filterMode = FilterMode.Bilinear)",
		"page": "Textures & Thumbnails · PrefabTextureHelper",
		"href": "./textures-thumbnails.html#prefab-texture-helper",
		"summary": "Decodes PNG/JPEG bytes into a Sprite (optionally cropping to non-transparent bounds). Caller owns the sprite and texture. Returns…"
	},
	{
		"title": "LoadMonochromeIconSprite(byte[] imageBytes, string spriteName = null, float pixelsPerUnit = 100f)",
		"page": "Textures & Thumbnails · PrefabTextureHelper",
		"href": "./textures-thumbnails.html#prefab-texture-helper",
		"summary": "Decodes a white-on-transparent icon PNG into a trilinear mipmapped Sprite (aniso level 4) with boosted mip alpha for small…"
	},
	{
		"title": "LoadPngSpriteFromFile(string filePath, string spriteName = null, float pixelsPerUnit = 100f, bool tightCrop = false, byte alphaThreshold = 12, FilterMode filterMode = FilterMode.Bilinear)",
		"page": "Textures & Thumbnails · PrefabTextureHelper",
		"href": "./textures-thumbnails.html#prefab-texture-helper",
		"summary": "Reads a PNG/JPEG from disk and forwards to LoadPngSprite. Returns null when headless, missing, or invalid."
	},
	{
		"title": "Reset()",
		"page": "Textures & Thumbnails · PrefabTextureHelper",
		"href": "./textures-thumbnails.html#prefab-texture-helper",
		"summary": "Destroys all materials and textures tracked by ApplyPcbAccentRecolour. Call in a Prefab.Clear postfix (or via…"
	},
	{
		"title": "SwatchPaletteSampler",
		"page": "Textures & Thumbnails",
		"href": "./textures-thumbnails.html#swatch-palette-sampler",
		"summary": "Samples and caches cells from Stationeers' 4×4 ColorSwatch palette textures (columns 0..3 left-to-right, rows 0..3…"
	},
	{
		"title": "Sample(ColorSwatch swatch, int col, int row, Color32? fallback = null)",
		"page": "Textures & Thumbnails · SwatchPaletteSampler",
		"href": "./textures-thumbnails.html#swatch-palette-sampler",
		"summary": "Samples cell (col, row) from swatch.Normal.mainTexture, caching per colour index and cell. Falls back to a darkened tint of…"
	},
	{
		"title": "Reset()",
		"page": "Textures & Thumbnails · SwatchPaletteSampler",
		"href": "./textures-thumbnails.html#swatch-palette-sampler",
		"summary": "Clears all cached swatch colour samples."
	},
	{
		"title": "PrefabCacheCleanup",
		"page": "Textures & Thumbnails",
		"href": "./textures-thumbnails.html#prefab-cache-cleanup",
		"summary": "Destruction helpers for mod-owned Texture2D and Sprite caches cleared on Prefab.Clear or plugin shutdown."
	},
	{
		"title": "DestroyAndClear<TKey>(Dictionary<TKey, Texture2D> cache)",
		"page": "Textures & Thumbnails · PrefabCacheCleanup",
		"href": "./textures-thumbnails.html#prefab-cache-cleanup",
		"summary": "Destroys all non-null Texture2D values in cache and clears the dictionary."
	},
	{
		"title": "DestroyAndClear<TKey>(Dictionary<TKey, Sprite> cache, bool destroyTextures = true)",
		"page": "Textures & Thumbnails · PrefabCacheCleanup",
		"href": "./textures-thumbnails.html#prefab-cache-cleanup",
		"summary": "Destroys all non-null Sprite values (and their backing sprite.texture when destroyTextures is true) in cache and clears the…"
	},
	{
		"title": "DestroyAndClear(ICollection<Texture2D> textures)",
		"page": "Textures & Thumbnails · PrefabCacheCleanup",
		"href": "./textures-thumbnails.html#prefab-cache-cleanup",
		"summary": "Destroys all non-null Texture2D items in textures and clears the collection."
	},
	{
		"title": "PrefabThumbnailRenderer",
		"page": "Textures & Thumbnails",
		"href": "./textures-thumbnails.html#prefab-thumbnail-renderer",
		"summary": "Renders transparent, alpha-cropped 3D sprites without touching the live scene. Builds a temporary mesh-only stage on Unity layer…"
	},
	{
		"title": "RenderSprite(Thing target, Vector3? viewDir = null, float cameraRollDeg = 0f, float padRatio = 0.05f, int renderSize = 256, string spriteName = null, bool trackForReset = false, bool softShadows = false, Color? ambientLight = null, Func<Material, Material> materialOverride = null)",
		"page": "Textures & Thumbnails · PrefabThumbnailRenderer",
		"href": "./textures-thumbnails.html#prefab-thumbnail-renderer",
		"summary": "Renders target's enabled MeshRenderers into an alpha-cropped square mipmapped Sprite (100 PPU, centre pivot). Defaults: viewDir =…"
	},
	{
		"title": "AssignRenderedThumbnail(Thing prefab, Vector3? viewDir = null, float cameraRollDeg = 0f, float padRatio = 0.04f, int renderSize = 512, bool softShadows = true, Color? ambientLight = null, Thing fallbackSource = null)",
		"page": "Textures & Thumbnails · PrefabThumbnailRenderer",
		"href": "./textures-thumbnails.html#prefab-thumbnail-renderer",
		"summary": "Renders a tracked sprite named $\"{prefab.PrefabName}_Thumb\" (default 512×512, softShadows: true, ambientLight: (0.14, 0.14…"
	},
	{
		"title": "SyncAllInputPrefabsThumbnails()",
		"page": "Textures & Thumbnails · PrefabThumbnailRenderer",
		"href": "./textures-thumbnails.html#prefab-thumbnail-renderer",
		"summary": "Re-applies rendered sprites for every prefab registered via AssignRenderedThumbnail once InputPrefabs.PrefabReferences has been…"
	},
	{
		"title": "Reset()",
		"page": "Textures & Thumbnails · PrefabThumbnailRenderer",
		"href": "./textures-thumbnails.html#prefab-thumbnail-renderer",
		"summary": "Destroys sprites and textures tracked via trackForReset: true or AssignRenderedThumbnail and clears the tracked prefab list. Call…"
	}
];

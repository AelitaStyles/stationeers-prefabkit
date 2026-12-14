/* Auto-generated static search index for local file:// and GitHub Pages docs. */
window.DOCS_INDEX = [
	{
		"title": "EmbeddedBundleLoader",
		"page": "Bundles, Materials & Thumbnails",
		"href": "./assets-rendering.html#embedded-bundle-loader",
		"summary": "Loads Unity AssetBundle s embedded inside your mod DLL as manifest resources, avoiding loose Assets/ directories and…"
	},
	{
		"title": "ReadEmbeddedResource(Assembly assembly, string resourceName)",
		"page": "Bundles, Materials & Thumbnails · EmbeddedBundleLoader",
		"href": "./assets-rendering.html#embedded-bundle-loader",
		"summary": "Reads the full manifest resource stream from assembly into a byte array, or returns null if the assembly/name is empty…"
	},
	{
		"title": "LoadEmbedded(Assembly assembly, string bundleName, string resourceName)",
		"page": "Bundles, Materials & Thumbnails · EmbeddedBundleLoader",
		"href": "./assets-rendering.html#embedded-bundle-loader",
		"summary": "Checks AssetBundle.GetAllLoadedAssetBundles() for an existing bundle matching bundleName (case-insensitive) to avoid…"
	},
	{
		"title": "FindAssetByNames<T>(AssetBundle bundle, params string[] candidates) where T : UnityEngine.Object",
		"page": "Bundles, Materials & Thumbnails · EmbeddedBundleLoader",
		"href": "./assets-rendering.html#embedded-bundle-loader",
		"summary": "Tries direct bundle.LoadAsset<T>(candidate) for each name first, then scans bundle.GetAllAssetNames() by…"
	},
	{
		"title": "FindAssetByNames(AssetBundle bundle, params string[] candidates)",
		"page": "Bundles, Materials & Thumbnails · EmbeddedBundleLoader",
		"href": "./assets-rendering.html#embedded-bundle-loader",
		"summary": "Overload delegating to FindAssetByNames<GameObject> ."
	},
	{
		"title": "EmbeddedBundleHandle",
		"page": "Bundles, Materials & Thumbnails",
		"href": "./assets-rendering.html#embedded-bundle-handle",
		"summary": ""
	},
	{
		"title": "EmbeddedBundleHandle(Assembly assembly, string bundleName, string resourceName, string sentinelAssetName = null)",
		"page": "Bundles, Materials & Thumbnails · EmbeddedBundleHandle",
		"href": "./assets-rendering.html#embedded-bundle-handle",
		"summary": "Creates a lazy handle for an embedded AssetBundle. When sentinelAssetName is provided, any already-loaded bundle…"
	},
	{
		"title": "AssetBundle Load(Action<string> logInfo = null, Action<string> logWarning = null)",
		"page": "Bundles, Materials & Thumbnails · EmbeddedBundleHandle",
		"href": "./assets-rendering.html#embedded-bundle-handle",
		"summary": "Loads or reuses the bundle once and caches it, tracking OwnsBundle ."
	},
	{
		"title": "T FindAsset<T>(params string[] candidates) / FindAsset(...)",
		"page": "Bundles, Materials & Thumbnails · EmbeddedBundleHandle",
		"href": "./assets-rendering.html#embedded-bundle-handle",
		"summary": "Loads the bundle if needed and delegates to EmbeddedBundleLoader.FindAssetByNames ."
	},
	{
		"title": "Mesh LoadMesh(params string[] candidates)",
		"page": "Bundles, Materials & Thumbnails · EmbeddedBundleHandle",
		"href": "./assets-rendering.html#embedded-bundle-handle",
		"summary": "Resolves a model prefab by candidate names and returns its first MeshFilter.sharedMesh ."
	},
	{
		"title": "void Unload(bool unloadAllLoadedObjects = false)",
		"page": "Bundles, Materials & Thumbnails · EmbeddedBundleHandle",
		"href": "./assets-rendering.html#embedded-bundle-handle",
		"summary": "Unloads the AssetBundle only if OwnsBundle is true and resets load state."
	},
	{
		"title": "PrefabMaterialHelper",
		"page": "Bundles, Materials & Thumbnails",
		"href": "./assets-rendering.html#prefab-material-helper",
		"summary": "Resolves Stationeers' native surface shader from vanilla prefabs, rebinds materials imported from external Unity…"
	},
	{
		"title": "ResolveStationeersShader(Thing vanillaTemplate = null)",
		"page": "Bundles, Materials & Thumbnails · PrefabMaterialHelper",
		"href": "./assets-rendering.html#prefab-material-helper",
		"summary": "Finds a valid (non-null, non- Hidden/InternalErrorShader ) shader in order: (1)…"
	},
	{
		"title": "RebindBundleShaders(GameObject root, Shader targetShader = null, float? metallic = null, float? glossiness = null)",
		"page": "Bundles, Materials & Thumbnails · PrefabMaterialHelper",
		"href": "./assets-rendering.html#prefab-material-helper",
		"summary": "Deduplicates all MeshRenderer.sharedMaterials beneath root . For each material whose shader is null , \"Standard\" , or…"
	},
	{
		"title": "RemapPixels(Texture source, Func<Color32, Color32> remap, bool mipChain = false)",
		"page": "Bundles, Materials & Thumbnails · PrefabMaterialHelper",
		"href": "./assets-rendering.html#prefab-material-helper",
		"summary": "Reads source directly if readable, or via a temporary PrefabTextureHelper.CopyToReadable blit if GPU-only, applies…"
	},
	{
		"title": "IsWithinColorBand(Color32 pixel, Color32 targetRgb, int channelTolerance)",
		"page": "Bundles, Materials & Thumbnails · PrefabMaterialHelper",
		"href": "./assets-rendering.html#prefab-material-helper",
		"summary": "Returns true when |pixel.r - targetRgb.r| , |pixel.g - targetRgb.g| , and |pixel.b - targetRgb.b| are all <= max(0,…"
	},
	{
		"title": "RemapColorBand(Texture source, Color32 targetRgb, int channelTolerance, Color32 replacementRgb, bool mipChain = false)",
		"page": "Bundles, Materials & Thumbnails · PrefabMaterialHelper",
		"href": "./assets-rendering.html#prefab-material-helper",
		"summary": "Wrapper over RemapPixels replacing every pixel matching IsWithinColorBand(p, targetRgb, channelTolerance) with…"
	},
	{
		"title": "PrefabTextureHelper",
		"page": "Bundles, Materials & Thumbnails",
		"href": "./assets-rendering.html#prefab-texture-helper",
		"summary": "GPU-to-CPU texture readback, aspect-preserving downscaling, HSV PCB solder-mask recolouring, centre-cropped cover UV…"
	},
	{
		"title": "static readonly int EmissionColorId",
		"page": "Bundles, Materials & Thumbnails · PrefabTextureHelper",
		"href": "./assets-rendering.html#prefab-texture-helper",
		"summary": "Cached Shader.PropertyToID(\"_EmissionColor\") ."
	},
	{
		"title": "static readonly int EmissionMapId",
		"page": "Bundles, Materials & Thumbnails · PrefabTextureHelper",
		"href": "./assets-rendering.html#prefab-texture-helper",
		"summary": "Cached Shader.PropertyToID(\"_EmissionMap\") ."
	},
	{
		"title": "CopyToReadable(Texture source)",
		"page": "Bundles, Materials & Thumbnails · PrefabTextureHelper",
		"href": "./assets-rendering.html#prefab-texture-helper",
		"summary": "Copies any GPU texture (including non-readable ones) at native resolution into a new readable RGBA32 Texture2D via…"
	},
	{
		"title": "BlitToReadable(Texture source, int width, int height, bool mipChain = false, bool makeNoLongerReadable = false, RenderTextureReadWrite readWrite = RenderTextureReadWrite.sRGB)",
		"page": "Bundles, Materials & Thumbnails · PrefabTextureHelper",
		"href": "./assets-rendering.html#prefab-texture-helper",
		"summary": "Blits source into a temporary ARGB32 RenderTexture of width × height , reads it back into a new RGBA32 Texture2D ,…"
	},
	{
		"title": "ResizeIfLarger(Texture2D source, int maxDimension, bool destroySource = false, bool mipChain = false)",
		"page": "Bundles, Materials & Thumbnails · PrefabTextureHelper",
		"href": "./assets-rendering.html#prefab-texture-helper",
		"summary": "If max(width, height) > maxDimension , downscales proportionally via BlitToReadable and calls Object.Destroy(source)…"
	},
	{
		"title": "ApplyPcbAccentRecolour(GameObject root, float targetHue)",
		"page": "Bundles, Materials & Thumbnails · PrefabTextureHelper",
		"href": "./assets-rendering.html#prefab-texture-helper",
		"summary": "Clones _MainTex materials on all child MeshRenderer s under root and shifts green/cyan/blue solder-mask pixels ( h ∈…"
	},
	{
		"title": "ApplyCoverTiling(Material material, Texture texture, float targetAspect)",
		"page": "Bundles, Materials & Thumbnails · PrefabTextureHelper",
		"href": "./assets-rendering.html#prefab-texture-helper",
		"summary": "Sets material.mainTextureScale and mainTextureOffset so texture fills a surface of aspect ratio targetAspect (width /…"
	},
	{
		"title": "GetLuminance(Color color)",
		"page": "Bundles, Materials & Thumbnails · PrefabTextureHelper",
		"href": "./assets-rendering.html#prefab-texture-helper",
		"summary": "Returns Rec.601 perceived luminance: 0.299f * r + 0.587f * g + 0.114f * b ."
	},
	{
		"title": "GetCustomColorIndex(Thing thing)",
		"page": "Bundles, Materials & Thumbnails · PrefabTextureHelper",
		"href": "./assets-rendering.html#prefab-texture-helper",
		"summary": "Returns thing.CustomColor.Index when CustomColor is set, or -1 if unpainted or null."
	},
	{
		"title": "SetEmission(Material material, Color color, Texture emissionMap = null, bool emissiveIsBlack = true)",
		"page": "Bundles, Materials & Thumbnails · PrefabTextureHelper",
		"href": "./assets-rendering.html#prefab-texture-helper",
		"summary": "Enables the _EMISSION keyword, sets globalIlluminationFlags ( EmissiveIsBlack when emissiveIsBlack is true , otherwise…"
	},
	{
		"title": "ClearEmission(Material material)",
		"page": "Bundles, Materials & Thumbnails · PrefabTextureHelper",
		"href": "./assets-rendering.html#prefab-texture-helper",
		"summary": "Sets _EmissionColor to Color.black , clears _EmissionMap to null , and disables the _EMISSION keyword."
	},
	{
		"title": "LoadPngSprite(byte[] imageBytes, string spriteName = null, float pixelsPerUnit = 100f, bool tightCrop = false, byte alphaThreshold = 12, FilterMode filterMode = FilterMode.Bilinear)",
		"page": "Bundles, Materials & Thumbnails · PrefabTextureHelper",
		"href": "./assets-rendering.html#prefab-texture-helper",
		"summary": "Decodes PNG/JPEG bytes into a Sprite (optionally cropping to the non-transparent pixel bounding box). Returns null on…"
	},
	{
		"title": "LoadPngSpriteFromFile(string filePath, string spriteName = null, float pixelsPerUnit = 100f, bool tightCrop = false, byte alphaThreshold = 12, FilterMode filterMode = FilterMode.Bilinear)",
		"page": "Bundles, Materials & Thumbnails · PrefabTextureHelper",
		"href": "./assets-rendering.html#prefab-texture-helper",
		"summary": "Reads a PNG/JPEG file from disk and delegates to LoadPngSprite . Returns null on headless servers, missing files, or…"
	},
	{
		"title": "Reset()",
		"page": "Bundles, Materials & Thumbnails · PrefabTextureHelper",
		"href": "./assets-rendering.html#prefab-texture-helper",
		"summary": "Destroys all materials and textures tracked by ApplyPcbAccentRecolour . Call in a Prefab.Clear postfix (or via…"
	},
	{
		"title": "PrefabThumbnailRenderer",
		"page": "Bundles, Materials & Thumbnails",
		"href": "./assets-rendering.html#prefab-thumbnail-renderer",
		"summary": "Renders transparent, alpha-cropped 3D sprites for inventory slots, fabricators, and Stationpedia without modifying the…"
	},
	{
		"title": "RenderSprite(Thing target, Vector3? viewDir = null, float cameraRollDeg = 0f, float padRatio = 0.05f, int renderSize = 256, string spriteName = null, bool trackForReset = false, bool softShadows = false, Color? ambientLight = null, Func<Material, Material> materialOverride = null)",
		"page": "Bundles, Materials & Thumbnails · PrefabThumbnailRenderer",
		"href": "./assets-rendering.html#prefab-thumbnail-renderer",
		"summary": "Renders only target 's enabled MeshRenderer s into an alpha-cropped square mipmapped Sprite (100 PPU, centre pivot).…"
	},
	{
		"title": "AssignRenderedThumbnail(Thing prefab, Vector3? viewDir = null, float cameraRollDeg = 0f, float padRatio = 0.04f, int renderSize = 512, bool softShadows = true, Color? ambientLight = null)",
		"page": "Bundles, Materials & Thumbnails · PrefabThumbnailRenderer",
		"href": "./assets-rendering.html#prefab-thumbnail-renderer",
		"summary": "Renders a tracked sprite named $\"{prefab.PrefabName}_Thumb\" (default 512×512, softShadows: true , ambientLight: (0.14,…"
	},
	{
		"title": "SyncAllInputPrefabsThumbnails()",
		"page": "Bundles, Materials & Thumbnails · PrefabThumbnailRenderer",
		"href": "./assets-rendering.html#prefab-thumbnail-renderer",
		"summary": "Re-applies rendered sprites for every prefab registered via AssignRenderedThumbnail once InputPrefabs.PrefabReferences…"
	},
	{
		"title": "Reset()",
		"page": "Bundles, Materials & Thumbnails · PrefabThumbnailRenderer",
		"href": "./assets-rendering.html#prefab-thumbnail-renderer",
		"summary": "Destroys all sprites and textures tracked with trackForReset: true (and via AssignRenderedThumbnail ) and clears the…"
	},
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
		"summary": "Clone stationeers-prefabkit beside your mod repository (for example ../stationeers-prefabkit ), then import…"
	},
	{
		"title": "Quick start",
		"page": "Overview",
		"href": "./index.html#quick-start",
		"summary": "Clone a vanilla circuitboard, shift its PCB accent colour, render an off-screen 3D thumbnail, register localisation,…"
	},
	{
		"title": "Stationeers invariants",
		"page": "Overview",
		"href": "./index.html#invariants",
		"summary": "Call PrefabCloneHelper.Reset() (or both PrefabThumbnailRenderer.Reset() and PrefabTextureHelper.Reset() ) in a…"
	},
	{
		"title": "PrefabCloneHelper",
		"page": "Prefabs, Localisation & Recipes",
		"href": "./prefabs.html#prefab-clone-helper",
		"summary": "Clones a vanilla DynamicThing under Prefab.PrefabsGameObject , applies an optional PCB HSV accent recolour and…"
	},
	{
		"title": "CloneDormant<T>(T source, string prefabName, Action<T> configure = null) where T : Thing",
		"page": "Prefabs, Localisation & Recipes · PrefabCloneHelper",
		"href": "./prefabs.html#prefab-clone-helper",
		"summary": "Clones source under an inactive temporary parent so Awake() stays dormant during configure , keeping activeSelf…"
	},
	{
		"title": "CloneDormantWithSwap<TSource, TTarget>(TSource source, string prefabName, Action<TTarget> configure = null) where TSource : Thing where TTarget : Thing",
		"page": "Prefabs, Localisation & Recipes · PrefabCloneHelper",
		"href": "./prefabs.html#prefab-clone-helper",
		"summary": "Dormant-clones source , adds TTarget , copies all shared instance fields up the common base hierarchy, rebinds…"
	},
	{
		"title": "CloneAndRegister<T>(string sourceName, string prefabName, int prefabHash, string displayName, float targetAccentHue, string thumbnailName, out Sprite generatedThumbnail, Action<T> configure = null, MachineTier tier = MachineTier.TierOne) where T : DynamicThing",
		"page": "Prefabs, Localisation & Recipes · PrefabCloneHelper",
		"href": "./prefabs.html#prefab-clone-helper",
		"summary": "Finds sourceName via Prefab.Find<T> , instantiates it under Prefab.PrefabsGameObject , sets PrefabName , PrefabHash ,…"
	},
	{
		"title": "EnsureInputPrefabsEntry(DynamicThing prefab, Sprite thumbnail)",
		"page": "Prefabs, Localisation & Recipes · PrefabCloneHelper",
		"href": "./prefabs.html#prefab-clone-helper",
		"summary": "Delegates to PrefabRegistryHelper.EnsureInputPrefabsEntry(prefab, thumbnail) to insert a PrefabReference into the…"
	},
	{
		"title": "SyncThumbnail(int prefabHash, Sprite thumbnail)",
		"page": "Prefabs, Localisation & Recipes · PrefabCloneHelper",
		"href": "./prefabs.html#prefab-clone-helper",
		"summary": "Delegates to PrefabRegistryHelper.SyncInputPrefabsThumbnail(prefabHash, thumbnail) to copy thumbnail onto an existing…"
	},
	{
		"title": "Reset()",
		"page": "Prefabs, Localisation & Recipes · PrefabCloneHelper",
		"href": "./prefabs.html#prefab-clone-helper",
		"summary": "Calls PrefabThumbnailRenderer.Reset() , PrefabTextureHelper.Reset() , and PrefabRegistryHelper.Reset() . Invoke this in…"
	},
	{
		"title": "PrefabRegistryHelper",
		"page": "Prefabs, Localisation & Recipes",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Registration and geometry helpers for custom items, kits, and structures: headless detection,…"
	},
	{
		"title": "bool IsHeadless { get; }",
		"page": "Prefabs, Localisation & Recipes · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Returns GameManager.IsBatchMode || Application.isBatchMode . Guard client-only visuals, materials, thumbnails, and UI…"
	},
	{
		"title": "CloneKit(MultiConstructor source, string prefabName, string displayName)",
		"page": "Prefabs, Localisation & Recipes · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Clones a vanilla MultiConstructor kit under Prefab.PrefabsGameObject , assigns PrefabName , PrefabHash =…"
	},
	{
		"title": "RegisterCraftableDynamicThing(DynamicThing prefab, MachineTier tier, Sprite thumbnail = null)",
		"page": "Prefabs, Localisation & Recipes · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Sets _originalPrefab = prefab and RecipeTier = tier , registers with Prefab.RegisterExisting , adds to…"
	},
	{
		"title": "RegisterSourcePrefab(Thing prefab)",
		"page": "Prefabs, Localisation & Recipes · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Adds prefab to WorldManager.Instance.SourcePrefabs if not already present (no-op if WorldManager.Instance is null)."
	},
	{
		"title": "RegisterStructurePrefab(Structure structure)",
		"page": "Prefabs, Localisation & Recipes · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Registers a custom Structure with both Prefab.RegisterExisting and RegisterSourcePrefab ."
	},
	{
		"title": "EnsureInputPrefabsEntry(DynamicThing prefab, Sprite thumbnail = null)",
		"page": "Prefabs, Localisation & Recipes · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "If InputPrefabs.PrefabReferences has already been populated, syncs the existing entry's thumbnail or instantiates a new…"
	},
	{
		"title": "SyncInputPrefabsThumbnail(int prefabHash, Sprite thumbnail)",
		"page": "Prefabs, Localisation & Recipes · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Updates prefabRef.Thumbnail.sprite for prefabHash if present in InputPrefabs.PrefabReferences . No-op when IsHeadless…"
	},
	{
		"title": "SyncInputPrefabsThumbnail(Thing prefab)",
		"page": "Prefabs, Localisation & Recipes · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Forwards prefab.PrefabHash and prefab.Thumbnail to SyncInputPrefabsThumbnail(int, Sprite) ."
	},
	{
		"title": "StripMeshComponents(GameObject root, Func<Transform, bool> exclude = null, bool stripLodGroups = false)",
		"page": "Prefabs, Localisation & Recipes · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Destroys ( DestroyImmediate ) MeshRenderer , paired MeshFilter , and optionally LODGroup components beneath root…"
	},
	{
		"title": "ClearVanillaBuildStateVisuals(Structure structure, MeshRenderer primaryVisualizer)",
		"page": "Prefabs, Localisation & Recipes · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Sets structure.structureRenderMode = StructureRenderMode.Standard and clears every BuildState 's initialDrawData ,…"
	},
	{
		"title": "RebuildThingRenderers(Thing thing, params MeshRenderer[] renderers)",
		"page": "Prefabs, Localisation & Recipes · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Replaces thing.Renderers with a fresh List<ThingRenderer> wrapping each non-null MeshRenderer so spray-painting and…"
	},
	{
		"title": "EnsureRendererPropertyDictionaries(Thing thing)",
		"page": "Prefabs, Localisation & Recipes · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Initialises _vectorProperties and _floatProperties on every ThingRenderer in thing.Renderers if null, preventing…"
	},
	{
		"title": "SetLayerRecursively(GameObject root, int layer)",
		"page": "Prefabs, Localisation & Recipes · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Sets gameObject.layer = layer on root and all descendant transforms."
	},
	{
		"title": "TransformBounds(Transform source, Transform targetSpace, Bounds localBounds)",
		"page": "Prefabs, Localisation & Recipes · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Transforms all eight corners of localBounds from source 's local space into targetSpace 's local space and returns the…"
	},
	{
		"title": "FitBoundsToModel(Thing target, GameObject modelRoot)",
		"page": "Prefabs, Localisation & Recipes · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Computes the combined local bounds of all MeshFilter s under modelRoot relative to target.transform , updates target 's…"
	},
	{
		"title": "AttachConstructable / DetachConstructable / MergeConstructables",
		"page": "Prefabs, Localisation & Recipes · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Attaches (updating BuildState 0 ToolEntry and deduplicating Constructables ), detaches, or merges Structure variants…"
	},
	{
		"title": "FindChildByNames(Transform root, params string[] names) & FindRendererByChildNames(...)",
		"page": "Prefabs, Localisation & Recipes · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Finds the first descendant transform (or its MeshRenderer ) matching any candidate name case-insensitively."
	},
	{
		"title": "MeasureSubmeshUvAspect(MeshRenderer renderer, int submeshIndex, float minAspect, float maxAspect, float defaultAspect)",
		"page": "Prefabs, Localisation & Recipes · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Measures and caches the physical UV aspect ratio ( |dP/du| / |dP/dv| ) of a readable mesh submesh. Cache is cleared by…"
	},
	{
		"title": "Reset()",
		"page": "Prefabs, Localisation & Recipes · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Clears static mesh inspection caches (invoked automatically by PrefabCloneHelper.Reset() )."
	},
	{
		"title": "PrefabLocalization",
		"page": "Prefabs, Localisation & Recipes",
		"href": "./prefabs.html#prefab-localization",
		"summary": "Writes display names, descriptions, and slot labels into both the active Localization dictionary and Stationeers'…"
	},
	{
		"title": "RegisterThing(int prefabHash, string displayName, string description = null)",
		"page": "Prefabs, Localisation & Recipes · PrefabLocalization",
		"href": "./prefabs.html#prefab-localization",
		"summary": "Creates a Localization.LocalizationThingDat with PrefabName = displayName and Description = description ?? string.Empty…"
	},
	{
		"title": "RegisterSlot(string slotKey, string displayName)",
		"page": "Prefabs, Localisation & Recipes · PrefabLocalization",
		"href": "./prefabs.html#prefab-localization",
		"summary": "Hashes slotKey with Animator.StringToHash(slotKey) and writes displayName into both Localization.SlotsName and…"
	},
	{
		"title": "ReapplyAll()",
		"page": "Prefabs, Localisation & Recipes · PrefabLocalization",
		"href": "./prefabs.html#prefab-localization",
		"summary": "Reapplies all cached thing and slot entries into Stationeers' active and fallback Localization tables (invoked…"
	},
	{
		"title": "Reset()",
		"page": "Prefabs, Localisation & Recipes · PrefabLocalization",
		"href": "./prefabs.html#prefab-localization",
		"summary": "Clears cached localisation entries on plugin shutdown."
	},
	{
		"title": "PrefabRecipeHelper",
		"page": "Prefabs, Localisation & Recipes",
		"href": "./prefabs.html#prefab-recipe-helper",
		"summary": "Injects crafting recipes into any fabricator's DynamicThingRecipeComparable table (such as…"
	},
	{
		"title": "TryInjectRecipe(DynamicThingRecipeComparable target, string prefabName, Recipe recipe, MachineTier tier = MachineTier.TierOne, bool refreshList = false)",
		"page": "Prefabs, Localisation & Recipes · PrefabRecipeHelper",
		"href": "./prefabs.html#prefab-recipe-helper",
		"summary": "Verifies target is non-null, finds prefabName via Prefab.Find<DynamicThing> , and checks…"
	},
	{
		"title": "InjectRecipe(DynamicThingRecipeComparable target, string prefabName, Recipe recipe, MachineTier tier = MachineTier.TierOne, bool refreshList = false)",
		"page": "Prefabs, Localisation & Recipes · PrefabRecipeHelper",
		"href": "./prefabs.html#prefab-recipe-helper",
		"summary": "Void wrapper around TryInjectRecipe ."
	},
	{
		"title": "StandaloneCircuitboardHelper",
		"page": "Prefabs, Localisation & Recipes",
		"href": "./prefabs.html#standalone-circuitboard-helper",
		"summary": "Suppresses vanilla GasDisplay , Circuitboard , and Motherboard device-linking logic for custom standalone Console…"
	},
	{
		"title": "Register(string prefabName, bool blockConfigMode = false)",
		"page": "Prefabs, Localisation & Recipes · StandaloneCircuitboardHelper",
		"href": "./prefabs.html#standalone-circuitboard-helper",
		"summary": "Marks prefabName as a standalone circuitboard so vanilla patches treat it as operable without linked devices (and…"
	},
	{
		"title": "IsRegistered(Motherboard board)",
		"page": "Prefabs, Localisation & Recipes · StandaloneCircuitboardHelper",
		"href": "./prefabs.html#standalone-circuitboard-helper",
		"summary": "Returns true if board matches a registered standalone circuitboard prefab name."
	}
];

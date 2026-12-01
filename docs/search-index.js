/* Auto-generated static search index for local file:// and GitHub Pages docs. */
window.DOCS_INDEX = [
	{
		"title": "EmbeddedBundleLoader",
		"page": "Bundles, Materials & Thumbnails",
		"href": "./assets-rendering.html#embedded-bundle-loader",
		"summary": "Loads Unity AssetBundles embedded inside your mod DLL as manifest resources, avoiding loose Assets/ directories and keeping…"
	},
	{
		"title": "ReadEmbeddedResource(Assembly assembly, string resourceName)",
		"page": "Bundles, Materials & Thumbnails · EmbeddedBundleLoader",
		"href": "./assets-rendering.html#embedded-bundle-loader",
		"summary": "Reads the full manifest resource stream from assembly into a byte array, or returns null if the assembly/name is empty or the…"
	},
	{
		"title": "LoadEmbedded(Assembly assembly, string bundleName, string resourceName)",
		"page": "Bundles, Materials & Thumbnails · EmbeddedBundleLoader",
		"href": "./assets-rendering.html#embedded-bundle-loader",
		"summary": "Checks AssetBundle.GetAllLoadedAssetBundles() for an existing bundle matching bundleName (case-insensitive) to avoid Unity's…"
	},
	{
		"title": "FindAssetByNames<T>(AssetBundle bundle, params string[] candidates) where T : UnityEngine.Object",
		"page": "Bundles, Materials & Thumbnails · EmbeddedBundleLoader",
		"href": "./assets-rendering.html#embedded-bundle-loader",
		"summary": "Tries direct bundle.LoadAsset<T>(candidate) for each name first, then scans bundle.GetAllAssetNames() by case-insensitive…"
	},
	{
		"title": "FindAssetByNames(AssetBundle bundle, params string[] candidates)",
		"page": "Bundles, Materials & Thumbnails · EmbeddedBundleLoader",
		"href": "./assets-rendering.html#embedded-bundle-loader",
		"summary": "Overload delegating to FindAssetByNames<GameObject>."
	},
	{
		"title": "PrefabMaterialHelper",
		"page": "Bundles, Materials & Thumbnails",
		"href": "./assets-rendering.html#prefab-material-helper",
		"summary": "Resolves Stationeers' native surface shader from vanilla prefabs, rebinds materials imported from external Unity AssetBundles,…"
	},
	{
		"title": "ResolveStationeersShader(Thing vanillaTemplate = null)",
		"page": "Bundles, Materials & Thumbnails · PrefabMaterialHelper",
		"href": "./assets-rendering.html#prefab-material-helper",
		"summary": "Finds a valid (non-null, non-Hidden/InternalErrorShader) shader in order: (1) vanillaTemplate.PaintableMaterial?.shader, (2)…"
	},
	{
		"title": "RebindBundleShaders(GameObject root, Shader targetShader = null, float? metallic = null, float? glossiness = null)",
		"page": "Bundles, Materials & Thumbnails · PrefabMaterialHelper",
		"href": "./assets-rendering.html#prefab-material-helper",
		"summary": "Deduplicates all MeshRenderer.sharedMaterials beneath root. For each material whose shader is null, \"Standard\", or…"
	},
	{
		"title": "RemapPixels(Texture source, Func<Color32, Color32> remap, bool mipChain = false)",
		"page": "Bundles, Materials & Thumbnails · PrefabMaterialHelper",
		"href": "./assets-rendering.html#prefab-material-helper",
		"summary": "Reads source directly if readable, or via a temporary PrefabTextureHelper.CopyToReadable blit if GPU-only, applies remap to…"
	},
	{
		"title": "IsWithinColorBand(Color32 pixel, Color32 targetRgb, int channelTolerance)",
		"page": "Bundles, Materials & Thumbnails · PrefabMaterialHelper",
		"href": "./assets-rendering.html#prefab-material-helper",
		"summary": "Returns true when |pixel.r - targetRgb.r|, |pixel.g - targetRgb.g|, and |pixel.b - targetRgb.b| are all <= max(0,…"
	},
	{
		"title": "RemapColorBand(Texture source, Color32 targetRgb, int channelTolerance, Color32 replacementRgb, bool mipChain = false)",
		"page": "Bundles, Materials & Thumbnails · PrefabMaterialHelper",
		"href": "./assets-rendering.html#prefab-material-helper",
		"summary": "Wrapper over RemapPixels replacing every pixel matching IsWithinColorBand(p, targetRgb, channelTolerance) with replacementRgb…"
	},
	{
		"title": "PrefabTextureHelper",
		"page": "Bundles, Materials & Thumbnails",
		"href": "./assets-rendering.html#prefab-texture-helper",
		"summary": "GPU-to-CPU texture readback, aspect-preserving downscaling, HSV PCB solder-mask recolouring, centre-cropped cover UV tiling,…"
	},
	{
		"title": "static readonly int EmissionColorId",
		"page": "Bundles, Materials & Thumbnails · PrefabTextureHelper",
		"href": "./assets-rendering.html#prefab-texture-helper",
		"summary": "Cached Shader.PropertyToID(\"_EmissionColor\")."
	},
	{
		"title": "static readonly int EmissionMapId",
		"page": "Bundles, Materials & Thumbnails · PrefabTextureHelper",
		"href": "./assets-rendering.html#prefab-texture-helper",
		"summary": "Cached Shader.PropertyToID(\"_EmissionMap\")."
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
		"summary": "Blits source into a temporary ARGB32 RenderTexture of width × height, reads it back into a new RGBA32 Texture2D, restores…"
	},
	{
		"title": "ResizeIfLarger(Texture2D source, int maxDimension, bool destroySource = false, bool mipChain = false)",
		"page": "Bundles, Materials & Thumbnails · PrefabTextureHelper",
		"href": "./assets-rendering.html#prefab-texture-helper",
		"summary": "If max(width, height) > maxDimension, downscales proportionally via BlitToReadable and calls Object.Destroy(source) when…"
	},
	{
		"title": "ApplyPcbAccentRecolour(GameObject root, float targetHue)",
		"page": "Bundles, Materials & Thumbnails · PrefabTextureHelper",
		"href": "./assets-rendering.html#prefab-texture-helper",
		"summary": "Clones _MainTex materials on all child MeshRenderers under root and shifts green/cyan/blue solder-mask pixels (h ∈ (0.20, 0.72),…"
	},
	{
		"title": "ApplyCoverTiling(Material material, Texture texture, float targetAspect)",
		"page": "Bundles, Materials & Thumbnails · PrefabTextureHelper",
		"href": "./assets-rendering.html#prefab-texture-helper",
		"summary": "Sets material.mainTextureScale and mainTextureOffset so texture fills a surface of aspect ratio targetAspect (width / height)…"
	},
	{
		"title": "GetLuminance(Color color)",
		"page": "Bundles, Materials & Thumbnails · PrefabTextureHelper",
		"href": "./assets-rendering.html#prefab-texture-helper",
		"summary": "Returns Rec.601 perceived luminance: 0.299f * r + 0.587f * g + 0.114f * b."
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
		"summary": "Enables the _EMISSION keyword, sets globalIlluminationFlags (EmissiveIsBlack when emissiveIsBlack is true, otherwise None), and…"
	},
	{
		"title": "ClearEmission(Material material)",
		"page": "Bundles, Materials & Thumbnails · PrefabTextureHelper",
		"href": "./assets-rendering.html#prefab-texture-helper",
		"summary": "Sets _EmissionColor to Color.black, clears _EmissionMap to null, and disables the _EMISSION keyword."
	},
	{
		"title": "Reset()",
		"page": "Bundles, Materials & Thumbnails · PrefabTextureHelper",
		"href": "./assets-rendering.html#prefab-texture-helper",
		"summary": "Destroys all materials and textures tracked by ApplyPcbAccentRecolour. Call in a Prefab.Clear postfix (or via…"
	},
	{
		"title": "PrefabThumbnailRenderer",
		"page": "Bundles, Materials & Thumbnails",
		"href": "./assets-rendering.html#prefab-thumbnail-renderer",
		"summary": ""
	},
	{
		"title": "RenderSprite(Thing target, Vector3? viewDir = null, float cameraRollDeg = 0f, float padRatio = 0.05f, int renderSize = 256, string spriteName = null, bool trackForReset = false, bool softShadows = false, Color? ambientLight = null, Func<Material, Material> materialOverride = null)",
		"page": "Bundles, Materials & Thumbnails · PrefabThumbnailRenderer",
		"href": "./assets-rendering.html#prefab-thumbnail-renderer",
		"summary": "Renders only target's enabled MeshRenderers into an alpha-cropped square mipmapped Sprite (100 PPU, centre pivot). Defaults:…"
	},
	{
		"title": "AssignRenderedThumbnail(Thing prefab, Vector3? viewDir = null, float cameraRollDeg = 0f, float padRatio = 0.04f, int renderSize = 512, bool softShadows = true, Color? ambientLight = null)",
		"page": "Bundles, Materials & Thumbnails · PrefabThumbnailRenderer",
		"href": "./assets-rendering.html#prefab-thumbnail-renderer",
		"summary": "Renders a tracked sprite named $\"{prefab.PrefabName}_Thumb\" (default 512×512, softShadows: true, ambientLight: (0.14, 0.14,…"
	},
	{
		"title": "SyncAllInputPrefabsThumbnails()",
		"page": "Bundles, Materials & Thumbnails · PrefabThumbnailRenderer",
		"href": "./assets-rendering.html#prefab-thumbnail-renderer",
		"summary": "Re-applies rendered sprites for every prefab registered via AssignRenderedThumbnail once InputPrefabs.PrefabReferences has been…"
	},
	{
		"title": "Reset()",
		"page": "Bundles, Materials & Thumbnails · PrefabThumbnailRenderer",
		"href": "./assets-rendering.html#prefab-thumbnail-renderer",
		"summary": "Destroys all sprites and textures tracked with trackForReset: true (and via AssignRenderedThumbnail) and clears the tracked…"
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
		"summary": "Clone stationeers-prefabkit beside your mod repository (for example ../stationeers-prefabkit), then import…"
	},
	{
		"title": "Quick start",
		"page": "Overview",
		"href": "./index.html#quick-start",
		"summary": "Clone a vanilla circuitboard, shift its PCB accent colour, render an off-screen 3D thumbnail, register localisation, inject an…"
	},
	{
		"title": "Stationeers invariants",
		"page": "Overview",
		"href": "./index.html#invariants",
		"summary": "Call PrefabCloneHelper.Reset() (or both PrefabThumbnailRenderer.Reset() and PrefabTextureHelper.Reset()) in a Prefab.Clear…"
	},
	{
		"title": "PrefabCloneHelper",
		"page": "Prefabs, Localisation & Recipes",
		"href": "./prefabs.html#prefab-clone-helper",
		"summary": "Clones a vanilla DynamicThing under Prefab.PrefabsGameObject, applies an optional PCB HSV accent recolour and off-screen 3D…"
	},
	{
		"title": "CloneAndRegister<T>(string sourceName, string prefabName, int prefabHash, string displayName, float targetAccentHue, string thumbnailName, out Sprite generatedThumbnail, Action<T> configure = null, MachineTier tier = MachineTier.TierOne) where T : DynamicThing",
		"page": "Prefabs, Localisation & Recipes · PrefabCloneHelper",
		"href": "./prefabs.html#prefab-clone-helper",
		"summary": "Finds sourceName via Prefab.Find<T>, instantiates it under Prefab.PrefabsGameObject, sets PrefabName, PrefabHash, and…"
	},
	{
		"title": "EnsureInputPrefabsEntry(DynamicThing prefab, Sprite thumbnail)",
		"page": "Prefabs, Localisation & Recipes · PrefabCloneHelper",
		"href": "./prefabs.html#prefab-clone-helper",
		"summary": "Delegates to PrefabRegistryHelper.EnsureInputPrefabsEntry(prefab, thumbnail) to insert a PrefabReference into the fabricator UI…"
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
		"summary": "Calls PrefabThumbnailRenderer.Reset() and PrefabTextureHelper.Reset(). Invoke this in a Prefab.Clear postfix."
	},
	{
		"title": "PrefabRegistryHelper",
		"page": "Prefabs, Localisation & Recipes",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Registration and geometry helpers for custom items, kits, and structures: headless detection, WorldManager.SourcePrefabs, sorted…"
	},
	{
		"title": "bool IsHeadless { get; }",
		"page": "Prefabs, Localisation & Recipes · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Returns GameManager.IsBatchMode || Application.isBatchMode. Guard client-only visuals, materials, thumbnails, and UI on…"
	},
	{
		"title": "CloneKit(MultiConstructor source, string prefabName, string displayName)",
		"page": "Prefabs, Localisation & Recipes · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Clones a vanilla MultiConstructor kit under Prefab.PrefabsGameObject, assigns PrefabName, PrefabHash =…"
	},
	{
		"title": "RegisterCraftableDynamicThing(DynamicThing prefab, MachineTier tier, Sprite thumbnail = null)",
		"page": "Prefabs, Localisation & Recipes · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Sets _originalPrefab = prefab and RecipeTier = tier, registers with Prefab.RegisterExisting, adds to…"
	},
	{
		"title": "RegisterSourcePrefab(Thing prefab)",
		"page": "Prefabs, Localisation & Recipes · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Adds prefab to WorldManager.Instance.SourcePrefabs if not already present (no-op if WorldManager.Instance is null)."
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
		"summary": "Updates prefabRef.Thumbnail.sprite for prefabHash if present in InputPrefabs.PrefabReferences. No-op when IsHeadless is true or…"
	},
	{
		"title": "SyncInputPrefabsThumbnail(Thing prefab)",
		"page": "Prefabs, Localisation & Recipes · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Forwards prefab.PrefabHash and prefab.Thumbnail to SyncInputPrefabsThumbnail(int, Sprite)."
	},
	{
		"title": "StripMeshComponents(GameObject root)",
		"page": "Prefabs, Localisation & Recipes · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Destroys (DestroyImmediate) all MeshRenderer components and their paired MeshFilter components beneath root (including inactive…"
	},
	{
		"title": "ClearVanillaBuildStateVisuals(Structure structure, MeshRenderer primaryVisualizer)",
		"page": "Prefabs, Localisation & Recipes · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Sets structure.structureRenderMode = StructureRenderMode.Standard and clears every BuildState's initialDrawData,…"
	},
	{
		"title": "RebuildThingRenderers(Thing thing, params MeshRenderer[] renderers)",
		"page": "Prefabs, Localisation & Recipes · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Replaces thing.Renderers with a fresh List<ThingRenderer> wrapping each non-null MeshRenderer so spray-painting and visibility…"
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
		"summary": "Transforms all eight corners of localBounds from source's local space into targetSpace's local space and returns the enclosing…"
	},
	{
		"title": "FitBoundsToModel(Thing target, GameObject modelRoot)",
		"page": "Prefabs, Localisation & Recipes · PrefabRegistryHelper",
		"href": "./prefabs.html#prefab-registry-helper",
		"summary": "Computes the combined local bounds of all MeshFilters under modelRoot relative to target.transform, updates target's BoxCollider…"
	},
	{
		"title": "PrefabLocalization",
		"page": "Prefabs, Localisation & Recipes",
		"href": "./prefabs.html#prefab-localization",
		"summary": "Writes display names, descriptions, and slot labels into both the active Localization dictionary and Stationeers' fallback table…"
	},
	{
		"title": "RegisterThing(int prefabHash, string displayName, string description = null)",
		"page": "Prefabs, Localisation & Recipes · PrefabLocalization",
		"href": "./prefabs.html#prefab-localization",
		"summary": "Creates a Localization.LocalizationThingDat with PrefabName = displayName and Description = description ?? string.Empty, then…"
	},
	{
		"title": "RegisterSlot(string slotKey, string displayName)",
		"page": "Prefabs, Localisation & Recipes · PrefabLocalization",
		"href": "./prefabs.html#prefab-localization",
		"summary": "Hashes slotKey with Animator.StringToHash(slotKey) and writes displayName into both Localization.SlotsName and…"
	},
	{
		"title": "PrefabRecipeHelper",
		"page": "Prefabs, Localisation & Recipes",
		"href": "./prefabs.html#prefab-recipe-helper",
		"summary": "Injects crafting recipes into any fabricator's DynamicThingRecipeComparable table (such as ToolManufactory.RecipeComparable,…"
	},
	{
		"title": "TryInjectRecipe(DynamicThingRecipeComparable target, string prefabName, Recipe recipe, MachineTier tier = MachineTier.TierOne, bool refreshList = false)",
		"page": "Prefabs, Localisation & Recipes · PrefabRecipeHelper",
		"href": "./prefabs.html#prefab-recipe-helper",
		"summary": "Verifies target is non-null, finds prefabName via Prefab.Find<DynamicThing>, and checks target.AllRecipes.ContainsKey(prefab) to…"
	},
	{
		"title": "InjectRecipe(DynamicThingRecipeComparable target, string prefabName, Recipe recipe, MachineTier tier = MachineTier.TierOne, bool refreshList = false)",
		"page": "Prefabs, Localisation & Recipes · PrefabRecipeHelper",
		"href": "./prefabs.html#prefab-recipe-helper",
		"summary": "Void wrapper around TryInjectRecipe."
	}
];

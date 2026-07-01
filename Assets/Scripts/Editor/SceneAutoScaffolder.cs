using PeakVelocity3D.Core;
using PeakVelocity3D.Player;
using PeakVelocity3D.UI;
using PeakVelocity3D.Vehicles;
using PeakVelocity3D.Visuals;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace PeakVelocity3D.Editor
{
  public static class SceneAutoScaffolder
  {
    private const string MenuPath = "Peak Velocity 3D/Setup Everything";
    private const string GroundName = "Ground Plane";
    private const string EnvironmentRootName = "Environment";
    private const string PlayerName = "Player_Setup";
    private const string VehicleName = "Test_Vehicle";
    private const string HijackableLayerName = "Hijackable";
    private const int HijackableLayerIndex = 8;
    private const string MaterialsFolder = "Assets/Materials";
    private const string TexturesFolder = "Assets/Materials/Textures";
    private const string UrpLitShaderName = "Universal Render Pipeline/Lit";
    private const string VehiclesRootName = "World_Vehicles";
    private const string MiniMapRootName = "PV3D_MiniMap";
    private const string MobileUiRootName = "PV3D_MobileUI";
    private const float WorldHalfSize = 250f;
    private const float GroundPlaneScale = 50f;

    private const string PostProcessVolumeName = "PostProcessing_Volume";
    private const string PostProcessProfileName = "PV3D_PostProcess_Profile.asset";
    private const string GroundAsphaltTextureName = "PV3D_Asphalt_Noise.png";

    private static readonly Color AsphaltColor = HexToColor("52545A");
    private static readonly Color AsphaltAccentColor = HexToColor("6A6C72");
    private static readonly Color SidewalkColor = HexToColor("BDB8AA");
    private static readonly Color PlayerCarbonColor = HexToColor("0A0A12");
    private static readonly Color PlayerNeonTrimColor = HexToColor("00F0FF");
    private static readonly Color VehiclePaintColor = HexToColor("0C0C14");
    private static readonly Color VehicleNeonCyan = HexToColor("00E8FF");
    private static readonly Color VehicleNeonMagenta = HexToColor("FF2DA8");
    private static readonly Color MoonlightColor = HexToColor("7B8FBE");
    private static readonly Color AmbientSkyColor = HexToColor("0A0E1E");
    private static readonly Color BuildingGlassColor = HexToColor("0A1428");
    private static readonly Color BuildingFrameColor = HexToColor("1A2238");
    private static readonly Color NeonCyan = HexToColor("00E5FF");
    private static readonly Color NeonMagenta = HexToColor("E040FB");
    private static readonly Color PoolWaterColor = HexToColor("082840");
    private static readonly Color RampColor = HexToColor("2A3048");
    private static readonly Color WheelColor = new Color(0.08f, 0.09f, 0.12f);
    private static readonly Color TreeTrunkColor = new Color(0.12f, 0.14f, 0.18f);
    private static readonly Color TreeLeafColor = HexToColor("00C8E8");
    private static readonly Color SkyscraperColor = HexToColor("101828");
    private static readonly Color CanyonColor = HexToColor("1A1828");
    private static readonly Color HedgeColor = HexToColor("142030");

    private static readonly Vector3[] VehicleSpawnPositions = ArchitectureCityLayout.VehicleSpawnPositions;

    [MenuItem(MenuPath)]
    public static void SetupEverything()
    {
      SetupTestScene();
      MixamoCharacterSetupEditor.SetupFromMenu();
    }

    [MenuItem("Peak Velocity 3D/Rebuild City Layout")]
    public static void RebuildCityLayout()
    {
      Undo.SetCurrentGroupName("Rebuild City Layout");
      var undoGroup = Undo.GetCurrentGroup();

      EnsureAssetFolders();
      ArchitectureCitySetupEditor.PrepareArchitectureAssets();
      var roadMaterial = GetOrCreateWetRoadMaterial();
      var roadLineMaterial = GetOrCreateRoadLineMaterial();
      GenerateArchitectureCity(roadMaterial, roadLineMaterial);
      ApplyEditorSourceCityTheme();

      EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
      Undo.CollapseUndoOperations(undoGroup);
      Debug.Log("[Peak Velocity 3D] City layout rebuilt — three-zone grid (V4).");

      if (Application.isBatchMode)
      {
        EditorSceneManager.SaveOpenScenes();
      }
    }

    public static void SetupTestScene()
    {
      if (!ValidateHijackableLayer())
      {
        return;
      }

      Undo.SetCurrentGroupName("Peak Velocity 3D Setup Test Scene");
      var undoGroup = Undo.GetCurrentGroup();

      EnsureAssetFolders();
      var asphaltMaterial = GetOrCreateAsphaltMaterial();
      var roadMaterial = GetOrCreateWetRoadMaterial();
      var roadLineMaterial = GetOrCreateRoadLineMaterial();
      var playerBodyMaterial = GetOrCreateCarbonFiberMaterial();
      var playerNeonMaterial = GetOrCreateNeonEmissiveMaterial("PV3D_Player_Neon", PlayerNeonTrimColor, 5.5f);
      var vehiclePaintMaterial = GetOrCreateMetallicPaintMaterial();
      var vehicleNeonCyan = GetOrCreateNeonEmissiveMaterial("PV3D_Vehicle_Neon_Cyan", VehicleNeonCyan, 6.5f);
      var vehicleNeonMagenta = GetOrCreateNeonEmissiveMaterial("PV3D_Vehicle_Neon_Magenta", VehicleNeonMagenta, 6.5f);
      var wheelMaterial = GetOrCreateUrpMaterial("PV3D_Wheel", WheelColor, smoothness: 0.82f, metallic: 0.92f);

      var ground = FindOrCreateGround(asphaltMaterial);
      ArchitectureCitySetupEditor.PrepareArchitectureAssets();
      GenerateArchitectureCity(roadMaterial, roadLineMaterial);
      var player = FindOrCreatePlayer(playerBodyMaterial, playerNeonMaterial);
      SpawnWorldVehicles(vehiclePaintMaterial, vehicleNeonCyan, vehicleNeonMagenta, wheelMaterial);

      SetupAtmosphere();
      SetupLighting();
      SetupPostProcessing();
      SetupReflectionProbes();
      ApplyEditorSourceCityTheme();
      WireReferences(player);
      SetupCamera(player.transform);
      SetupMiniMap(player.transform);
      SetupMobileUi();
      MarkSceneConfigured();
      PeakVelocityVisualSettings.StabilizePlayModeShadows();

      Selection.activeGameObject = player;
      EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
      Undo.CollapseUndoOperations(undoGroup);

      Debug.Log(
        "[Peak Velocity 3D] Full setup complete (architecture city, UI, graphics, Mixamo character).\n" +
        "  1. Press PLAY — explore the model-based city layout\n" +
        "  2. Mobile: joystick + action buttons | drag screen to orbit camera\n" +
        "  3. Desktop: WASD | Shift dash | Space jump | E hijack | Q eject");
    }

    public static void ApplyCinematicGraphicsOnly()
    {
      Undo.SetCurrentGroupName("Apply Cinematic Graphics");
      var undoGroup = Undo.GetCurrentGroup();

      EnsureAssetFolders();
      GetOrCreatePostProcessProfile();
      SetupAtmosphere();
      SetupLighting();
      SetupPostProcessing();
      SetupReflectionProbes();
      SetupCinematicDirector();
      MarkSceneConfigured();
      PeakVelocityVisualSettings.StabilizePlayModeShadows();

      var mainCamera = Camera.main;
      if (mainCamera != null)
      {
        var cameraData = mainCamera.GetComponent<UniversalAdditionalCameraData>();
        if (cameraData != null)
        {
          Undo.RecordObject(cameraData, "Upgrade Camera AA");
          cameraData.antialiasingQuality = AntialiasingQuality.High;
        }
      }

      EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
      Undo.CollapseUndoOperations(undoGroup);
      Debug.Log("[Peak Velocity 3D] Cinematic atmosphere, post FX, and reflection probes applied.");
    }

    private static bool ValidateHijackableLayer()
    {
      var layerName = LayerMask.LayerToName(HijackableLayerIndex);
      if (layerName != HijackableLayerName)
      {
        Debug.LogError(
          $"[Peak Velocity 3D] Layer {HijackableLayerIndex} must be named \"{HijackableLayerName}\". " +
          $"Currently it is \"{layerName}\". " +
          "Open Edit → Project Settings → Tags and Layers and fix User Layer 8.");
        return false;
      }

      return true;
    }

    private static void EnsureAssetFolders()
    {
      if (!AssetDatabase.IsValidFolder(MaterialsFolder))
      {
        AssetDatabase.CreateFolder("Assets", "Materials");
      }

      if (!AssetDatabase.IsValidFolder(TexturesFolder))
      {
        AssetDatabase.CreateFolder(MaterialsFolder, "Textures");
      }
    }

    private static Color HexToColor(string hex)
    {
      if (ColorUtility.TryParseHtmlString($"#{hex}", out var color))
      {
        return color;
      }

      return Color.magenta;
    }

    private static Material GetOrCreateUrpMaterial(
      string materialName,
      Color color,
      float smoothness = 0.35f,
      float metallic = 0.02f)
    {
      var path = $"{MaterialsFolder}/{materialName}.mat";
      var material = AssetDatabase.LoadAssetAtPath<Material>(path);

      var shader = Shader.Find(UrpLitShaderName);
      if (shader == null)
      {
        Debug.LogWarning(
          $"[Peak Velocity 3D] Shader \"{UrpLitShaderName}\" not found. Falling back to Standard.");
        shader = Shader.Find("Standard");
      }

      if (material == null)
      {
        material = new Material(shader);
        AssetDatabase.CreateAsset(material, path);
      }
      else if (material.shader != shader && shader != null)
      {
        material.shader = shader;
      }

      ConfigurePrototypeMaterial(material, color, smoothness, metallic);
      EditorUtility.SetDirty(material);
      AssetDatabase.SaveAssets();
      return material;
    }

    private static Material GetOrCreateNeonEmissiveMaterial(
      string materialName,
      Color color,
      float emissionIntensity)
    {
      var material = GetOrCreateUrpMaterial(materialName, color, smoothness: 0.92f, metallic: 0f);
      ApplyEmission(material, color, emissionIntensity);
      EditorUtility.SetDirty(material);
      AssetDatabase.SaveAssets();
      return material;
    }

    private static Material GetOrCreateCarbonFiberMaterial()
    {
      var material = GetOrCreateUrpMaterial(
        "PV3D_Player_Carbon",
        PlayerCarbonColor,
        smoothness: 0.78f,
        metallic: 0.88f);
      EditorUtility.SetDirty(material);
      return material;
    }

    private static Material GetOrCreateMetallicPaintMaterial()
    {
      return GetOrCreateUrpMaterial(
        "PV3D_Vehicle_Paint",
        VehiclePaintColor,
        smoothness: 0.94f,
        metallic: 0.96f);
    }

    private static Material GetOrCreateWetRoadMaterial()
    {
      var material = GetOrCreateAsphaltMaterial("PV3D_Road");
      ConfigurePrototypeMaterial(material, AsphaltColor, smoothness: 0.45f, metallic: 0.05f);
      EditorUtility.SetDirty(material);
      return material;
    }

    private static Material GetOrCreateRoadLineMaterial()
    {
      return GetOrCreateUrpMaterial(
        "PV3D_Road_Line",
        new Color(0.92f, 0.92f, 0.9f, 1f),
        smoothness: 0.2f,
        metallic: 0f);
    }

    private static Material GetOrCreateGlassMaterial()
    {
      var material = GetOrCreateUrpMaterial(
        "PV3D_Building_Glass",
        BuildingGlassColor,
        smoothness: 0.95f,
        metallic: 0.65f);
      ApplyEmission(material, new Color(0.08f, 0.18f, 0.35f), 0.6f);
      EditorUtility.SetDirty(material);
      return material;
    }

    private static Material GetOrCreatePoolWaterMaterial()
    {
      var material = GetOrCreateUrpMaterial(
        "PV3D_Pool_Water",
        PoolWaterColor,
        smoothness: 0.98f,
        metallic: 0.15f);
      ApplyEmission(material, new Color(0.05f, 0.35f, 0.55f), 1.2f);
      EditorUtility.SetDirty(material);
      return material;
    }

    private static Material GetOrCreateAsphaltMaterial(string materialName = "PV3D_Ground")
    {
      var materialPath = $"{MaterialsFolder}/{materialName}.mat";
      var texturePath = $"{TexturesFolder}/{GroundAsphaltTextureName}";
      var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
      var asphaltTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);

      if (asphaltTexture == null)
      {
        asphaltTexture = CreateAsphaltNoiseTexture(256);
        var pngBytes = asphaltTexture.EncodeToPNG();
        System.IO.File.WriteAllBytes(texturePath, pngBytes);
        AssetDatabase.ImportAsset(texturePath);

        var importer = AssetImporter.GetAtPath(texturePath) as TextureImporter;
        if (importer != null)
        {
          importer.wrapMode = TextureWrapMode.Repeat;
          importer.filterMode = FilterMode.Bilinear;
          importer.textureCompression = TextureImporterCompression.Compressed;
          importer.SaveAndReimport();
        }

        asphaltTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
      }

      var shader = Shader.Find(UrpLitShaderName) ?? Shader.Find("Standard");
      if (material == null)
      {
        material = new Material(shader);
        AssetDatabase.CreateAsset(material, materialPath);
      }
      else if (material.shader != shader && shader != null)
      {
        material.shader = shader;
      }

      ConfigurePrototypeMaterial(material, SidewalkColor, smoothness: 0.25f, metallic: 0f);

      if (asphaltTexture != null)
      {
        if (material.HasProperty("_BaseMap"))
        {
          material.SetTexture("_BaseMap", asphaltTexture);
          material.SetTextureScale("_BaseMap", new Vector2(80f, 80f));
        }

        if (material.HasProperty("_MainTex"))
        {
          material.SetTexture("_MainTex", asphaltTexture);
          material.mainTextureScale = new Vector2(80f, 80f);
        }
      }

      EditorUtility.SetDirty(material);
      AssetDatabase.SaveAssets();
      return material;
    }

    private static void ApplyEmission(Material material, Color color, float emissionIntensity)
    {
      if (material.HasProperty("_EmissionColor"))
      {
        material.SetColor("_EmissionColor", color * emissionIntensity);
      }

      material.EnableKeyword("_EMISSION");
      material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
    }

    private static Texture2D CreateAsphaltNoiseTexture(int resolution)
    {
      var texture = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false)
      {
        filterMode = FilterMode.Bilinear,
        wrapMode = TextureWrapMode.Repeat
      };

      var random = new System.Random(4242);
      for (var y = 0; y < resolution; y++)
      {
        for (var x = 0; x < resolution; x++)
        {
          var noise = (float)random.NextDouble() * 0.08f;
          var seam = (x % 32 == 0 || y % 32 == 0) ? 0.06f : 0f;
          var value = Mathf.Clamp01(noise + seam);
          var color = Color.Lerp(AsphaltColor, AsphaltAccentColor, value);
          texture.SetPixel(x, y, color);
        }
      }

      texture.Apply();
      return texture;
    }

    private static void ConfigurePrototypeMaterial(
      Material material,
      Color color,
      float smoothness,
      float metallic = 0.02f)
    {
      if (material.HasProperty("_BaseColor"))
      {
        material.SetColor("_BaseColor", color);
      }

      if (material.HasProperty("_Color"))
      {
        material.SetColor("_Color", color);
      }

      material.color = color;

      if (material.HasProperty("_Smoothness"))
      {
        material.SetFloat("_Smoothness", smoothness);
      }

      if (material.HasProperty("_Metallic"))
      {
        material.SetFloat("_Metallic", metallic);
      }
    }

    private static void SetupPostProcessing()
    {
      var volumeObject = GameObject.Find(PostProcessVolumeName);
      if (volumeObject == null)
      {
        volumeObject = new GameObject(PostProcessVolumeName);
        Undo.RegisterCreatedObjectUndo(volumeObject, "Create Post Processing Volume");
      }

      var volume = volumeObject.GetComponent<Volume>();
      if (volume == null)
      {
        volume = Undo.AddComponent<Volume>(volumeObject);
      }

      volume.isGlobal = true;
      volume.priority = 10f;
      volume.weight = 1f;
      volume.profile = GetOrCreatePostProcessProfile();
      PeakVelocityVisualSettings.DisableConflictingGlobalVolume();

      EditorUtility.SetDirty(volume);
    }

    private static VolumeProfile GetOrCreatePostProcessProfile()
    {
      var profilePath = $"{MaterialsFolder}/{PostProcessProfileName}";
      var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
      if (profile == null)
      {
        profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, profilePath);
      }

      PeakVelocityVisualSettings.ConfigurePostProfile(profile);

      EditorUtility.SetDirty(profile);
      AssetDatabase.SaveAssets();
      return profile;
    }

    private static void ConfigureBloom(VolumeProfile profile)
    {
      if (!profile.TryGet(out Bloom bloom))
      {
        bloom = profile.Add<Bloom>(true);
      }

      bloom.active = true;
      bloom.threshold.Override(0.85f);
      bloom.intensity.Override(2.1f);
      bloom.scatter.Override(0.72f);
      bloom.tint.Override(new Color(0.75f, 0.92f, 1f, 1f));
      bloom.highQualityFiltering.Override(true);
      bloom.maxIterations.Override(6);
    }

    private static void ConfigureTonemapping(VolumeProfile profile)
    {
      if (!profile.TryGet(out Tonemapping tonemapping))
      {
        tonemapping = profile.Add<Tonemapping>(true);
      }

      tonemapping.active = true;
      tonemapping.mode.Override(TonemappingMode.ACES);
    }

    private static void ConfigureColorAdjustments(VolumeProfile profile)
    {
      if (!profile.TryGet(out ColorAdjustments adjustments))
      {
        adjustments = profile.Add<ColorAdjustments>(true);
      }

      adjustments.active = true;
      adjustments.postExposure.Override(0.15f);
      adjustments.contrast.Override(18f);
      adjustments.saturation.Override(22f);
      adjustments.colorFilter.Override(new Color(0.92f, 0.95f, 1.05f, 1f));
    }

    private static void ConfigureSplitToning(VolumeProfile profile)
    {
      if (!profile.TryGet(out SplitToning splitToning))
      {
        splitToning = profile.Add<SplitToning>(true);
      }

      splitToning.active = true;
      splitToning.shadows.Override(new Color(0.1f, 0.35f, 0.55f));
      splitToning.highlights.Override(new Color(0.85f, 0.35f, 0.65f));
      splitToning.balance.Override(-8f);
    }

    private static void ConfigureChromaticAberration(VolumeProfile profile)
    {
      if (!profile.TryGet(out ChromaticAberration chromatic))
      {
        chromatic = profile.Add<ChromaticAberration>(true);
      }

      chromatic.active = true;
      chromatic.intensity.Override(0.12f);
    }

    private static void ConfigureFilmGrain(VolumeProfile profile)
    {
      if (!profile.TryGet(out FilmGrain grain))
      {
        grain = profile.Add<FilmGrain>(true);
      }

      grain.active = true;
      grain.type.Override(FilmGrainLookup.Medium1);
      grain.intensity.Override(0.18f);
      grain.response.Override(0.65f);
    }

    private static void ConfigureMotionBlur(VolumeProfile profile)
    {
      if (!profile.TryGet(out MotionBlur motionBlur))
      {
        motionBlur = profile.Add<MotionBlur>(true);
      }

      motionBlur.active = false;
      motionBlur.quality.Override(MotionBlurQuality.High);
      motionBlur.intensity.Override(0f);
      motionBlur.clamp.Override(0.08f);
    }

    private static void ConfigureShadowsMidtonesHighlights(VolumeProfile profile)
    {
      if (!profile.TryGet(out ShadowsMidtonesHighlights grading))
      {
        grading = profile.Add<ShadowsMidtonesHighlights>(true);
      }

      grading.active = true;
      grading.shadows.Override(new Vector4(0.92f, 0.98f, 1.12f, 0.12f));
      grading.midtones.Override(new Vector4(1.02f, 1f, 1.04f, 0.08f));
      grading.highlights.Override(new Vector4(1.06f, 0.98f, 1.08f, 0.14f));
      grading.shadowsStart.Override(0f);
      grading.shadowsEnd.Override(0.38f);
      grading.highlightsStart.Override(0.55f);
      grading.highlightsEnd.Override(1f);
    }

    private static void ConfigureVignette(VolumeProfile profile)
    {
      if (!profile.TryGet(out Vignette vignette))
      {
        vignette = profile.Add<Vignette>(true);
      }

      vignette.active = true;
      vignette.intensity.Override(0.28f);
      vignette.smoothness.Override(0.42f);
      vignette.color.Override(new Color(0.04f, 0.06f, 0.14f, 1f));
    }

    private static void SetupLighting()
    {
      PeakVelocityVisualSettings.ApplyDayLighting();
      PeakVelocityVisualSettings.DisableNeonFillLights();
    }

    private static void SetupAtmosphere()
    {
      PeakVelocityVisualSettings.ApplyDayAtmosphere();

      var skyShader = Shader.Find("Skybox/Procedural");
      if (skyShader != null)
      {
        var skyPath = $"{MaterialsFolder}/PV3D_Skybox.mat";
        var skyMaterial = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
        if (skyMaterial == null)
        {
          skyMaterial = new Material(skyShader);
          AssetDatabase.CreateAsset(skyMaterial, skyPath);
        }

        skyMaterial.SetColor("_SkyTint", new Color(0.42f, 0.62f, 0.95f));
        skyMaterial.SetColor("_GroundColor", new Color(0.52f, 0.5f, 0.45f));
        skyMaterial.SetFloat("_SunSize", 0.045f);
        skyMaterial.SetFloat("_SunSizeConvergence", 5f);
        skyMaterial.SetFloat("_AtmosphereThickness", 1f);
        skyMaterial.SetFloat("_Exposure", 1.35f);
        RenderSettings.skybox = skyMaterial;
        RenderSettings.fog = false;
        EditorUtility.SetDirty(skyMaterial);
      }
    }

    private static void ApplyEditorSourceCityTheme()
    {
      var fillLights = GameObject.Find(PeakVelocityVisualSettings.FillLightsName);
      if (fillLights != null)
      {
        fillLights.SetActive(false);
      }

      var volumeObject = GameObject.Find(PeakVelocityVisualSettings.PostProcessVolumeName);
      if (volumeObject != null)
      {
        var volume = volumeObject.GetComponent<Volume>();
        if (volume != null && volume.profile != null)
        {
          PeakVelocityVisualSettings.ConfigureSourceCityPostProfile(volume.profile);
          EditorUtility.SetDirty(volume.profile);
        }
      }

      var director = GameObject.Find("PV3D_VisualDirector");
      if (director != null)
      {
        var cinematic = director.GetComponent<CinematicVisualDirector>();
        if (cinematic != null)
        {
          cinematic.enabled = false;
        }
      }
    }

    private static void MarkSceneConfigured()
    {
      var existing = GameObject.Find(PeakVelocitySceneBootstrap.ObjectName);
      if (existing != null)
      {
        return;
      }

      var bootstrap = new GameObject(PeakVelocitySceneBootstrap.ObjectName);
      bootstrap.AddComponent<PeakVelocitySceneBootstrap>();
      Undo.RegisterCreatedObjectUndo(bootstrap, "Mark Peak Velocity Scene Configured");
    }

    private static void SetupReflectionProbes()
    {
      var existing = GameObject.Find("PV3D_ReflectionProbes");
      if (existing != null)
      {
        Undo.DestroyObjectImmediate(existing);
      }

      var root = new GameObject("PV3D_ReflectionProbes");
      Undo.RegisterCreatedObjectUndo(root, "Create Reflection Probes");

      var probePositions = new[]
      {
        new Vector3(0f, 6f, 0f),
        new Vector3(140f, 12f, 60f),
        new Vector3(140f, 18f, 140f),
        new Vector3(-80f, 8f, -80f),
      };

      for (var i = 0; i < probePositions.Length; i++)
      {
        var probeObject = new GameObject($"ReflectionProbe_{i}");
        probeObject.transform.SetParent(root.transform, false);
        probeObject.transform.position = probePositions[i];
        var probe = probeObject.AddComponent<ReflectionProbe>();
        probe.size = new Vector3(120f, 40f, 120f);
        probe.resolution = 128;
        probe.hdr = true;
        probe.shadowDistance = 40f;
        probe.intensity = 1.2f;
        probe.boxProjection = true;
        Undo.RegisterCreatedObjectUndo(probeObject, $"Create ReflectionProbe_{i}");
      }
    }

    private static void SetupCinematicDirector()
    {
      var existing = GameObject.Find("PV3D_VisualDirector");
      if (existing != null)
      {
        Undo.DestroyObjectImmediate(existing);
      }

      var root = new GameObject("PV3D_VisualDirector");
      Undo.RegisterCreatedObjectUndo(root, "Create Cinematic Visual Director");
      root.AddComponent<CinematicVisualDirector>();
    }

    private static GameObject FindOrCreateGround(Material groundMaterial)
    {
      var ground = GameObject.Find(GroundName);
      var created = ground == null;

      if (created)
      {
        ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = GroundName;
        Undo.RegisterCreatedObjectUndo(ground, "Create Ground Plane");
      }
      else
      {
        Undo.RecordObject(ground.transform, "Update Ground Plane");
      }

      ground.transform.position = Vector3.zero;
      ground.transform.rotation = Quaternion.identity;
      ground.transform.localScale = new Vector3(GroundPlaneScale, 1f, GroundPlaneScale);
      ApplyMaterial(ground, groundMaterial);

      return ground;
    }

    private static void GenerateArchitectureCity(Material roadMaterial, Material roadAccentMaterial)
    {
      var environmentRoot = GameObject.Find(EnvironmentRootName);
      if (environmentRoot == null)
      {
        environmentRoot = new GameObject(EnvironmentRootName);
        Undo.RegisterCreatedObjectUndo(environmentRoot, "Create Environment Root");
      }

      for (var i = environmentRoot.transform.childCount - 1; i >= 0; i--)
      {
        Undo.DestroyObjectImmediate(environmentRoot.transform.GetChild(i).gameObject);
      }

      ArchitectureCityBuilder.BuildEnvironment(environmentRoot.transform, roadMaterial, roadAccentMaterial);

      var cityRoot = environmentRoot.transform.Find(ArchitectureCityLayout.CityRootName);
      if (cityRoot != null)
      {
        Undo.RegisterCreatedObjectUndo(cityRoot.gameObject, "Build Architecture City");
      }
    }

    private static void GenerateOpenWorld(
      Material buildingMaterial,
      Material buildingGlassMaterial,
      Material neonCyanMaterial,
      Material neonMagentaMaterial,
      Material poolWaterMaterial,
      Material rampMaterial,
      Material treeTrunkMaterial,
      Material treeLeafMaterial,
      Material hedgeMaterial,
      Material roadMaterial,
      Material roadNeonMaterial,
      Material skyscraperMaterial,
      Material canyonMaterial)
    {
      var environmentRoot = GameObject.Find(EnvironmentRootName);
      if (environmentRoot == null)
      {
        environmentRoot = new GameObject(EnvironmentRootName);
        Undo.RegisterCreatedObjectUndo(environmentRoot, "Create Environment Root");
      }

      ClearChildren(environmentRoot.transform);

      var random = new System.Random(1337);
      GenerateCentralPlaza(
        environmentRoot.transform,
        random,
        poolWaterMaterial,
        neonCyanMaterial,
        neonMagentaMaterial,
        treeTrunkMaterial,
        treeLeafMaterial,
        hedgeMaterial);
      GenerateCityDistrict(
        environmentRoot.transform,
        random,
        roadMaterial,
        roadNeonMaterial,
        skyscraperMaterial,
        buildingGlassMaterial,
        neonCyanMaterial,
        neonMagentaMaterial);
      GenerateCanyonDistrict(environmentRoot.transform, random, canyonMaterial, rampMaterial);
      CreateSpawnLandmark(environmentRoot.transform, buildingMaterial, buildingGlassMaterial, neonCyanMaterial);
    }

    private static void GenerateCentralPlaza(
      Transform parent,
      System.Random random,
      Material poolWaterMaterial,
      Material neonCyanMaterial,
      Material neonMagentaMaterial,
      Material trunkMaterial,
      Material leafMaterial,
      Material hedgeMaterial)
    {
      var plazaRoot = new GameObject("Central_Plaza");
      plazaRoot.transform.SetParent(parent, false);
      Undo.RegisterCreatedObjectUndo(plazaRoot, "Create Central Plaza");

      CreatePool(plazaRoot.transform, "Plaza_Pool_Main", new Vector3(0f, 0.02f, 8f), new Vector3(22f, 0.04f, 14f), poolWaterMaterial, neonCyanMaterial);
      CreatePool(plazaRoot.transform, "Plaza_Pool_North", new Vector3(-28f, 0.02f, -18f), new Vector3(14f, 0.04f, 10f), poolWaterMaterial, neonMagentaMaterial);
      CreatePool(plazaRoot.transform, "Plaza_Pool_East", new Vector3(32f, 0.02f, 22f), new Vector3(12f, 0.04f, 18f), poolWaterMaterial, neonCyanMaterial);

      for (var i = 0; i < 24; i++)
      {
        var angle = (float)random.NextDouble() * Mathf.PI * 2f;
        var radius = 18f + (float)random.NextDouble() * 42f;
        var position = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
        CreateNeonPalm(plazaRoot.transform, $"Neon_Palm_{i}", position, trunkMaterial, leafMaterial, random);
      }

      for (var i = 0; i < 16; i++)
      {
        var angle = (float)random.NextDouble() * Mathf.PI * 2f;
        var radius = 10f + (float)random.NextDouble() * 30f;
        var position = new Vector3(Mathf.Cos(angle) * radius, 0.35f, Mathf.Sin(angle) * radius);
        CreatePlanter(plazaRoot.transform, $"Planter_{i}", position, hedgeMaterial, i % 2 == 0 ? neonCyanMaterial : neonMagentaMaterial);
      }
    }

    private static void CreatePool(
      Transform parent,
      string name,
      Vector3 position,
      Vector3 scale,
      Material waterMaterial,
      Material edgeNeonMaterial)
    {
      var pool = GameObject.CreatePrimitive(PrimitiveType.Cube);
      pool.name = name;
      pool.transform.SetParent(parent, false);
      pool.transform.position = position;
      pool.transform.localScale = scale;
      Object.DestroyImmediate(pool.GetComponent<BoxCollider>());
      ApplyMaterial(pool, waterMaterial);
      Undo.RegisterCreatedObjectUndo(pool, $"Create {name}");

      CreateNeonStrip(parent, $"{name}_Edge_F", position + new Vector3(0f, 0.08f, scale.z * 0.5f), new Vector3(scale.x, 0.06f, 0.12f), edgeNeonMaterial);
      CreateNeonStrip(parent, $"{name}_Edge_B", position + new Vector3(0f, 0.08f, -scale.z * 0.5f), new Vector3(scale.x, 0.06f, 0.12f), edgeNeonMaterial);
      CreateNeonStrip(parent, $"{name}_Edge_L", position + new Vector3(-scale.x * 0.5f, 0.08f, 0f), new Vector3(0.12f, 0.06f, scale.z), edgeNeonMaterial);
      CreateNeonStrip(parent, $"{name}_Edge_R", position + new Vector3(scale.x * 0.5f, 0.08f, 0f), new Vector3(0.12f, 0.06f, scale.z), edgeNeonMaterial);
    }

    private static void CreateNeonPalm(
      Transform parent,
      string name,
      Vector3 position,
      Material trunkMaterial,
      Material leafMaterial,
      System.Random random)
    {
      var palmRoot = new GameObject(name);
      palmRoot.transform.SetParent(parent, false);
      palmRoot.transform.position = position;
      Undo.RegisterCreatedObjectUndo(palmRoot, $"Create {name}");

      var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
      trunk.name = "Trunk";
      trunk.transform.SetParent(palmRoot.transform, false);
      trunk.transform.localPosition = new Vector3(0f, 2.8f, 0f);
      trunk.transform.localScale = new Vector3(0.22f, 2.8f, 0.22f);
      Object.DestroyImmediate(trunk.GetComponent<CapsuleCollider>());
      ApplyMaterial(trunk, trunkMaterial);

      for (var i = 0; i < 5; i++)
      {
        var frond = GameObject.CreatePrimitive(PrimitiveType.Cube);
        frond.name = $"Frond_{i}";
        frond.transform.SetParent(palmRoot.transform, false);
        frond.transform.localPosition = new Vector3(0f, 5.4f, 0f);
        frond.transform.localRotation = Quaternion.Euler(25f + i * 8f, i * 72f, 0f);
        frond.transform.localScale = new Vector3(0.08f, 0.08f, 2.8f + (float)random.NextDouble());
        Object.DestroyImmediate(frond.GetComponent<BoxCollider>());
        ApplyMaterial(frond, leafMaterial);
      }
    }

    private static void CreatePlanter(
      Transform parent,
      string name,
      Vector3 position,
      Material planterMaterial,
      Material neonMaterial)
    {
      var planter = GameObject.CreatePrimitive(PrimitiveType.Cube);
      planter.name = name;
      planter.transform.SetParent(parent, false);
      planter.transform.position = position;
      planter.transform.localScale = new Vector3(2.4f, 0.7f, 2.4f);
      Object.DestroyImmediate(planter.GetComponent<BoxCollider>());
      ApplyMaterial(planter, planterMaterial);
      Undo.RegisterCreatedObjectUndo(planter, $"Create {name}");

      CreateNeonStrip(parent, $"{name}_Rim", position + Vector3.up * 0.42f, new Vector3(2.5f, 0.05f, 2.5f), neonMaterial);
    }

    private static void GenerateCityDistrict(
      Transform parent,
      System.Random random,
      Material roadMaterial,
      Material roadNeonMaterial,
      Material skyscraperMaterial,
      Material glassMaterial,
      Material neonCyanMaterial,
      Material neonMagentaMaterial)
    {
      var cityRoot = new GameObject("City_District");
      cityRoot.transform.SetParent(parent, false);
      Undo.RegisterCreatedObjectUndo(cityRoot, "Create City District");

      const int roadSpacing = 36;
      const int minCoord = 60;
      const int maxCoord = 220;

      for (var x = minCoord; x <= maxCoord; x += roadSpacing)
      {
        CreateRoadStrip(
          cityRoot.transform,
          $"Road_NS_{x}",
          new Vector3(x, 0.05f, 20f),
          new Vector3(5f, 0.1f, 260f),
          roadMaterial);
        CreateNeonStrip(
          cityRoot.transform,
          $"Road_NS_{x}_Lane_L",
          new Vector3(x - 1.8f, 0.12f, 20f),
          new Vector3(0.15f, 0.02f, 260f),
          roadNeonMaterial);
        CreateNeonStrip(
          cityRoot.transform,
          $"Road_NS_{x}_Lane_R",
          new Vector3(x + 1.8f, 0.12f, 20f),
          new Vector3(0.15f, 0.02f, 260f),
          roadNeonMaterial);
      }

      for (var z = -80; z <= 180; z += roadSpacing)
      {
        CreateRoadStrip(
          cityRoot.transform,
          $"Road_EW_{z}",
          new Vector3(140f, 0.05f, z),
          new Vector3(220f, 0.1f, 5f),
          roadMaterial);
        CreateNeonStrip(
          cityRoot.transform,
          $"Road_EW_{z}_Lane",
          new Vector3(140f, 0.12f, z),
          new Vector3(220f, 0.02f, 0.15f),
          roadNeonMaterial);
      }

      CreateElevatedHighway(cityRoot.transform, new Vector3(100f, 6f, 40f), new Vector3(180f, 0.35f, 8f), roadMaterial, roadNeonMaterial);
      CreateElevatedHighway(cityRoot.transform, new Vector3(160f, 10f, 120f), new Vector3(140f, 0.35f, 7f), roadMaterial, roadNeonMaterial);
      CreateElevatedHighway(cityRoot.transform, new Vector3(120f, 14f, 160f), new Vector3(200f, 0.35f, 7f), roadMaterial, roadNeonMaterial);

      for (var x = minCoord; x <= maxCoord; x += roadSpacing)
      {
        for (var z = -70; z <= 170; z += roadSpacing)
        {
          if (random.NextDouble() < 0.14d)
          {
            continue;
          }

          var height = 28f + (float)random.NextDouble() * 52f;
          var footprint = 9f + (float)random.NextDouble() * 10f;
          var useCyan = random.NextDouble() > 0.5d;
          CreateSkyscraper(
            cityRoot.transform,
            $"Skyscraper_{x}_{z}",
            new Vector3(x, 0f, z),
            new Vector3(footprint, height, footprint),
            skyscraperMaterial,
            glassMaterial,
            useCyan ? neonCyanMaterial : neonMagentaMaterial,
            random);
        }
      }
    }

    private static void CreateElevatedHighway(
      Transform parent,
      Vector3 position,
      Vector3 scale,
      Material roadMaterial,
      Material neonMaterial)
    {
      var highway = GameObject.CreatePrimitive(PrimitiveType.Cube);
      highway.name = $"Elevated_Highway_{position.x}_{position.z}";
      highway.transform.SetParent(parent, false);
      highway.transform.position = position;
      highway.transform.localScale = scale;
      ApplyMaterial(highway, roadMaterial);
      Undo.RegisterCreatedObjectUndo(highway, "Create Elevated Highway");

      CreateNeonStrip(parent, $"{highway.name}_Edge_L", position + new Vector3(0f, scale.y * 0.55f, -scale.z * 0.5f), new Vector3(scale.x, 0.08f, 0.12f), neonMaterial);
      CreateNeonStrip(parent, $"{highway.name}_Edge_R", position + new Vector3(0f, scale.y * 0.55f, scale.z * 0.5f), new Vector3(scale.x, 0.08f, 0.12f), neonMaterial);

      for (var i = -3; i <= 3; i++)
      {
        var pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pillar.name = $"{highway.name}_Pillar_{i}";
        pillar.transform.SetParent(parent, false);
        pillar.transform.position = new Vector3(position.x + i * (scale.x / 6f), position.y * 0.45f, position.z);
        pillar.transform.localScale = new Vector3(1.2f, position.y * 0.9f, 1.2f);
        ApplyMaterial(pillar, roadMaterial);
        Undo.RegisterCreatedObjectUndo(pillar, "Create Highway Pillar");
      }
    }

    private static void CreateSkyscraper(
      Transform parent,
      string name,
      Vector3 groundPosition,
      Vector3 size,
      Material frameMaterial,
      Material glassMaterial,
      Material neonMaterial,
      System.Random random)
    {
      var towerRoot = new GameObject(name);
      towerRoot.transform.SetParent(parent, false);
      towerRoot.transform.position = groundPosition;
      Undo.RegisterCreatedObjectUndo(towerRoot, $"Create {name}");

      var basePlatform = GameObject.CreatePrimitive(PrimitiveType.Cube);
      basePlatform.name = "Base";
      basePlatform.transform.SetParent(towerRoot.transform, false);
      basePlatform.transform.localPosition = new Vector3(0f, 1.2f, 0f);
      basePlatform.transform.localScale = new Vector3(size.x * 1.15f, 2.4f, size.z * 1.15f);
      ApplyMaterial(basePlatform, frameMaterial);

      var tower = GameObject.CreatePrimitive(PrimitiveType.Cube);
      tower.name = "Tower";
      tower.transform.SetParent(towerRoot.transform, false);
      tower.transform.localPosition = new Vector3(0f, 2.4f + size.y * 0.5f, 0f);
      tower.transform.localScale = new Vector3(size.x * 0.92f, size.y, size.z * 0.92f);
      ApplyMaterial(tower, glassMaterial);

      var halfX = size.x * 0.46f;
      var halfZ = size.z * 0.46f;
      var towerCenterY = 2.4f + size.y * 0.5f;
      CreateNeonStripLocal(towerRoot.transform, "Neon_FL", new Vector3(-halfX, towerCenterY, -halfZ), new Vector3(0.18f, size.y, 0.18f), neonMaterial);
      CreateNeonStripLocal(towerRoot.transform, "Neon_FR", new Vector3(halfX, towerCenterY, -halfZ), new Vector3(0.18f, size.y, 0.18f), neonMaterial);
      CreateNeonStripLocal(towerRoot.transform, "Neon_BL", new Vector3(-halfX, towerCenterY, halfZ), new Vector3(0.18f, size.y, 0.18f), neonMaterial);
      CreateNeonStripLocal(towerRoot.transform, "Neon_BR", new Vector3(halfX, towerCenterY, halfZ), new Vector3(0.18f, size.y, 0.18f), neonMaterial);

      var bandCount = Mathf.Max(3, Mathf.RoundToInt(size.y / 12f));
      for (var b = 0; b < bandCount; b++)
      {
        var bandY = 6f + b * (size.y / bandCount);
        CreateNeonStripLocal(
          towerRoot.transform,
          $"WindowBand_{b}",
          new Vector3(0f, bandY, halfZ + 0.1f),
          new Vector3(size.x * 0.85f, 0.12f, 0.08f),
          neonMaterial);
      }

      var spire = GameObject.CreatePrimitive(PrimitiveType.Cube);
      spire.name = "Spire";
      spire.transform.SetParent(towerRoot.transform, false);
      spire.transform.localPosition = new Vector3(0f, 2.4f + size.y + 3f, 0f);
      spire.transform.localScale = new Vector3(size.x * 0.15f, 6f, size.z * 0.15f);
      Object.DestroyImmediate(spire.GetComponent<BoxCollider>());
      ApplyMaterial(spire, frameMaterial);

      if (random.NextDouble() > 0.35d)
      {
        var lightObject = new GameObject("RooftopLight");
        lightObject.transform.SetParent(towerRoot.transform, false);
        lightObject.transform.localPosition = new Vector3(0f, 2.4f + size.y + 1f, 0f);
        var light = lightObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = neonMaterial.color;
        light.intensity = 2.5f + (float)random.NextDouble() * 2f;
        light.range = 18f + (float)random.NextDouble() * 12f;
        light.shadows = LightShadows.None;
        Undo.RegisterCreatedObjectUndo(lightObject, "Create Rooftop Light");
      }
    }

    private static void CreateNeonStripLocal(
      Transform parent,
      string name,
      Vector3 localPosition,
      Vector3 scale,
      Material neonMaterial)
    {
      var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
      strip.name = name;
      strip.transform.SetParent(parent, false);
      strip.transform.localPosition = localPosition;
      strip.transform.localScale = scale;
      Object.DestroyImmediate(strip.GetComponent<BoxCollider>());
      ApplyMaterial(strip, neonMaterial);
      Undo.RegisterCreatedObjectUndo(strip, $"Create {name}");
    }

    private static void CreateNeonStrip(
      Transform parent,
      string name,
      Vector3 position,
      Vector3 scale,
      Material neonMaterial)
    {
      var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
      strip.name = name;
      strip.transform.SetParent(parent, false);
      strip.transform.position = position;
      strip.transform.localScale = scale;
      Object.DestroyImmediate(strip.GetComponent<BoxCollider>());
      ApplyMaterial(strip, neonMaterial);
      Undo.RegisterCreatedObjectUndo(strip, $"Create {name}");
    }

    private static void GenerateCanyonDistrict(
      Transform parent,
      System.Random random,
      Material canyonMaterial,
      Material rampMaterial)
    {
      var canyonRoot = new GameObject("Canyon_District");
      canyonRoot.transform.SetParent(parent, false);
      Undo.RegisterCreatedObjectUndo(canyonRoot, "Create Canyon District");

      for (var i = 0; i < 18; i++)
      {
        var position = new Vector3(
          -70f - (float)random.NextDouble() * 140f,
          0f,
          -140f + (float)random.NextDouble() * 280f);

        var dune = GameObject.CreatePrimitive(PrimitiveType.Cube);
        dune.name = $"Canyon_Dune_{i}";
        dune.transform.SetParent(canyonRoot.transform, false);
        dune.transform.position = position + Vector3.up * 2.5f;
        dune.transform.localScale = new Vector3(
          16f + (float)random.NextDouble() * 24f,
          3f + (float)random.NextDouble() * 8f,
          12f + (float)random.NextDouble() * 20f);
        dune.transform.rotation = Quaternion.Euler(
          8f + (float)random.NextDouble() * 18f,
          (float)random.NextDouble() * 360f,
          4f);
        ApplyMaterial(dune, canyonMaterial);
        Undo.RegisterCreatedObjectUndo(dune, $"Create Canyon_Dune_{i}");
      }

      for (var i = 0; i < 8; i++)
      {
        var position = new Vector3(
          -90f - i * 14f,
          0f,
          -60f + i * 22f);
        CreateRamp(canyonRoot.transform, $"Canyon_Ramp_{i}", position, rampMaterial);
      }
    }

    private static void CreateSpawnLandmark(
      Transform parent,
      Material frameMaterial,
      Material glassMaterial,
      Material neonMaterial)
    {
      CreateSkyscraper(
        parent,
        "Spawn_Landmark",
        new Vector3(0f, 0f, -12f),
        new Vector3(10f, 38f, 10f),
        frameMaterial,
        glassMaterial,
        neonMaterial,
        new System.Random(42));
    }

    private static void CreateRoadStrip(
      Transform parent,
      string name,
      Vector3 position,
      Vector3 scale,
      Material material)
    {
      var road = GameObject.CreatePrimitive(PrimitiveType.Cube);
      road.name = name;
      road.transform.SetParent(parent, false);
      road.transform.position = position;
      road.transform.localScale = scale;
      ApplyMaterial(road, material);
      Undo.RegisterCreatedObjectUndo(road, $"Create {name}");
    }

    private static void CreateHedge(
      Transform parent,
      string name,
      Vector3 position,
      Material material,
      System.Random random)
    {
      var hedge = GameObject.CreatePrimitive(PrimitiveType.Capsule);
      hedge.name = name;
      hedge.transform.SetParent(parent, false);
      hedge.transform.position = position;
      hedge.transform.localScale = new Vector3(
        1.4f + (float)random.NextDouble(),
        1f + (float)random.NextDouble() * 0.6f,
        1.4f + (float)random.NextDouble());
      hedge.transform.rotation = Quaternion.Euler(0f, (float)random.NextDouble() * 180f, 0f);
      Object.DestroyImmediate(hedge.GetComponent<CapsuleCollider>());
      ApplyMaterial(hedge, material);
      Undo.RegisterCreatedObjectUndo(hedge, $"Create {name}");
    }

    private static GameObject SpawnWorldVehicles(
      Material vehiclePaintMaterial,
      Material vehicleNeonCyan,
      Material vehicleNeonMagenta,
      Material wheelMaterial)
    {
      var vehiclesRoot = GameObject.Find(VehiclesRootName);
      if (vehiclesRoot == null)
      {
        vehiclesRoot = new GameObject(VehiclesRootName);
        Undo.RegisterCreatedObjectUndo(vehiclesRoot, "Create Vehicles Root");
      }

      ClearChildren(vehiclesRoot.transform);

      var legacyVehicle = GameObject.Find(VehicleName);
      if (legacyVehicle != null && legacyVehicle.transform.parent != vehiclesRoot.transform)
      {
        Undo.DestroyObjectImmediate(legacyVehicle);
      }

      GameObject primaryVehicle = null;
      for (var i = 0; i < VehicleSpawnPositions.Length; i++)
      {
        var vehicleName = i == 0 ? VehicleName : $"{VehicleName}_{i + 1}";
        var yaw = (i * 47) % 360;
        var vehicle = CreateVehicleAt(
          vehiclesRoot.transform,
          vehicleName,
          VehicleSpawnPositions[i],
          Quaternion.Euler(0f, yaw, 0f),
          vehiclePaintMaterial,
          vehicleNeonCyan,
          vehicleNeonMagenta,
          wheelMaterial);

        if (i == 0)
        {
          primaryVehicle = vehicle;
        }
      }

      return primaryVehicle;
    }

    private static GameObject CreateVehicleAt(
      Transform parent,
      string name,
      Vector3 position,
      Quaternion rotation,
      Material vehiclePaintMaterial,
      Material vehicleNeonCyan,
      Material vehicleNeonMagenta,
      Material wheelMaterial)
    {
      var vehicle = new GameObject(name);
      vehicle.transform.SetParent(parent, false);
      vehicle.transform.position = position;
      vehicle.transform.rotation = rotation;
      Undo.RegisterCreatedObjectUndo(vehicle, $"Create {name}");

      var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
      body.name = "Vehicle_Body";
      body.transform.SetParent(vehicle.transform, false);
      body.transform.localPosition = new Vector3(0f, 0.28f, 0.1f);
      body.transform.localScale = new Vector3(2.15f, 0.42f, 4.6f);
      Object.DestroyImmediate(body.GetComponent<BoxCollider>());
      ApplyMaterial(body, vehiclePaintMaterial);

      var nose = GameObject.CreatePrimitive(PrimitiveType.Cube);
      nose.name = "Vehicle_Nose";
      nose.transform.SetParent(vehicle.transform, false);
      nose.transform.localPosition = new Vector3(0f, 0.22f, 2.15f);
      nose.transform.localRotation = Quaternion.Euler(-8f, 0f, 0f);
      nose.transform.localScale = new Vector3(1.85f, 0.28f, 0.9f);
      Object.DestroyImmediate(nose.GetComponent<BoxCollider>());
      ApplyMaterial(nose, vehiclePaintMaterial);

      var cabin = GameObject.CreatePrimitive(PrimitiveType.Cube);
      cabin.name = "Vehicle_Cabin";
      cabin.transform.SetParent(vehicle.transform, false);
      cabin.transform.localPosition = new Vector3(0f, 0.58f, -0.15f);
      cabin.transform.localScale = new Vector3(1.55f, 0.38f, 1.6f);
      Object.DestroyImmediate(cabin.GetComponent<BoxCollider>());
      ApplyMaterial(cabin, vehiclePaintMaterial);

      var windshield = GameObject.CreatePrimitive(PrimitiveType.Cube);
      windshield.name = "Vehicle_Windshield";
      windshield.transform.SetParent(vehicle.transform, false);
      windshield.transform.localPosition = new Vector3(0f, 0.62f, 0.55f);
      windshield.transform.localRotation = Quaternion.Euler(-32f, 0f, 0f);
      windshield.transform.localScale = new Vector3(1.4f, 0.06f, 0.75f);
      Object.DestroyImmediate(windshield.GetComponent<BoxCollider>());
      ApplyMaterial(windshield, vehiclePaintMaterial);

      var spoiler = GameObject.CreatePrimitive(PrimitiveType.Cube);
      spoiler.name = "Vehicle_Spoiler";
      spoiler.transform.SetParent(vehicle.transform, false);
      spoiler.transform.localPosition = new Vector3(0f, 0.72f, -2.15f);
      spoiler.transform.localScale = new Vector3(2.35f, 0.06f, 0.45f);
      Object.DestroyImmediate(spoiler.GetComponent<BoxCollider>());
      ApplyMaterial(spoiler, vehiclePaintMaterial);

      var wingSupportL = GameObject.CreatePrimitive(PrimitiveType.Cube);
      wingSupportL.name = "WingSupport_L";
      wingSupportL.transform.SetParent(vehicle.transform, false);
      wingSupportL.transform.localPosition = new Vector3(-0.85f, 0.58f, -2f);
      wingSupportL.transform.localScale = new Vector3(0.08f, 0.28f, 0.08f);
      Object.DestroyImmediate(wingSupportL.GetComponent<BoxCollider>());
      ApplyMaterial(wingSupportL, vehiclePaintMaterial);

      var wingSupportR = GameObject.CreatePrimitive(PrimitiveType.Cube);
      wingSupportR.name = "WingSupport_R";
      wingSupportR.transform.SetParent(vehicle.transform, false);
      wingSupportR.transform.localPosition = new Vector3(0.85f, 0.58f, -2f);
      wingSupportR.transform.localScale = new Vector3(0.08f, 0.28f, 0.08f);
      Object.DestroyImmediate(wingSupportR.GetComponent<BoxCollider>());
      ApplyMaterial(wingSupportR, vehiclePaintMaterial);

      var skirtL = GameObject.CreatePrimitive(PrimitiveType.Cube);
      skirtL.name = "SideSkirt_L";
      skirtL.transform.SetParent(vehicle.transform, false);
      skirtL.transform.localPosition = new Vector3(-1.05f, 0.14f, 0f);
      skirtL.transform.localScale = new Vector3(0.12f, 0.18f, 3.8f);
      Object.DestroyImmediate(skirtL.GetComponent<BoxCollider>());
      ApplyMaterial(skirtL, vehiclePaintMaterial);

      var skirtR = GameObject.CreatePrimitive(PrimitiveType.Cube);
      skirtR.name = "SideSkirt_R";
      skirtR.transform.SetParent(vehicle.transform, false);
      skirtR.transform.localPosition = new Vector3(1.05f, 0.14f, 0f);
      skirtR.transform.localScale = new Vector3(0.12f, 0.18f, 3.8f);
      Object.DestroyImmediate(skirtR.GetComponent<BoxCollider>());
      ApplyMaterial(skirtR, vehiclePaintMaterial);

      var underglow = GameObject.CreatePrimitive(PrimitiveType.Cube);
      underglow.name = "Vehicle_Underglow";
      underglow.transform.SetParent(vehicle.transform, false);
      underglow.transform.localPosition = new Vector3(0f, 0.04f, 0f);
      underglow.transform.localScale = new Vector3(2f, 0.03f, 4.2f);
      Object.DestroyImmediate(underglow.GetComponent<BoxCollider>());
      ApplyMaterial(underglow, vehicleNeonCyan);

      CreateVehicleNeonStrip(vehicle.transform, "Circuit_1", new Vector3(-0.95f, 0.32f, 0.5f), new Vector3(0.04f, 0.02f, 2.8f), vehicleNeonCyan);
      CreateVehicleNeonStrip(vehicle.transform, "Circuit_2", new Vector3(0.95f, 0.32f, -0.8f), new Vector3(0.04f, 0.02f, 2.2f), vehicleNeonMagenta);
      CreateVehicleNeonStrip(vehicle.transform, "Circuit_3", new Vector3(0f, 0.35f, -1.2f), new Vector3(1.6f, 0.02f, 0.04f), vehicleNeonCyan);
      CreateVehicleNeonStrip(vehicle.transform, "Circuit_4", new Vector3(0f, 0.3f, 1.4f), new Vector3(1.2f, 0.02f, 0.04f), vehicleNeonMagenta);

      CreateVehicleNeonStrip(vehicle.transform, "Headlight_L", new Vector3(-0.72f, 0.28f, 2.35f), new Vector3(0.35f, 0.08f, 0.06f), vehicleNeonCyan);
      CreateVehicleNeonStrip(vehicle.transform, "Headlight_R", new Vector3(0.72f, 0.28f, 2.35f), new Vector3(0.35f, 0.08f, 0.06f), vehicleNeonCyan);

      CreateVehicleNeonStrip(vehicle.transform, "Taillight_L", new Vector3(-0.82f, 0.35f, -2.28f), new Vector3(0.42f, 0.1f, 0.06f), vehicleNeonMagenta);
      CreateVehicleNeonStrip(vehicle.transform, "Taillight_R", new Vector3(0.82f, 0.35f, -2.28f), new Vector3(0.42f, 0.1f, 0.06f), vehicleNeonMagenta);
      CreateVehicleNeonStrip(vehicle.transform, "Taillight_Bar", new Vector3(0f, 0.38f, -2.3f), new Vector3(1.8f, 0.06f, 0.05f), vehicleNeonMagenta);

      CreateVehicleNeonStrip(vehicle.transform, "Exhaust_L", new Vector3(-0.55f, 0.2f, -2.35f), new Vector3(0.18f, 0.12f, 0.18f), vehicleNeonCyan);
      CreateVehicleNeonStrip(vehicle.transform, "Exhaust_R", new Vector3(0.55f, 0.2f, -2.35f), new Vector3(0.18f, 0.12f, 0.18f), vehicleNeonMagenta);

      CreateWheel(vehicle.transform, "Wheel_FL", new Vector3(-1.02f, 0.18f, 1.45f), wheelMaterial, 0.62f);
      CreateWheel(vehicle.transform, "Wheel_FR", new Vector3(1.02f, 0.18f, 1.45f), wheelMaterial, 0.62f);
      CreateWheel(vehicle.transform, "Wheel_BL", new Vector3(-1.08f, 0.18f, -1.35f), wheelMaterial, 0.68f);
      CreateWheel(vehicle.transform, "Wheel_BR", new Vector3(1.08f, 0.18f, -1.35f), wheelMaterial, 0.68f);

      var boxCollider = vehicle.AddComponent<BoxCollider>();
      boxCollider.center = new Vector3(0f, 0.38f, 0f);
      boxCollider.size = new Vector3(2.15f, 0.75f, 4.6f);

      var rigidbody = vehicle.AddComponent<Rigidbody>();
      rigidbody.mass = 1200f;
      rigidbody.linearDamping = 0.5f;
      rigidbody.angularDamping = 1.5f;
      rigidbody.interpolation = RigidbodyInterpolation.Interpolate;

      var controller = vehicle.AddComponent<ArcadeVehicleController>();
      controller.enabled = false;

      vehicle.layer = HijackableLayerIndex;
      return vehicle;
    }

    private static void CreateVehicleNeonStrip(
      Transform parent,
      string name,
      Vector3 localPosition,
      Vector3 localScale,
      Material neonMaterial)
    {
      var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
      strip.name = name;
      strip.transform.SetParent(parent, false);
      strip.transform.localPosition = localPosition;
      strip.transform.localScale = localScale;
      Object.DestroyImmediate(strip.GetComponent<BoxCollider>());
      ApplyMaterial(strip, neonMaterial);
      Undo.RegisterCreatedObjectUndo(strip, $"Create {name}");
    }

    private static void SetupMiniMap(Transform playerTarget)
    {
      var existing = GameObject.Find(MiniMapRootName);
      if (existing != null)
      {
        Undo.DestroyObjectImmediate(existing);
      }

      var root = new GameObject(MiniMapRootName);
      Undo.RegisterCreatedObjectUndo(root, "Create Mini Map");

      var minimap = root.AddComponent<MiniMapSystem>();
      var serialized = new SerializedObject(minimap);
      serialized.FindProperty("_playerTarget").objectReferenceValue = playerTarget;
      serialized.FindProperty("_hijackableLayerMask").intValue = 1 << HijackableLayerIndex;
      serialized.FindProperty("_mapWorldRadius").floatValue = 120f;
      serialized.FindProperty("_orthographicSize").floatValue = 95f;
      serialized.ApplyModifiedPropertiesWithoutUndo();
      EditorUtility.SetDirty(minimap);
    }

    private static void SetupMobileUi()
    {
      var existing = GameObject.Find(MobileUiRootName);
      if (existing != null)
      {
        Undo.DestroyObjectImmediate(existing);
      }

      var root = new GameObject(MobileUiRootName);
      Undo.RegisterCreatedObjectUndo(root, "Create Mobile UI");
      root.AddComponent<MobileHUD>();
    }

    private static void CreateBuilding(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
    {
      var building = GameObject.CreatePrimitive(PrimitiveType.Cube);
      building.name = name;
      building.transform.SetParent(parent, false);
      building.transform.position = position;
      building.transform.localScale = scale;
      ApplyMaterial(building, material);
      Undo.RegisterCreatedObjectUndo(building, $"Create {name}");
    }

    private static void CreateRamp(Transform parent, string name, Vector3 position, Material material)
    {
      var ramp = GameObject.CreatePrimitive(PrimitiveType.Cube);
      ramp.name = name;
      ramp.transform.SetParent(parent, false);
      ramp.transform.position = position + Vector3.up * 0.75f;
      ramp.transform.localScale = new Vector3(6f, 0.4f, 4f);
      ramp.transform.rotation = Quaternion.Euler(18f, 0f, 0f);
      ApplyMaterial(ramp, material);
      Undo.RegisterCreatedObjectUndo(ramp, $"Create {name}");
    }

    private static void CreateTree(
      Transform parent,
      string name,
      Vector3 position,
      Material trunkMaterial,
      Material leafMaterial)
    {
      var treeRoot = new GameObject(name);
      treeRoot.transform.SetParent(parent, false);
      treeRoot.transform.position = position;
      Undo.RegisterCreatedObjectUndo(treeRoot, $"Create {name}");

      var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
      trunk.name = "Trunk";
      trunk.transform.SetParent(treeRoot.transform, false);
      trunk.transform.localPosition = new Vector3(0f, 1.1f, 0f);
      trunk.transform.localScale = new Vector3(0.35f, 1.1f, 0.35f);
      Object.DestroyImmediate(trunk.GetComponent<CapsuleCollider>());
      ApplyMaterial(trunk, trunkMaterial);

      var leaves = GameObject.CreatePrimitive(PrimitiveType.Sphere);
      leaves.name = "Leaves";
      leaves.transform.SetParent(treeRoot.transform, false);
      leaves.transform.localPosition = new Vector3(0f, 2.5f, 0f);
      leaves.transform.localScale = new Vector3(2.2f, 1.8f, 2.2f);
      Object.DestroyImmediate(leaves.GetComponent<SphereCollider>());
      ApplyMaterial(leaves, leafMaterial);
    }

    private static GameObject FindOrCreatePlayer(Material bodyMaterial, Material neonTrimMaterial)
    {
      var player = GameObject.Find(PlayerName);
      var created = player == null;

      if (created)
      {
        player = new GameObject(PlayerName);
        Undo.RegisterCreatedObjectUndo(player, "Create Player_Setup");
      }
      else
      {
        Undo.RecordObject(player.transform, "Update Player_Setup");
      }

      player.transform.position = new Vector3(0f, 1f, -2f);
      player.transform.rotation = Quaternion.identity;

      var capsule = GetOrAddComponent<CapsuleCollider>(player);
      Undo.RecordObject(capsule, "Configure Player Capsule Collider");
      capsule.height = 2f;
      capsule.radius = 0.45f;
      capsule.center = Vector3.zero;

      var rigidbody = GetOrAddComponent<Rigidbody>(player);
      Undo.RecordObject(rigidbody, "Configure Player Rigidbody");
      rigidbody.mass = 70f;
      rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
      rigidbody.collisionDetectionMode = CollisionDetectionMode.Continuous;
      rigidbody.constraints = RigidbodyConstraints.FreezeRotation;

      GetOrAddComponent<PlayerStateManager>(player);
      GetOrAddComponent<SuperfootController>(player);

      var animator = GetOrAddComponent<ProceduralAnimator>(player);
      var animatorSerialized = new SerializedObject(animator);
      animatorSerialized.FindProperty("_bodyMaterial").objectReferenceValue = bodyMaterial;
      animatorSerialized.FindProperty("_limbMaterial").objectReferenceValue = neonTrimMaterial;
      animatorSerialized.FindProperty("_accentMaterial").objectReferenceValue = neonTrimMaterial;
      animatorSerialized.ApplyModifiedPropertiesWithoutUndo();
      EditorUtility.SetDirty(animator);

      return player;
    }

    private static void CreateWheel(Transform parent, string name, Vector3 localPosition, Material wheelMaterial, float scale = 0.55f)
    {
      var wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
      wheel.name = name;
      wheel.transform.SetParent(parent, false);
      wheel.transform.localPosition = localPosition;
      wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
      wheel.transform.localScale = new Vector3(scale, 0.18f, scale);
      Object.DestroyImmediate(wheel.GetComponent<CapsuleCollider>());
      ApplyMaterial(wheel, wheelMaterial);
      Undo.RegisterCreatedObjectUndo(wheel, $"Create {name}");
    }

    private static void SetupCamera(Transform playerTarget)
    {
      var mainCamera = Camera.main;
      if (mainCamera == null)
      {
        var cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        mainCamera = cameraObject.AddComponent<Camera>();
        cameraObject.AddComponent<AudioListener>();
        Undo.RegisterCreatedObjectUndo(cameraObject, "Create Main Camera");
      }

      RemoveLegacyCameraComponents(mainCamera.gameObject);

      Undo.RecordObject(mainCamera, "Configure Main Camera");
      mainCamera.fieldOfView = 58f;
      mainCamera.nearClipPlane = 0.1f;
      mainCamera.farClipPlane = 1200f;

      var cameraData = mainCamera.GetComponent<UniversalAdditionalCameraData>();
      if (cameraData == null)
      {
        cameraData = Undo.AddComponent<UniversalAdditionalCameraData>(mainCamera.gameObject);
      }

      Undo.RecordObject(cameraData, "Configure URP Camera Data");
      cameraData.renderPostProcessing = true;
      cameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
      cameraData.antialiasingQuality = AntialiasingQuality.High;
      EditorUtility.SetDirty(cameraData);

      var mobileFollow = mainCamera.GetComponent<MobileCameraFollow>();
      if (mobileFollow == null)
      {
        mobileFollow = Undo.AddComponent<MobileCameraFollow>(mainCamera.gameObject);
      }

      var serializedCamera = new SerializedObject(mobileFollow);
      serializedCamera.FindProperty("_target").objectReferenceValue = playerTarget;
      serializedCamera.FindProperty("_orbitDistance").floatValue = 7.5f;
      serializedCamera.FindProperty("_orbitHeight").floatValue = 4.2f;
      serializedCamera.FindProperty("_defaultPitch").floatValue = 18f;
      serializedCamera.FindProperty("_positionSmoothSpeed").floatValue = 0.2f;
      serializedCamera.FindProperty("_rotationSmoothSpeed").floatValue = 0.2f;
      serializedCamera.FindProperty("_realignSmoothTime").floatValue = 2.5f;
      serializedCamera.FindProperty("_lookAtHeight").floatValue = 1.35f;
      serializedCamera.ApplyModifiedPropertiesWithoutUndo();

      mobileFollow.SnapToTarget();
      EditorUtility.SetDirty(mobileFollow);
    }

    private static void RemoveLegacyCameraComponents(GameObject cameraObject)
    {
      var legacyFollow = cameraObject.GetComponent<FollowCamera>();
      if (legacyFollow != null)
      {
        Undo.DestroyObjectImmediate(legacyFollow);
      }
    }

    private static void WireReferences(GameObject player)
    {
      var stateManager = player.GetComponent<PlayerStateManager>();
      var superfoot = player.GetComponent<SuperfootController>();

      var stateManagerSerialized = new SerializedObject(stateManager);
      stateManagerSerialized.FindProperty("_onFootController").objectReferenceValue = superfoot;
      stateManagerSerialized.FindProperty("_playerRoot").objectReferenceValue = player.transform;
      stateManagerSerialized.ApplyModifiedPropertiesWithoutUndo();

      var superfootSerialized = new SerializedObject(superfoot);
      superfootSerialized.FindProperty("_hijackableMask").intValue = 1 << HijackableLayerIndex;
      superfootSerialized.FindProperty("_hijackRayDistance").floatValue = 15f;
      superfootSerialized.FindProperty("_moveSpeed").floatValue = 25f;
      superfootSerialized.FindProperty("_lightningSpeedMultiplier").floatValue = 5f;
      superfootSerialized.FindProperty("_lightningDuration").floatValue = 0.5f;
      superfootSerialized.FindProperty("_lightningCooldown").floatValue = 5f;
      superfootSerialized.ApplyModifiedPropertiesWithoutUndo();

      EditorUtility.SetDirty(stateManager);
      EditorUtility.SetDirty(superfoot);
    }

    private static void ApplyMaterial(GameObject target, Material material)
    {
      var renderer = target.GetComponent<Renderer>();
      if (renderer != null && material != null)
      {
        renderer.sharedMaterial = material;
      }
    }

    private static void ClearChildren(Transform parent)
    {
      for (var i = parent.childCount - 1; i >= 0; i--)
      {
        Undo.DestroyObjectImmediate(parent.GetChild(i).gameObject);
      }
    }

    private static T GetOrAddComponent<T>(GameObject target) where T : Component
    {
      var component = target.GetComponent<T>();
      if (component != null)
      {
        return component;
      }

      return Undo.AddComponent<T>(target);
    }
  }
}

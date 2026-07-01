using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PeakVelocity3D.Visuals
{
  /// <summary>
  /// Single source of truth for Peak Velocity lighting, atmosphere, and post-processing values.
  /// Used by editor setup and runtime fallback bootstrap so play mode matches the editor.
  /// </summary>
  public static class PeakVelocityVisualSettings
  {
    public const string PostProcessVolumeName = "PostProcessing_Volume";
    public const string GlobalVolumeName = "Global Volume";
    public const string FillLightsName = "PV3D_PlazaFillLights";

    private static readonly Color MoonlightColor = new Color(0.48f, 0.56f, 0.75f, 1f);

    public static bool IsSceneConfigured =>
      PeakVelocitySceneBootstrap.IsPresent || HasConfiguredPostVolume();

    public static void ApplyAll()
    {
      ApplySourceCityTheme();
    }

    /// <summary>
    /// Bright daytime look for the Quaternius SOURCE-style architecture city.
    /// </summary>
    public static void ApplySourceCityTheme()
    {
      ApplyDayAtmosphere();
      ApplyDayLighting();
      DisableNeonFillLights();
      DisableConflictingGlobalVolume();
      StabilizePlayModeShadows();
      UpdateGroundPlaneMaterial();
      UpdatePostForDayCity();
    }

    public static void ApplyDayAtmosphere()
    {
      RenderSettings.ambientMode = AmbientMode.Trilight;
      RenderSettings.ambientSkyColor = new Color(0.62f, 0.72f, 0.85f);
      RenderSettings.ambientEquatorColor = new Color(0.52f, 0.54f, 0.5f);
      RenderSettings.ambientGroundColor = new Color(0.42f, 0.4f, 0.36f);
      RenderSettings.reflectionIntensity = 1f;
      RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
      RenderSettings.fog = false;

      ApplyDaySkybox();
    }

    public static void ApplyAtmosphere()
    {
      RenderSettings.ambientMode = AmbientMode.Trilight;
      RenderSettings.ambientSkyColor = new Color(0.18f, 0.22f, 0.34f);
      RenderSettings.ambientEquatorColor = new Color(0.2f, 0.24f, 0.36f);
      RenderSettings.ambientGroundColor = new Color(0.1f, 0.11f, 0.16f);
      RenderSettings.reflectionIntensity = 1.45f;
      RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;

      RenderSettings.fog = true;
      RenderSettings.fogMode = FogMode.ExponentialSquared;
      RenderSettings.fogColor = new Color(0.06f, 0.08f, 0.16f);
      RenderSettings.fogDensity = 0.00085f;

      ApplyNightSkybox();
    }

    public static void ApplyDayLighting()
    {
      var directionalLight = FindDirectionalLight();
      if (directionalLight == null)
      {
        var lightObject = new GameObject("Directional Light");
        directionalLight = lightObject.AddComponent<Light>();
        directionalLight.type = LightType.Directional;
      }

      directionalLight.transform.rotation = Quaternion.Euler(52f, -32f, 0f);
      directionalLight.color = new Color(1f, 0.97f, 0.9f);
      directionalLight.intensity = 1.35f;
      directionalLight.shadows = LightShadows.Soft;
      directionalLight.shadowStrength = 0.55f;
      directionalLight.shadowBias = 0.02f;
      directionalLight.shadowNormalBias = 0.35f;

      var urpLight = directionalLight.GetComponent<UniversalAdditionalLightData>();
      if (urpLight == null)
      {
        urpLight = directionalLight.gameObject.AddComponent<UniversalAdditionalLightData>();
      }

      urpLight.softShadowQuality = SoftShadowQuality.Medium;
    }

    public static void ApplyLighting()
    {
      var directionalLight = FindDirectionalLight();
      if (directionalLight == null)
      {
        var lightObject = new GameObject("Directional Light");
        directionalLight = lightObject.AddComponent<Light>();
        directionalLight.type = LightType.Directional;
      }

      directionalLight.transform.rotation = Quaternion.Euler(14f, -38f, 0f);
      directionalLight.color = MoonlightColor;
      directionalLight.intensity = 0.85f;
      directionalLight.shadows = LightShadows.Soft;
      directionalLight.shadowStrength = 0.65f;
      directionalLight.shadowBias = 0.02f;
      directionalLight.shadowNormalBias = 0.35f;

      var urpLight = directionalLight.GetComponent<UniversalAdditionalLightData>();
      if (urpLight == null)
      {
        urpLight = directionalLight.gameObject.AddComponent<UniversalAdditionalLightData>();
      }

      urpLight.softShadowQuality = SoftShadowQuality.Medium;
    }

    public static void DisableNeonFillLights()
    {
      var root = GameObject.Find(FillLightsName);
      if (root != null)
      {
        root.SetActive(false);
      }
    }

    private static void UpdateGroundPlaneMaterial()
    {
      var ground = GameObject.Find("Ground Plane");
      if (ground == null)
      {
        return;
      }

      var renderer = ground.GetComponent<Renderer>();
      if (renderer == null)
      {
        return;
      }

      var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
      if (shader == null)
      {
        return;
      }

      var material = renderer.sharedMaterial;
      if (material == null || !material.shader.name.Contains("Universal Render Pipeline"))
      {
        material = new Material(shader);
        renderer.sharedMaterial = material;
      }

      var sidewalk = new Color(0.74f, 0.72f, 0.66f, 1f);
      if (material.HasProperty("_BaseColor"))
      {
        material.SetColor("_BaseColor", sidewalk);
      }

      material.color = sidewalk;
      if (material.HasProperty("_Smoothness"))
      {
        material.SetFloat("_Smoothness", 0.25f);
      }

      if (material.HasProperty("_Metallic"))
      {
        material.SetFloat("_Metallic", 0f);
      }
    }

    private static void UpdatePostForDayCity()
    {
      var volumeObject = GameObject.Find(PostProcessVolumeName);
      if (volumeObject == null)
      {
        return;
      }

      var volume = volumeObject.GetComponent<Volume>();
      if (volume == null || volume.profile == null)
      {
        return;
      }

      ConfigureSourceCityPostProfile(volume.profile);
    }

    public static void ConfigureSourceCityPostProfile(VolumeProfile profile)
    {
      if (profile == null)
      {
        return;
      }

      if (profile.TryGet(out Bloom bloom))
      {
        bloom.active = true;
        bloom.threshold.Override(1.1f);
        bloom.intensity.Override(0.25f);
        bloom.scatter.Override(0.5f);
      }

      if (profile.TryGet(out ColorAdjustments adjustments))
      {
        adjustments.active = true;
        adjustments.postExposure.Override(0.1f);
        adjustments.contrast.Override(6f);
        adjustments.saturation.Override(12f);
        adjustments.colorFilter.Override(Color.white);
      }

      if (profile.TryGet(out SplitToning splitToning))
      {
        splitToning.active = false;
      }

      if (profile.TryGet(out Vignette vignette))
      {
        vignette.active = false;
      }

      if (profile.TryGet(out FilmGrain grain))
      {
        grain.active = false;
      }

      if (profile.TryGet(out ChromaticAberration chromatic))
      {
        chromatic.active = false;
      }

      if (profile.TryGet(out MotionBlur motionBlur))
      {
        motionBlur.active = false;
        motionBlur.intensity.Override(0f);
      }
    }

    public static void EnsureFillLights()
    {
      if (GameObject.Find(FillLightsName) != null)
      {
        return;
      }

      var root = new GameObject(FillLightsName);
      CreateFillLight(root.transform, new Vector3(0f, 8f, 8f), new Color(0.55f, 0.75f, 1f), 1.8f, 28f);
      CreateFillLight(root.transform, new Vector3(-24f, 6f, -12f), new Color(1f, 0.45f, 0.85f), 1.4f, 22f);
      CreateFillLight(root.transform, new Vector3(28f, 6f, 18f), new Color(0.45f, 0.9f, 1f), 1.4f, 22f);
    }

    /// <summary>
    /// URP shadow atlas overflows when many point lights cast shadows — play mode goes very dark.
    /// </summary>
    public static void StabilizePlayModeShadows()
    {
      var lights = Object.FindObjectsByType<Light>();
      foreach (var light in lights)
      {
        if (light == null)
        {
          continue;
        }

        if (light.type == LightType.Directional)
        {
          light.shadowStrength = Mathf.Min(light.shadowStrength, 0.65f);
          continue;
        }

        light.shadows = LightShadows.None;
      }
    }

    public static void DisableConflictingGlobalVolume()
    {
      var globalVolumeObject = GameObject.Find(GlobalVolumeName);
      if (globalVolumeObject == null)
      {
        return;
      }

      var volume = globalVolumeObject.GetComponent<Volume>();
      if (volume == null)
      {
        return;
      }

      volume.weight = 0f;
      volume.priority = 0f;
    }

    public static void ClampFillLights()
    {
      var root = GameObject.Find(FillLightsName);
      if (root == null)
      {
        return;
      }

      foreach (var light in root.GetComponentsInChildren<Light>(true))
      {
        if (light.intensity > 2f)
        {
          light.intensity = 1.8f;
        }

        light.shadows = LightShadows.None;
      }
    }

    public static void ConfigurePostProfile(VolumeProfile profile)
    {
      if (profile == null)
      {
        return;
      }

      ConfigureBloom(profile);
      ConfigureTonemapping(profile);
      ConfigureColorAdjustments(profile);
      ConfigureSplitToning(profile);
      ConfigureShadowsMidtonesHighlights(profile);
      ConfigureChromaticAberration(profile);
      ConfigureFilmGrain(profile);
      ConfigureVignette(profile);
      ConfigureMotionBlur(profile);
    }

    private static bool HasConfiguredPostVolume()
    {
      var volumeObject = GameObject.Find(PostProcessVolumeName);
      if (volumeObject == null)
      {
        return false;
      }

      var volume = volumeObject.GetComponent<Volume>();
      return volume != null && volume.profile != null && volume.profile.components.Count > 0;
    }

    private static Light FindDirectionalLight()
    {
      var lights = Object.FindObjectsByType<Light>();
      foreach (var light in lights)
      {
        if (light.type == LightType.Directional)
        {
          return light;
        }
      }

      return null;
    }

    private static void ApplyDaySkybox()
    {
      var skyShader = Shader.Find("Skybox/Procedural");
      if (skyShader == null)
      {
        return;
      }

      var skyMaterial = RenderSettings.skybox;
      if (skyMaterial == null || skyMaterial.shader != skyShader)
      {
        skyMaterial = new Material(skyShader);
        RenderSettings.skybox = skyMaterial;
      }

      skyMaterial.SetColor("_SkyTint", new Color(0.42f, 0.62f, 0.95f));
      skyMaterial.SetColor("_GroundColor", new Color(0.52f, 0.5f, 0.45f));
      skyMaterial.SetFloat("_SunSize", 0.045f);
      skyMaterial.SetFloat("_SunSizeConvergence", 5f);
      skyMaterial.SetFloat("_AtmosphereThickness", 1f);
      skyMaterial.SetFloat("_Exposure", 1.35f);
    }

    private static void ApplyNightSkybox()
    {
      var skyShader = Shader.Find("Skybox/Procedural");
      if (skyShader == null)
      {
        return;
      }

      var skyMaterial = RenderSettings.skybox;
      if (skyMaterial == null || skyMaterial.shader != skyShader)
      {
        skyMaterial = new Material(skyShader);
        RenderSettings.skybox = skyMaterial;
      }

      skyMaterial.SetColor("_SkyTint", new Color(0.12f, 0.1f, 0.32f));
      skyMaterial.SetColor("_GroundColor", new Color(0.02f, 0.03f, 0.08f));
      skyMaterial.SetFloat("_SunSize", 0.018f);
      skyMaterial.SetFloat("_SunSizeConvergence", 8f);
      skyMaterial.SetFloat("_AtmosphereThickness", 1.15f);
      skyMaterial.SetFloat("_Exposure", 0.78f);
    }

    private static void CreateFillLight(
      Transform parent,
      Vector3 localPosition,
      Color color,
      float intensity,
      float range)
    {
      var lightObject = new GameObject($"Fill_{localPosition.x}_{localPosition.z}");
      lightObject.transform.SetParent(parent, false);
      lightObject.transform.localPosition = localPosition;

      var light = lightObject.AddComponent<Light>();
      light.type = LightType.Point;
      light.color = color;
      light.intensity = intensity;
      light.range = range;
      light.shadows = LightShadows.None;
    }

    private static void ConfigureBloom(VolumeProfile profile)
    {
      if (!profile.TryGet(out Bloom bloom))
      {
        bloom = profile.Add<Bloom>(true);
      }

      bloom.active = true;
      bloom.threshold.Override(0.92f);
      bloom.intensity.Override(1.65f);
      bloom.scatter.Override(0.68f);
      bloom.tint.Override(new Color(0.75f, 0.92f, 1f, 1f));
      bloom.highQualityFiltering.Override(true);
      bloom.maxIterations.Override(5);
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
      adjustments.postExposure.Override(0.32f);
      adjustments.contrast.Override(10f);
      adjustments.saturation.Override(16f);
      adjustments.colorFilter.Override(new Color(0.94f, 0.96f, 1.04f, 1f));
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

    private static void ConfigureShadowsMidtonesHighlights(VolumeProfile profile)
    {
      if (!profile.TryGet(out ShadowsMidtonesHighlights grading))
      {
        grading = profile.Add<ShadowsMidtonesHighlights>(true);
      }

      grading.active = true;
      grading.shadows.Override(new Vector4(1f, 1.02f, 1.08f, 0.08f));
      grading.midtones.Override(new Vector4(1.02f, 1f, 1.02f, 0.04f));
      grading.highlights.Override(new Vector4(1.04f, 1f, 1.04f, 0.08f));
    }

    private static void ConfigureChromaticAberration(VolumeProfile profile)
    {
      if (!profile.TryGet(out ChromaticAberration chromatic))
      {
        chromatic = profile.Add<ChromaticAberration>(true);
      }

      chromatic.active = true;
      chromatic.intensity.Override(0.08f);
    }

    private static void ConfigureFilmGrain(VolumeProfile profile)
    {
      if (!profile.TryGet(out FilmGrain grain))
      {
        grain = profile.Add<FilmGrain>(true);
      }

      grain.active = true;
      grain.type.Override(FilmGrainLookup.Medium1);
      grain.intensity.Override(0.12f);
      grain.response.Override(0.65f);
    }

    private static void ConfigureVignette(VolumeProfile profile)
    {
      if (!profile.TryGet(out Vignette vignette))
      {
        vignette = profile.Add<Vignette>(true);
      }

      vignette.active = true;
      vignette.intensity.Override(0.12f);
      vignette.smoothness.Override(0.42f);
      vignette.color.Override(new Color(0.04f, 0.06f, 0.14f, 1f));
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
    }
  }
}

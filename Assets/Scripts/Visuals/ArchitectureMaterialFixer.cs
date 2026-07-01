using UnityEngine;
using UnityEngine.Rendering;

namespace PeakVelocity3D.Visuals
{
  /// <summary>
  /// Converts imported architecture materials to URP Lit for correct night-city lighting.
  /// </summary>
  public static class ArchitectureMaterialFixer
  {
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
    private static readonly int MetallicId = Shader.PropertyToID("_Metallic");
    private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    public static void FixMaterials(Transform root)
    {
      if (root == null)
      {
        return;
      }

      var urpShader = Shader.Find("Universal Render Pipeline/Lit");
      if (urpShader == null)
      {
        return;
      }

      foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
      {
        if (renderer == null)
        {
          continue;
        }

        renderer.shadowCastingMode = ShadowCastingMode.On;
        renderer.receiveShadows = true;
        renderer.lightProbeUsage = LightProbeUsage.BlendProbes;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;

        var sources = renderer.sharedMaterials;
        var fixedMaterials = new Material[sources.Length];
        for (var i = 0; i < sources.Length; i++)
        {
          fixedMaterials[i] = CreateBuildingMaterial(sources[i], urpShader);
        }

        renderer.sharedMaterials = fixedMaterials;
      }
    }

    private static Material CreateBuildingMaterial(Material source, Shader urpShader)
    {
      if (source != null &&
          source.shader != null &&
          source.shader.name.Contains("Universal Render Pipeline"))
      {
        var baseColor = source.HasProperty(BaseColorId) ? source.GetColor(BaseColorId) : source.color;
        if (baseColor.maxColorComponent < 0.12f && source.HasProperty(BaseColorId))
        {
          source.SetColor(BaseColorId, Brighten(baseColor, 0.35f));
        }

        return source;
      }

      var material = new Material(urpShader);
      var color = ExtractColor(source);
      if (material.HasProperty(BaseColorId))
      {
        material.SetColor(BaseColorId, color);
      }

      material.color = color;

      var map = ExtractMap(source);
      if (map != null && material.HasProperty(BaseMapId))
      {
        material.SetTexture(BaseMapId, map);
      }

      if (material.HasProperty(MetallicId))
      {
        material.SetFloat(MetallicId, 0.05f);
      }

      if (material.HasProperty(SmoothnessId))
      {
        material.SetFloat(SmoothnessId, 0.35f);
      }

      if (material.HasProperty(EmissionColorId))
      {
        material.SetColor(EmissionColorId, Color.black);
      }

      return material;
    }

    private static Color ExtractColor(Material source)
    {
      if (source == null)
      {
        return new Color(0.55f, 0.58f, 0.62f, 1f);
      }

      if (source.HasProperty(BaseColorId))
      {
        var color = source.GetColor(BaseColorId);
        if (color.maxColorComponent > 0.05f)
        {
          return color;
        }
      }

      if (source.HasProperty("_Color"))
      {
        var color = source.GetColor("_Color");
        if (color.maxColorComponent > 0.05f)
        {
          return color;
        }
      }

      if (source.color.maxColorComponent > 0.05f)
      {
        return source.color;
      }

      return InferColorFromName(source.name);
    }

    private static Color InferColorFromName(string materialName)
    {
      if (string.IsNullOrEmpty(materialName))
      {
        return new Color(0.55f, 0.58f, 0.62f, 1f);
      }

      var name = materialName.ToLowerInvariant();
      if (name.Contains("brick") || name.Contains("red"))
      {
        return new Color(0.62f, 0.34f, 0.26f, 1f);
      }

      if (name.Contains("glass") || name.Contains("window"))
      {
        return new Color(0.45f, 0.68f, 0.82f, 1f);
      }

      if (name.Contains("roof"))
      {
        return new Color(0.42f, 0.28f, 0.22f, 1f);
      }

      if (name.Contains("concrete") || name.Contains("grey") || name.Contains("gray"))
      {
        return new Color(0.58f, 0.6f, 0.63f, 1f);
      }

      if (name.Contains("white"))
      {
        return new Color(0.88f, 0.9f, 0.92f, 1f);
      }

      if (name.Contains("door") || name.Contains("wood"))
      {
        return new Color(0.45f, 0.3f, 0.18f, 1f);
      }

      return new Color(0.55f, 0.58f, 0.62f, 1f);
    }

    private static Texture ExtractMap(Material source)
    {
      if (source == null)
      {
        return null;
      }

      if (source.HasProperty(BaseMapId) && source.GetTexture(BaseMapId) != null)
      {
        return source.GetTexture(BaseMapId);
      }

      if (source.HasProperty("_MainTex") && source.GetTexture("_MainTex") != null)
      {
        return source.GetTexture("_MainTex");
      }

      return source.mainTexture;
    }

    private static Color Brighten(Color color, float floor)
    {
      var peak = Mathf.Max(color.r, Mathf.Max(color.g, color.b));
      if (peak >= floor)
      {
        return color;
      }

      var scale = floor / Mathf.Max(peak, 0.001f);
      return new Color(
        Mathf.Clamp01(color.r * scale),
        Mathf.Clamp01(color.g * scale),
        Mathf.Clamp01(color.b * scale),
        color.a);
    }
  }
}

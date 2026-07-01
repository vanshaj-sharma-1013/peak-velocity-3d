using UnityEngine;
using UnityEngine.Rendering;

namespace PeakVelocity3D.Player
{
  /// <summary>
  /// Converts Mixamo imported materials to URP Lit so characters are visible under game lighting.
  /// </summary>
  public static class MixamoMaterialFixer
  {
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
    private static readonly int MetallicId = Shader.PropertyToID("_Metallic");
    private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");

    private static readonly Color DefaultSuitColor = new Color(0.74f, 0.76f, 0.8f, 1f);
    private static readonly Color DefaultAccentColor = new Color(0.22f, 0.24f, 0.28f, 1f);

    public static void FixCharacterMaterials(Transform characterRoot)
    {
      if (characterRoot == null)
      {
        return;
      }

      var urpShader = Shader.Find("Universal Render Pipeline/Lit");
      if (urpShader == null)
      {
        urpShader = Shader.Find("Standard");
      }

      foreach (var renderer in characterRoot.GetComponentsInChildren<Renderer>(true))
      {
        if (renderer == null)
        {
          continue;
        }

        renderer.shadowCastingMode = ShadowCastingMode.On;
        renderer.receiveShadows = true;
        renderer.lightProbeUsage = LightProbeUsage.BlendProbes;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;

        var sourceMaterials = renderer.sharedMaterials;
        var fixedMaterials = new Material[sourceMaterials.Length];

        for (var i = 0; i < sourceMaterials.Length; i++)
        {
          fixedMaterials[i] = CreateCharacterMaterial(sourceMaterials[i], urpShader, i);
        }

        renderer.sharedMaterials = fixedMaterials;
        renderer.SetPropertyBlock(null);
      }
    }

    private static Material CreateCharacterMaterial(Material source, Shader urpShader, int materialIndex)
    {
      var material = new Material(urpShader);
      var baseColor = EnsureMinimumLuminance(ExtractBaseColor(source, materialIndex), 0.38f);
      var baseMap = ExtractBaseMap(source);

      if (material.HasProperty(BaseColorId))
      {
        material.SetColor(BaseColorId, baseColor);
      }

      material.color = baseColor;

      if (baseMap != null && material.HasProperty(BaseMapId))
      {
        material.SetTexture(BaseMapId, baseMap);
      }

      if (material.HasProperty(MetallicId))
      {
        material.SetFloat(MetallicId, 0.48f);
      }

      if (material.HasProperty(SmoothnessId))
      {
        material.SetFloat(SmoothnessId, 0.58f);
      }

      if (material.HasProperty(EmissionColorId))
      {
        material.EnableKeyword("_EMISSION");
        material.SetColor(EmissionColorId, baseColor * 0.22f);
        material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
      }

      return material;
    }

    private static Color EnsureMinimumLuminance(Color color, float minimum)
    {
      var peak = Mathf.Max(color.r, Mathf.Max(color.g, color.b));
      if (peak >= minimum)
      {
        return color;
      }

      var scale = minimum / Mathf.Max(peak, 0.001f);
      return new Color(
        Mathf.Clamp01(color.r * scale),
        Mathf.Clamp01(color.g * scale),
        Mathf.Clamp01(color.b * scale),
        color.a);
    }

    private static Color ExtractBaseColor(Material source, int materialIndex)
    {
      if (source == null)
      {
        return materialIndex == 0 ? DefaultSuitColor : DefaultAccentColor;
      }

      if (source.HasProperty(BaseColorId))
      {
        var color = source.GetColor(BaseColorId);
        if (color.maxColorComponent > 0.02f)
        {
          return color;
        }
      }

      if (source.HasProperty("_Color"))
      {
        var color = source.GetColor("_Color");
        if (color.maxColorComponent > 0.02f)
        {
          return color;
        }
      }

      var legacy = source.color;
      if (legacy.maxColorComponent > 0.02f)
      {
        return legacy;
      }

      return materialIndex == 0 ? DefaultSuitColor : DefaultAccentColor;
    }

    private static Texture ExtractBaseMap(Material source)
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
  }
}

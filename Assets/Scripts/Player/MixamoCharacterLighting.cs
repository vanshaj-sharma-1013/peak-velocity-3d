using UnityEngine;

namespace PeakVelocity3D.Player
{
  /// <summary>
  /// Keeps the Mixamo character readable in dark neon scenes without casting extra shadows.
  /// </summary>
  public sealed class MixamoCharacterLighting : MonoBehaviour
  {
    private const string LightName = "Mixamo_CharacterLight";

    private void LateUpdate()
    {
      EnsureCharacterLight();
    }

    private void EnsureCharacterLight()
    {
      var visualAnchor = transform.Find("Mixamo_Visual");
      if (visualAnchor == null || visualAnchor.childCount == 0)
      {
        return;
      }

      var existing = visualAnchor.Find(LightName);
      if (existing != null)
      {
        return;
      }

      var lightObject = new GameObject(LightName);
      lightObject.transform.SetParent(visualAnchor, false);
      lightObject.transform.localPosition = new Vector3(0f, 1.45f, -0.85f);

      var light = lightObject.AddComponent<Light>();
      light.type = LightType.Point;
      light.color = new Color(0.78f, 0.86f, 1f, 1f);
      light.intensity = 2.6f;
      light.range = 5.5f;
      light.shadows = LightShadows.None;
      light.renderMode = LightRenderMode.ForcePixel;
    }
  }
}

using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PeakVelocity3D.Visuals
{
  /// <summary>
  /// Builds post-processing at runtime when the scene volume profile is missing or empty.
  /// </summary>
  public static class PeakVelocityPostRuntime
  {
    public static void EnsurePostProcessing()
    {
      PeakVelocityVisualSettings.DisableConflictingGlobalVolume();

      var volumeObject = GameObject.Find(PeakVelocityVisualSettings.PostProcessVolumeName);
      if (volumeObject == null)
      {
        volumeObject = new GameObject(PeakVelocityVisualSettings.PostProcessVolumeName);
      }

      var volume = volumeObject.GetComponent<Volume>();
      if (volume == null)
      {
        volume = volumeObject.AddComponent<Volume>();
      }

      volume.isGlobal = true;
      volume.priority = 10f;
      volume.weight = 1f;

      if (volume.profile == null)
      {
        volume.profile = ScriptableObject.CreateInstance<VolumeProfile>();
      }

      if (PeakVelocitySceneBootstrap.IsPresent)
      {
        PeakVelocityVisualSettings.ConfigureSourceCityPostProfile(volume.profile);
        return;
      }

      var needsProfile = volume.profile.components.Count == 0;
      if (needsProfile)
      {
        PeakVelocityVisualSettings.ConfigurePostProfile(volume.profile);
      }
    }
  }
}

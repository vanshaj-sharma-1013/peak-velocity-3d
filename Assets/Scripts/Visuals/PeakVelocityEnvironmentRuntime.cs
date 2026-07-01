using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PeakVelocity3D.Visuals
{
  /// <summary>
  /// Applies SOURCE city visuals and ensures the procedural city exists at runtime.
  /// </summary>
  public static class PeakVelocityEnvironmentRuntime
  {
    private const string VisualDirectorName = "PV3D_VisualDirector";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void OnSceneLoaded()
    {
      PeakVelocityVisualSettings.ApplySourceCityTheme();
      PeakVelocityVisualSettings.DisableConflictingGlobalVolume();
      PeakVelocityVisualSettings.StabilizePlayModeShadows();
      PeakVelocityPostRuntime.EnsurePostProcessing();

      if (PeakVelocityWorldRuntime.NeedsWorldRebuild())
      {
        PeakVelocityWorldRuntime.BuildIfNeeded();
      }
      else
      {
        var environment = GameObject.Find("Environment");
        var cityRoot = environment != null
          ? environment.transform.Find(ArchitectureCityLayout.CityRootName)
          : null;
        if (cityRoot != null)
        {
          ArchitectureMaterialFixer.FixMaterials(cityRoot);
        }
      }

      PeakVelocityWorldRuntime.BuildVehiclesIfNeeded();
      DisableNightVisualDirector();
    }

    private static void DisableNightVisualDirector()
    {
      var directorObject = GameObject.Find(VisualDirectorName);
      if (directorObject == null)
      {
        return;
      }

      var director = directorObject.GetComponent<CinematicVisualDirector>();
      if (director != null)
      {
        director.enabled = false;
      }
    }
  }
}

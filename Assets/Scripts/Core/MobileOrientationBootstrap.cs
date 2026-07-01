using UnityEngine;

namespace PeakVelocity3D.Core
{
  /// <summary>
  /// Locks the game to landscape on mobile so HUD layout and camera controls stay consistent.
  /// </summary>
  public static class MobileOrientationBootstrap
  {
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ForceLandscape()
    {
      if (!Application.isMobilePlatform)
      {
        return;
      }

      Screen.autorotateToPortrait = false;
      Screen.autorotateToPortraitUpsideDown = false;
      Screen.autorotateToLandscapeLeft = true;
      Screen.autorotateToLandscapeRight = true;
      Screen.orientation = ScreenOrientation.LandscapeLeft;
    }
  }
}

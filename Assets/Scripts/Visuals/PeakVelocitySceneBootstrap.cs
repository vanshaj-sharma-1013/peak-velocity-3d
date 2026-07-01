using UnityEngine;

namespace PeakVelocity3D.Visuals
{
  /// <summary>
  /// Marks scenes configured in the editor so runtime bootstrap does not override lighting and post FX.
  /// </summary>
  [DisallowMultipleComponent]
  public sealed class PeakVelocitySceneBootstrap : MonoBehaviour
  {
    public const string ObjectName = "PV3D_SceneBootstrap";

    public static bool IsPresent => GameObject.Find(ObjectName) != null;
  }

}

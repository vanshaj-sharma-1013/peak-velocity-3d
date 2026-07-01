using UnityEngine;

namespace PeakVelocity3D.Player
{
  /// <summary>
  /// References Mixamo animation clips used by the player locomotion graph.
  /// </summary>
  [CreateAssetMenu(fileName = "MixamoAnimationSet", menuName = "Peak Velocity/Mixamo Animation Set")]
  public class MixamoAnimationSet : ScriptableObject
  {
    public AnimationClip Idle;
    public AnimationClip Run;
    public AnimationClip Jump;
    public AnimationClip Dash;
  }
}

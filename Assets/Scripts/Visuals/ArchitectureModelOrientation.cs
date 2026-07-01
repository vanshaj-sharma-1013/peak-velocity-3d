using UnityEngine;

namespace PeakVelocity3D.Visuals
{
  /// <summary>
  /// Picks a rotation so imported FBX models stand upright regardless of Blender axis.
  /// </summary>
  public static class ArchitectureModelOrientation
  {
    private static readonly Quaternion[] CandidateRotations =
    {
      Quaternion.identity,
      Quaternion.Euler(-90f, 0f, 0f),
      Quaternion.Euler(90f, 0f, 0f),
      Quaternion.Euler(0f, 0f, -90f),
      Quaternion.Euler(0f, 0f, 90f),
      Quaternion.Euler(-90f, 90f, 0f),
      Quaternion.Euler(-90f, 180f, 0f),
      Quaternion.Euler(-90f, 270f, 0f),
    };

    public static void Place(
      Transform root,
      Vector3 worldPosition,
      float yawDegrees,
      float uniformScale)
    {
      if (root == null)
      {
        return;
      }

      root.localScale = Vector3.one * uniformScale;
      root.localRotation = FindBestUprightRotation(root);
      root.Rotate(0f, yawDegrees, 0f, Space.Self);
      root.position = worldPosition;
      SnapToGround(root);
    }

    public static Quaternion FindBestUprightRotation(Transform root)
    {
      var bestRotation = Quaternion.identity;
      var bestHeight = 0f;

      foreach (var candidate in CandidateRotations)
      {
        root.localRotation = candidate;
        var size = MeasureWorldSize(root);
        var height = size.y;
        var footprint = Mathf.Max(size.x, size.z);

        if (height < 0.25f)
        {
          continue;
        }

        // Prefer tall Y with reasonable footprint (standing building, not a flat slab).
        var score = height - footprint * 0.15f;
        if (score > bestHeight)
        {
          bestHeight = score;
          bestRotation = candidate;
        }
      }

      return bestRotation;
    }

    public static void SnapToGround(Transform root)
    {
      var renderers = root.GetComponentsInChildren<Renderer>(true);
      if (renderers.Length == 0)
      {
        return;
      }

      var minY = float.MaxValue;
      foreach (var renderer in renderers)
      {
        if (renderer == null || !renderer.enabled)
        {
          continue;
        }

        minY = Mathf.Min(minY, renderer.bounds.min.y);
      }

      if (minY == float.MaxValue)
      {
        return;
      }

      var offset = -minY;
      if (Mathf.Abs(offset) > 0.001f)
      {
        root.position += new Vector3(0f, offset, 0f);
      }
    }

    private static Vector3 MeasureWorldSize(Transform root)
    {
      var renderers = root.GetComponentsInChildren<Renderer>(true);
      if (renderers.Length == 0)
      {
        return Vector3.one;
      }

      var bounds = renderers[0].bounds;
      for (var i = 1; i < renderers.Length; i++)
      {
        bounds.Encapsulate(renderers[i].bounds);
      }

      return bounds.size;
    }
  }
}

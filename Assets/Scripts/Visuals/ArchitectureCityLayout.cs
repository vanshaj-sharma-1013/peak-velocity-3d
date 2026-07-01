using System.Collections.Generic;
using UnityEngine;

namespace PeakVelocity3D.Visuals
{
  public enum ArchitectureDistrict
  {
    Civic,
    Downtown,
    Residential,
    Roads
  }

  public readonly struct RoadStrip
  {
    public readonly Vector3 Position;
    public readonly Vector3 Scale;

    public RoadStrip(Vector3 position, Vector3 scale)
    {
      Position = position;
      Scale = scale;
    }
  }

  /// <summary>
  /// Master city grid constants — procedural zones built by CityGridGenerator.
  /// </summary>
  public static class ArchitectureCityLayout
  {
    public const string CityRootName = "Architecture_City";
    public const string VersionMarkerName = "Architecture_City_V4";

    public const int LayoutSeed = 42851;
    public const float CellSize = 24f;
    public const int GridHalfExtent = 6;
    public const int RoadInterval = 2;

    private const float RoadWidth = 10f;
    private const float RoadThickness = 0.08f;
    private const float RoadHeight = 0.04f;

    public static readonly Vector3[] VehicleSpawnPositions =
    {
      new Vector3(0f, 0.75f, 18f),
      new Vector3(18f, 0.75f, 0f),
      new Vector3(-18f, 0.75f, 0f),
      new Vector3(0f, 0.75f, -18f),
      new Vector3(36f, 0.75f, 36f),
      new Vector3(-36f, 0.75f, 36f),
      new Vector3(36f, 0.75f, -36f),
      new Vector3(-36f, 0.75f, -36f),
      new Vector3(72f, 0.75f, 0f),
      new Vector3(-72f, 0.75f, 0f),
      new Vector3(0f, 0.75f, 72f),
      new Vector3(0f, 0.75f, -72f),
    };

    public static RoadStrip[] GetRoadStrips()
    {
      var strips = new List<RoadStrip>();
      var roadLength = GridHalfExtent * CellSize * 2f + RoadWidth + CellSize;

      for (var index = -GridHalfExtent; index <= GridHalfExtent; index += RoadInterval)
      {
        var offset = index * CellSize;
        strips.Add(new RoadStrip(
          new Vector3(offset, RoadHeight, 0f),
          new Vector3(RoadWidth, RoadThickness, roadLength)));

        strips.Add(new RoadStrip(
          new Vector3(0f, RoadHeight, offset),
          new Vector3(roadLength, RoadThickness, RoadWidth)));
      }

      return strips.ToArray();
    }
  }
}

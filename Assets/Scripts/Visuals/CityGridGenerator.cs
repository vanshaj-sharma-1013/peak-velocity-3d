using System.Collections.Generic;
using UnityEngine;

namespace PeakVelocity3D.Visuals
{
  /// <summary>
  /// Procedural three-zone city: downtown core, commercial mid-town, suburban horizon.
  /// </summary>
  public static class CityGridGenerator
  {
    private const float CellSize = 24f;
    private const int GridHalfExtent = 6;
    private const int RoadInterval = 2;

    private static readonly string[] Skyscrapers =
    {
      "Building4",
      "Building1_Large",
      "Building2_Large",
      "Building3_Big",
    };

    private static readonly string[] Commercial =
    {
      "Building1_Small",
      "Building2_Small",
      "Building3_Small",
      "Flat",
      "Flat2",
      "Bank",
      "Shop",
      "Hospital",
    };

    private static readonly string[] Suburban =
    {
      "House",
      "House2",
      "House3",
      "House4",
      "House5",
    };

    public static void Generate(
      Transform cityRoot,
      System.Func<string, Transform, GameObject> spawnModel,
      System.Action<GameObject, string, int> onSpawned)
    {
      var zoneRoots = new Dictionary<CityZone, Transform>
      {
        { CityZone.DowntownCore, CreateChild(cityRoot, "Zone1_Downtown_Core") },
        { CityZone.CommercialMidTown, CreateChild(cityRoot, "Zone2_Commercial_MidTown") },
        { CityZone.SuburbsHorizon, CreateChild(cityRoot, "Zone3_Suburbs_Horizon") },
      };

      var buildingIndex = 0;
      var random = new System.Random(ArchitectureCityLayout.LayoutSeed);

      for (var gx = -GridHalfExtent; gx <= GridHalfExtent; gx++)
      {
        for (var gz = -GridHalfExtent; gz <= GridHalfExtent; gz++)
        {
          if (IsRoadCell(gx, gz))
          {
            continue;
          }

          var zone = ResolveZone(gx, gz);
          if (zone == CityZone.None)
          {
            continue;
          }

          var modelName = PickModel(zone, gx, gz, random);
          if (string.IsNullOrEmpty(modelName))
          {
            continue;
          }

          if (!zoneRoots.TryGetValue(zone, out var zoneRoot))
          {
            continue;
          }

          var position = CellToWorld(gx, gz);
          var yaw = PickYaw(gx, gz, zone, random);
          var scale = PickScale(zone, modelName);

          var instance = spawnModel(modelName, zoneRoot);
          if (instance == null)
          {
            Debug.LogWarning($"[Peak Velocity 3D] Missing architecture model: {modelName}");
            continue;
          }

          instance.name = $"{modelName}_{buildingIndex}";
          ArchitectureModelOrientation.Place(instance.transform, position, yaw, scale);
          ArchitectureMaterialFixer.FixMaterials(instance.transform);
          onSpawned?.Invoke(instance, modelName, buildingIndex);
          buildingIndex++;
        }
      }

      PlaceLandmarks(zoneRoots[CityZone.CommercialMidTown], spawnModel, onSpawned, ref buildingIndex, random);
    }

    private static void PlaceLandmarks(
      Transform zoneRoot,
      System.Func<string, Transform, GameObject> spawnModel,
      System.Action<GameObject, string, int> onSpawned,
      ref int buildingIndex,
      System.Random random)
    {
      SpawnLandmark(zoneRoot, spawnModel, onSpawned, ref buildingIndex, "Hospital", new Vector3(-52f, 0f, 36f), 90f, 2.2f);
      SpawnLandmark(zoneRoot, spawnModel, onSpawned, ref buildingIndex, "Bank", new Vector3(52f, 0f, 36f), -90f, 2.2f);
      SpawnLandmark(zoneRoot, spawnModel, onSpawned, ref buildingIndex, "Shop", new Vector3(-52f, 0f, -36f), 90f, 2.2f);
      SpawnLandmark(zoneRoot, spawnModel, onSpawned, ref buildingIndex, "Building4", new Vector3(0f, 0f, 72f), 180f, 2.6f);
    }

    private static void SpawnLandmark(
      Transform zoneRoot,
      System.Func<string, Transform, GameObject> spawnModel,
      System.Action<GameObject, string, int> onSpawned,
      ref int buildingIndex,
      string modelName,
      Vector3 position,
      float yaw,
      float scale)
    {
      var instance = spawnModel(modelName, zoneRoot);
      if (instance == null)
      {
        return;
      }

      instance.name = $"{modelName}_landmark_{buildingIndex}";
      ArchitectureModelOrientation.Place(instance.transform, position, yaw, scale);
      ArchitectureMaterialFixer.FixMaterials(instance.transform);
      onSpawned?.Invoke(instance, modelName, buildingIndex);
      buildingIndex++;
    }

    private static CityZone ResolveZone(int gx, int gz)
    {
      var absX = Mathf.Abs(gx);
      var absZ = Mathf.Abs(gz);

      // Central movement corridor — player start, kept open.
      if (gx == 0 && absZ <= 1)
      {
        return CityZone.None;
      }

      // Zone 1: dense skyscraper canyons along the main north-south corridor.
      if (absX <= 2 && absZ <= 3)
      {
        return CityZone.DowntownCore;
      }

      // Zone 2: commercial blocks flanking downtown.
      if (absX <= 4 && absZ <= 5)
      {
        return CityZone.CommercialMidTown;
      }

      // Zone 3: suburban fill on the fringes and horizon.
      if (absX >= 3 || absZ >= 4)
      {
        return CityZone.SuburbsHorizon;
      }

      return CityZone.CommercialMidTown;
    }

    private static string PickModel(CityZone zone, int gx, int gz, System.Random random)
    {
      string[] pool;
      switch (zone)
      {
        case CityZone.DowntownCore:
          pool = Skyscrapers;
          break;
        case CityZone.CommercialMidTown:
          pool = Commercial;
          break;
        case CityZone.SuburbsHorizon:
          pool = Suburban;
          break;
        default:
          return null;
      }

      var index = random.Next(pool.Length);
      return pool[index];
    }

    private static float PickScale(CityZone zone, string modelName)
    {
      if (zone == CityZone.DowntownCore)
      {
        return modelName == "Building4" ? 2.6f : 2.2f;
      }

      if (zone == CityZone.CommercialMidTown)
      {
        return modelName is "Bank" or "Shop" or "Hospital" ? 2.2f : 2f;
      }

      return 1.8f;
    }

    private static float PickYaw(int gx, int gz, CityZone zone, System.Random random)
    {
      if (zone == CityZone.DowntownCore)
      {
        return gx < 0 ? 90f : gx > 0 ? -90f : gz < 0 ? 0f : 180f;
      }

      if (zone == CityZone.SuburbsHorizon)
      {
        return (float)(random.NextDouble() * 360f);
      }

      return gx < 0 ? 90f : gx > 0 ? -90f : 0f;
    }

    private static bool IsRoadCell(int gx, int gz)
    {
      return gx % RoadInterval == 0 || gz % RoadInterval == 0;
    }

    private static Vector3 CellToWorld(int gx, int gz)
    {
      var offset = CellSize * 0.32f;
      var side = Mathf.Sign(gx);
      if (side == 0)
      {
        side = Mathf.Sign(gz);
      }

      if (side == 0)
      {
        side = 1f;
      }

      var x = gx * CellSize + side * offset;
      var z = gz * CellSize + Mathf.Sign(gz == 0 ? 1 : gz) * offset;
      return new Vector3(x, 0f, z);
    }

    private static Transform CreateChild(Transform parent, string name)
    {
      var child = new GameObject(name).transform;
      child.SetParent(parent, false);
      return child;
    }

    private enum CityZone
    {
      None,
      DowntownCore,
      CommercialMidTown,
      SuburbsHorizon,
    }
  }
}

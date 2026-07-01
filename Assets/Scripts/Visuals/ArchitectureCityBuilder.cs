using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace PeakVelocity3D.Visuals
{
  /// <summary>
  /// Builds the procedural three-zone city from Architecture FBX models (editor + runtime).
  /// </summary>
  public static class ArchitectureCityBuilder
  {
    private const string EnvironmentRootName = "Environment";
    private const string ModelsFolder = "Assets/Models/Architecture";
    private const int MinimumBuildingRenderers = 20;

    public static void BuildEnvironment(Transform environmentRoot, Material roadMaterial, Material roadAccentMaterial)
    {
      if (environmentRoot == null)
      {
        return;
      }

      ClearChildren(environmentRoot);

      var versionMarker = new GameObject(ArchitectureCityLayout.VersionMarkerName);
      versionMarker.transform.SetParent(environmentRoot, false);

      var cityRoot = new GameObject(ArchitectureCityLayout.CityRootName);
      cityRoot.transform.SetParent(environmentRoot, false);

      var roadsRoot = CreateChild(cityRoot.transform, "Roads");
      BuildRoads(roadsRoot, roadMaterial, roadAccentMaterial);

      CityGridGenerator.Generate(
        cityRoot.transform,
        SpawnModel,
        (instance, _, _) => EnsureColliders(instance));

      var placed = CountBuildingRenderers(cityRoot.transform);
      Debug.Log($"[Peak Velocity 3D] City generated — {placed} building renderers (V4 three-zone grid).");
    }

    public static bool IsArchitectureCityPresent() => IsCityReady();

    public static bool IsCityReady()
    {
      var environment = GameObject.Find(EnvironmentRootName);
      if (environment == null)
      {
        return false;
      }

      if (environment.transform.Find(ArchitectureCityLayout.VersionMarkerName) == null)
      {
        return false;
      }

      var cityRoot = environment.transform.Find(ArchitectureCityLayout.CityRootName);
      if (cityRoot == null)
      {
        return false;
      }

      return CountBuildingRenderers(cityRoot) >= MinimumBuildingRenderers;
    }

    public static int CountBuildingRenderers(Transform cityRoot)
    {
      if (cityRoot == null)
      {
        return 0;
      }

      var roads = cityRoot.Find("Roads");
      var count = 0;
      foreach (var renderer in cityRoot.GetComponentsInChildren<Renderer>(true))
      {
        if (renderer == null || !renderer.enabled)
        {
          continue;
        }

        if (roads != null && renderer.transform.IsChildOf(roads))
        {
          continue;
        }

        count++;
      }

      return count;
    }

    private static void BuildRoads(Transform roadsRoot, Material roadMaterial, Material roadAccentMaterial)
    {
      var roadIndex = 0;
      foreach (var strip in ArchitectureCityLayout.GetRoadStrips())
      {
        var road = GameObject.CreatePrimitive(PrimitiveType.Cube);
        road.name = $"Road_{roadIndex}";
        road.transform.SetParent(roadsRoot, false);
        road.transform.position = strip.Position;
        road.transform.localScale = strip.Scale;
        DestroyObject(road.GetComponent<BoxCollider>());
        ApplyMaterial(road, roadMaterial);

        if (roadAccentMaterial != null)
        {
          var isNorthSouth = strip.Scale.z > strip.Scale.x;
          var accent = GameObject.CreatePrimitive(PrimitiveType.Cube);
          accent.name = $"Road_{roadIndex}_CenterLine";
          accent.transform.SetParent(roadsRoot, false);
          var accentScale = strip.Scale;
          accent.transform.position = strip.Position + Vector3.up * 0.06f;
          accent.transform.localScale = new Vector3(
            isNorthSouth ? 0.25f : accentScale.x * 0.04f,
            accentScale.y,
            isNorthSouth ? accentScale.z * 0.04f : 0.25f);
          DestroyObject(accent.GetComponent<BoxCollider>());
          ApplyMaterial(accent, roadAccentMaterial);
        }

        roadIndex++;
      }
    }

    private static GameObject SpawnModel(string modelName, Transform parent)
    {
#if UNITY_EDITOR
      if (!Application.isPlaying)
      {
        var assetPath = $"{ModelsFolder}/{modelName}.fbx";
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        if (source == null)
        {
          return null;
        }

        var instance = PrefabUtility.InstantiatePrefab(source, parent) as GameObject;
        if (instance == null)
        {
          instance = Object.Instantiate(source, parent);
        }

        return instance;
      }
#endif

      var prefab = Resources.Load<GameObject>($"Architecture/{modelName}");
      if (prefab == null)
      {
        Debug.LogWarning($"[Peak Velocity 3D] Resources prefab missing: Architecture/{modelName}");
        return null;
      }

      return Object.Instantiate(prefab, parent);
    }

    private static void EnsureColliders(GameObject root)
    {
      if (root.GetComponentsInChildren<Collider>(true).Length > 0)
      {
        return;
      }

      foreach (var meshFilter in root.GetComponentsInChildren<MeshFilter>(true))
      {
        if (meshFilter.sharedMesh == null)
        {
          continue;
        }

        var meshCollider = meshFilter.gameObject.GetComponent<MeshCollider>();
        if (meshCollider == null)
        {
          meshCollider = meshFilter.gameObject.AddComponent<MeshCollider>();
        }

        meshCollider.sharedMesh = meshFilter.sharedMesh;
        meshCollider.convex = false;
      }

      if (root.GetComponentsInChildren<Collider>(true).Length == 0)
      {
        var renderers = root.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
          return;
        }

        var bounds = renderers[0].bounds;
        for (var i = 1; i < renderers.Length; i++)
        {
          bounds.Encapsulate(renderers[i].bounds);
        }

        var box = root.AddComponent<BoxCollider>();
        box.center = root.transform.InverseTransformPoint(bounds.center);
        box.size = bounds.size;
      }
    }

    private static Transform CreateChild(Transform parent, string name)
    {
      var child = new GameObject(name).transform;
      child.SetParent(parent, false);
      return child;
    }

    private static void ApplyMaterial(GameObject target, Material material)
    {
      if (material == null)
      {
        return;
      }

      var renderer = target.GetComponent<Renderer>();
      if (renderer != null)
      {
        renderer.sharedMaterial = material;
      }
    }

    private static void DestroyObject(Object target)
    {
      if (target == null)
      {
        return;
      }

      if (Application.isPlaying)
      {
        Object.Destroy(target);
        return;
      }

#if UNITY_EDITOR
      Object.DestroyImmediate(target);
#else
      Object.Destroy(target);
#endif
    }

    private static void ClearChildren(Transform parent)
    {
      for (var i = parent.childCount - 1; i >= 0; i--)
      {
        var child = parent.GetChild(i).gameObject;
        if (Application.isPlaying)
        {
          Object.Destroy(child);
        }
        else
        {
          Object.DestroyImmediate(child);
        }
      }
    }
  }
}

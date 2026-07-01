using System.IO;
using UnityEditor;
using UnityEngine;

namespace PeakVelocity3D.Editor
{
  /// <summary>
  /// Configures architecture FBX imports and builds Resources prefabs for runtime city loading.
  /// </summary>
  public static class ArchitectureCitySetupEditor
  {
    private const string ModelsFolder = "Assets/Models/Architecture";
    private const string ResourcesFolder = "Assets/Resources/Architecture";

    public static bool PrepareArchitectureAssets()
    {
      if (!Directory.Exists(ModelsFolder))
      {
        Debug.LogError($"[Peak Velocity 3D] Architecture folder missing: {ModelsFolder}");
        return false;
      }

      if (!Directory.Exists(ResourcesFolder))
      {
        Directory.CreateDirectory(ResourcesFolder);
      }

      var fbxFiles = Directory.GetFiles(ModelsFolder, "*.fbx");
      if (fbxFiles.Length == 0)
      {
        Debug.LogError("[Peak Velocity 3D] No architecture FBX files found.");
        return false;
      }

      foreach (var file in fbxFiles)
      {
        var assetPath = file.Replace('\\', '/');
        if (!assetPath.StartsWith("Assets/"))
        {
          var projectRoot = Directory.GetParent(Application.dataPath).FullName.Replace('\\', '/');
          assetPath = assetPath.Replace(projectRoot + "/", string.Empty);
        }

        ConfigureImporter(assetPath);
      }

      AssetDatabase.SaveAssets();
      AssetDatabase.Refresh();

      var builtCount = 0;
      foreach (var file in fbxFiles)
      {
        var assetPath = ToAssetPath(file);
        if (BuildPrefab(assetPath))
        {
          builtCount++;
        }
      }

      AssetDatabase.SaveAssets();
      AssetDatabase.Refresh();
      Debug.Log($"[Peak Velocity 3D] Architecture ready — {builtCount} building prefabs in Resources/Architecture.");
      return true;
    }

    private static void ConfigureImporter(string assetPath)
    {
      var importer = AssetImporter.GetAtPath(assetPath) as ModelImporter;
      if (importer == null)
      {
        return;
      }

      var needsReimport =
        importer.materialImportMode != ModelImporterMaterialImportMode.ImportViaMaterialDescription ||
        importer.animationType != ModelImporterAnimationType.None ||
        importer.importAnimation ||
        importer.importConstraints ||
        importer.meshCompression != ModelImporterMeshCompression.Off ||
        importer.isReadable ||
        Mathf.Abs(importer.globalScale - 1f) > 0.001f ||
        !importer.weldVertices;

      importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
      importer.animationType = ModelImporterAnimationType.None;
      importer.importAnimation = false;
      importer.importConstraints = false;
      importer.meshCompression = ModelImporterMeshCompression.Off;
      importer.isReadable = false;
      importer.globalScale = 1f;
      importer.weldVertices = true;

      if (needsReimport)
      {
        importer.SaveAndReimport();
      }
    }

    private static bool BuildPrefab(string assetPath)
    {
      var model = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
      if (model == null)
      {
        return false;
      }

      var modelName = Path.GetFileNameWithoutExtension(assetPath);
      var prefabPath = $"{ResourcesFolder}/{modelName}.prefab";
      var projectRoot = Directory.GetParent(Application.dataPath).FullName;
      var sourceDiskPath = Path.Combine(projectRoot, assetPath.Replace('/', Path.DirectorySeparatorChar));
      var prefabDiskPath = Path.Combine(projectRoot, prefabPath.Replace('/', Path.DirectorySeparatorChar));

      if (File.Exists(prefabDiskPath) &&
          File.Exists(sourceDiskPath) &&
          File.GetLastWriteTimeUtc(prefabDiskPath) >= File.GetLastWriteTimeUtc(sourceDiskPath))
      {
        return true;
      }

      var instance = PrefabUtility.InstantiatePrefab(model) as GameObject;
      if (instance == null)
      {
        return false;
      }

      instance.name = modelName;
      StripPhysics(instance);
      PeakVelocity3D.Visuals.ArchitectureMaterialFixer.FixMaterials(instance.transform);
      PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
      Object.DestroyImmediate(instance);
      return true;
    }

    private static void StripPhysics(GameObject root)
    {
      foreach (var collider in root.GetComponentsInChildren<Collider>(true))
      {
        Object.DestroyImmediate(collider);
      }

      foreach (var rigidbody in root.GetComponentsInChildren<Rigidbody>(true))
      {
        Object.DestroyImmediate(rigidbody);
      }
    }

    private static string ToAssetPath(string fullPath)
    {
      var normalized = fullPath.Replace('\\', '/');
      var dataPath = Application.dataPath.Replace('\\', '/');
      if (normalized.StartsWith(dataPath))
      {
        return "Assets" + normalized.Substring(dataPath.Length);
      }

      return normalized;
    }
  }
}

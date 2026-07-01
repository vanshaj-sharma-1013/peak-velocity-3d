using System.IO;
using PeakVelocity3D.Player;
using UnityEditor;
using UnityEngine;

namespace PeakVelocity3D.Editor
{
  /// <summary>
  /// Imports Mixamo FBX files, builds Resources assets, and wires the Exo Gray player prefab.
  /// </summary>
  public static class MixamoCharacterSetupEditor
  {
    private const string ModelsFolder = "Assets/Models";
    private const string ResourcesFolder = "Assets/Resources/Mixamo";
    private const string CharacterFbx = "Exo Gray.fbx";
    private const string IdleFbx = "Exo Gray@Happy Idle.fbx";
    private const string RunFbx = "Exo Gray@Running.fbx";
    private const string JumpFbx = "Exo Gray@Jumping Up.fbx";
    private const string DashFbx = "Exo Gray@Crouched To Sprinting.fbx";

    [InitializeOnLoadMethod]
    private static void AutoSetupOnLoad()
    {
      EditorApplication.delayCall += TryAutoSetup;
    }

    public static void SetupFromMenu()
    {
      if (!BuildMixamoAssets())
      {
        Debug.LogError("Peak Velocity: Mixamo setup failed. Ensure FBX files exist under Assets/Models.");
        return;
      }

      Debug.Log("Peak Velocity: Mixamo character setup complete.");
    }

    private static void TryAutoSetup()
    {
      if (EditorApplication.isPlayingOrWillChangePlaymode)
      {
        return;
      }

      var animationSetPath = $"{ResourcesFolder}/ExoGrayAnimations.asset";
      if (File.Exists(animationSetPath))
      {
        return;
      }

      if (!File.Exists(Path.Combine(ModelsFolder, CharacterFbx)))
      {
        return;
      }

      BuildMixamoAssets();
    }

    private static bool BuildMixamoAssets()
    {
      if (!Directory.Exists(ModelsFolder))
      {
        return false;
      }

      var characterPath = $"{ModelsFolder}/{CharacterFbx}";
      if (!File.Exists(characterPath))
      {
        return false;
      }

      ConfigureModelImporter(characterPath, isCharacter: true);

      AssetDatabase.SaveAssets();
      AssetDatabase.Refresh();

      var avatar = LoadAvatar(characterPath);
      if (avatar == null)
      {
        Debug.LogError("Peak Velocity: Failed to create humanoid avatar from Exo Gray.fbx");
        return false;
      }

      ConfigureAnimationImporter($"{ModelsFolder}/{IdleFbx}", avatar);
      ConfigureAnimationImporter($"{ModelsFolder}/{RunFbx}", avatar);
      ConfigureAnimationImporter($"{ModelsFolder}/{JumpFbx}", avatar);
      ConfigureAnimationImporter($"{ModelsFolder}/{DashFbx}", avatar);

      AssetDatabase.SaveAssets();
      AssetDatabase.Refresh();

      if (!Directory.Exists(ResourcesFolder))
      {
        Directory.CreateDirectory(ResourcesFolder);
      }

      var idleClip = LoadFirstAnimationClip($"{ModelsFolder}/{IdleFbx}");
      var runClip = LoadFirstAnimationClip($"{ModelsFolder}/{RunFbx}");
      var jumpClip = LoadFirstAnimationClip($"{ModelsFolder}/{JumpFbx}");
      var dashClip = LoadFirstAnimationClip($"{ModelsFolder}/{DashFbx}");

      var animationSet = GetOrCreateScriptableObject<MixamoAnimationSet>($"{ResourcesFolder}/ExoGrayAnimations.asset");
      animationSet.Idle = idleClip;
      animationSet.Run = runClip;
      animationSet.Jump = jumpClip;
      animationSet.Dash = dashClip;
      EditorUtility.SetDirty(animationSet);

      var modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(characterPath);
      if (modelPrefab == null)
      {
        return false;
      }

      var prefabPath = $"{ResourcesFolder}/ExoGray.prefab";
      var modelInstance = PrefabUtility.InstantiatePrefab(modelPrefab) as GameObject;
      if (modelInstance == null)
      {
        return false;
      }

      modelInstance.name = "ExoGray";
      StripPhysicsComponents(modelInstance);
      EnsureAnimator(modelInstance);
      MixamoMaterialFixer.FixCharacterMaterials(modelInstance.transform);

      PrefabUtility.SaveAsPrefabAsset(modelInstance, prefabPath);
      Object.DestroyImmediate(modelInstance);

      AssetDatabase.SaveAssets();
      AssetDatabase.Refresh();
      return true;
    }

    private static void ConfigureModelImporter(string assetPath, bool isCharacter)
    {
      var importer = AssetImporter.GetAtPath(assetPath) as ModelImporter;
      if (importer == null)
      {
        return;
      }

      importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
      importer.globalScale = 1f;
      importer.animationType = ModelImporterAnimationType.Human;
      importer.avatarSetup = isCharacter
        ? ModelImporterAvatarSetup.CreateFromThisModel
        : ModelImporterAvatarSetup.CopyFromOther;
      importer.importAnimation = true;
      importer.importConstraints = false;
      importer.meshCompression = ModelImporterMeshCompression.Off;
      importer.isReadable = false;

      if (!isCharacter)
      {
        var avatar = LoadAvatar($"{ModelsFolder}/{CharacterFbx}");
        if (avatar != null)
        {
          importer.sourceAvatar = avatar;
        }
      }

      importer.SaveAndReimport();
    }

    private static void ConfigureAnimationImporter(string assetPath, Avatar avatar)
    {
      var importer = AssetImporter.GetAtPath(assetPath) as ModelImporter;
      if (importer == null)
      {
        return;
      }

      importer.animationType = ModelImporterAnimationType.Human;
      importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
      importer.sourceAvatar = avatar;
      importer.importAnimation = true;
      importer.animationCompression = ModelImporterAnimationCompression.Optimal;
      importer.SaveAndReimport();
    }

    private static Avatar LoadAvatar(string characterPath)
    {
      var assets = AssetDatabase.LoadAllAssetsAtPath(characterPath);
      foreach (var asset in assets)
      {
        if (asset is Avatar avatar)
        {
          return avatar;
        }
      }

      return null;
    }

    private static AnimationClip LoadFirstAnimationClip(string assetPath)
    {
      var assets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
      foreach (var asset in assets)
      {
        if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
        {
          return clip;
        }
      }

      return null;
    }

    private static T GetOrCreateScriptableObject<T>(string assetPath) where T : ScriptableObject
    {
      var existing = AssetDatabase.LoadAssetAtPath<T>(assetPath);
      if (existing != null)
      {
        return existing;
      }

      var created = ScriptableObject.CreateInstance<T>();
      AssetDatabase.CreateAsset(created, assetPath);
      return created;
    }

    private static void StripPhysicsComponents(GameObject root)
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

    private static void EnsureAnimator(GameObject root)
    {
      var animator = root.GetComponentInChildren<Animator>();
      if (animator == null)
      {
        animator = root.AddComponent<Animator>();
      }

      animator.applyRootMotion = false;
      animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
    }
  }
}

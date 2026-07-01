using PeakVelocity3D.Core;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace PeakVelocity3D.Player
{
  /// <summary>
  /// Spawns the Mixamo Exo Gray visual on the player and disables legacy block-man visuals.
  /// </summary>
  [DefaultExecutionOrder(-150)]
  public class MixamoCharacterRuntime : MonoBehaviour
  {
    private const string CharacterPrefabResourcePath = "Mixamo/ExoGray";
    private const string AnimationSetResourcePath = "Mixamo/ExoGrayAnimations";

    [SerializeField] private float _modelScale = 1f;
    [SerializeField] private float _modelYOffset = -0.98f;
    [SerializeField] private float _modelYawOffset = 0f;

    private static bool _setupAttempted;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void BootstrapAllPlayers()
    {
      if (_setupAttempted)
      {
        return;
      }

      _setupAttempted = true;

      var managers = FindObjectsByType<PlayerStateManager>();
      foreach (var manager in managers)
      {
        if (manager == null)
        {
          continue;
        }

        var bootstrap = manager.GetComponent<MixamoCharacterRuntime>();
        if (bootstrap == null)
        {
          bootstrap = manager.gameObject.AddComponent<MixamoCharacterRuntime>();
        }

        bootstrap.TrySetupCharacter();
      }
    }

    private void Start()
    {
      TrySetupCharacter();
    }

    public void TrySetupCharacter()
    {
      var animationSet = LoadAnimationSet();
      if (animationSet == null || animationSet.Idle == null)
      {
        Debug.LogWarning(
          "Peak Velocity 3D: Mixamo character assets missing. Run menu Peak Velocity 3D > Setup Everything.");
        return;
      }

      DisableLegacyVisuals();

      if (GetComponent<MixamoCharacterLighting>() == null)
      {
        gameObject.AddComponent<MixamoCharacterLighting>();
      }

      var visualAnchor = transform.Find("Mixamo_Visual");
      if (visualAnchor == null)
      {
        var anchorObject = new GameObject("Mixamo_Visual");
        visualAnchor = anchorObject.transform;
        visualAnchor.SetParent(transform, false);
      }

      if (visualAnchor.childCount > 0)
      {
        var existingRoot = visualAnchor.GetChild(0);
        MixamoMaterialFixer.FixCharacterMaterials(existingRoot);
      }

      if (visualAnchor.childCount == 0)
      {
        if (!TrySpawnCharacterModel(visualAnchor))
        {
          return;
        }
      }

      var modelRoot = visualAnchor.childCount > 0 ? visualAnchor.GetChild(0) : visualAnchor;
      MixamoMaterialFixer.FixCharacterMaterials(modelRoot);

      var locomotion = GetComponent<PlayerLocomotionAnimator>();
      if (locomotion == null)
      {
        locomotion = gameObject.AddComponent<PlayerLocomotionAnimator>();
      }

      locomotion.Configure(modelRoot, animationSet, _modelScale, 0f);

      var superfoot = GetComponent<SuperfootController>();
      superfoot?.RefreshBodyRenderers();
    }

    private MixamoAnimationSet LoadAnimationSet()
    {
      var animationSet = Resources.Load<MixamoAnimationSet>(AnimationSetResourcePath);
      if (animationSet != null)
      {
        return animationSet;
      }

#if UNITY_EDITOR
      return CreateEditorAnimationSet();
#else
      return null;
#endif
    }

#if UNITY_EDITOR
    private static MixamoAnimationSet CreateEditorAnimationSet()
    {
      var set = ScriptableObject.CreateInstance<MixamoAnimationSet>();
      set.Idle = LoadEditorAnimationClip("Assets/Models/Exo Gray@Happy Idle.fbx");
      set.Run = LoadEditorAnimationClip("Assets/Models/Exo Gray@Running.fbx");
      set.Jump = LoadEditorAnimationClip("Assets/Models/Exo Gray@Jumping Up.fbx");
      set.Dash = LoadEditorAnimationClip("Assets/Models/Exo Gray@Crouched To Sprinting.fbx");
      return set;
    }

    private static AnimationClip LoadEditorAnimationClip(string assetPath)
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

    private static void StripEditorPhysicsComponents(GameObject root)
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

    private static void EnsureEditorAnimator(GameObject root)
    {
      var animator = root.GetComponentInChildren<Animator>();
      if (animator == null)
      {
        animator = root.AddComponent<Animator>();
      }

      animator.applyRootMotion = false;
      animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
    }
#endif

    private bool TrySpawnCharacterModel(Transform visualAnchor)
    {
      var characterPrefab = Resources.Load<GameObject>(CharacterPrefabResourcePath);
      if (characterPrefab != null)
      {
        var instance = Instantiate(characterPrefab, visualAnchor);
        instance.name = "ExoGray";
        instance.transform.localPosition = new Vector3(0f, _modelYOffset, 0f);
        instance.transform.localRotation = Quaternion.Euler(0f, _modelYawOffset, 0f);
        instance.transform.localScale = Vector3.one * _modelScale;
        return true;
      }

#if UNITY_EDITOR
      var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Exo Gray.fbx");
      if (model == null)
      {
        return false;
      }

      var editorInstance = PrefabUtility.InstantiatePrefab(model, visualAnchor) as GameObject;
      if (editorInstance == null)
      {
        return false;
      }

      editorInstance.name = "ExoGray";
      editorInstance.transform.localPosition = new Vector3(0f, _modelYOffset, 0f);
      editorInstance.transform.localRotation = Quaternion.Euler(0f, _modelYawOffset, 0f);
      editorInstance.transform.localScale = Vector3.one * _modelScale;
      StripEditorPhysicsComponents(editorInstance);
      EnsureEditorAnimator(editorInstance);
      return true;
#else
      return false;
#endif
    }

    private void DisableLegacyVisuals()
    {
      var procedural = GetComponent<ProceduralAnimator>();
      if (procedural != null)
      {
        procedural.enabled = false;
        procedural.SetVisualsVisible(false);
      }

      var legacyCharacter = transform.Find("Player_Character");
      if (legacyCharacter != null)
      {
        legacyCharacter.gameObject.SetActive(false);
      }

      var superheroVisual = transform.Find("Superhero_Visual");
      if (superheroVisual != null)
      {
        superheroVisual.gameObject.SetActive(false);
      }
    }
  }
}

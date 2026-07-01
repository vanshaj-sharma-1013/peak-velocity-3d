using UnityEngine;

namespace PeakVelocity3D.Player
{
  /// <summary>
  /// Builds and animates a modular superhero visual rig at runtime (persists in Play mode).
  /// </summary>
  [DefaultExecutionOrder(-100)]
  public class ProceduralAnimator : MonoBehaviour
  {
    private const string VisualRootName = "Superhero_Visual";

    private static readonly Color FallbackSkinColor = new Color(0.76f, 0.58f, 0.48f, 1f);
    private static readonly Color FallbackBodyColor = new Color(0.12f, 0.14f, 0.22f, 1f);
    private static readonly Color FallbackAccentColor = new Color(0.18f, 0.24f, 0.42f, 1f);
    private static readonly Color FallbackNeonColor = new Color(0.15f, 0.82f, 0.95f, 1f);
    private static readonly Color FallbackCapeColor = new Color(0.08f, 0.1f, 0.16f, 1f);
    private static readonly Color FallbackLimbColor = new Color(0.14f, 0.16f, 0.24f, 1f);

    [Header("Materials")]
    [SerializeField] private Material _bodyMaterial;
    [SerializeField] private Material _limbMaterial;
    [SerializeField] private Material _accentMaterial;

    [Header("Stride")]
    [SerializeField] private float _speedToPhaseMultiplier = 0.18f;
    [SerializeField] private float _maxLegSwing = 48f;
    [SerializeField] private float _maxArmSwing = 38f;
    [SerializeField] private float _idleBlendSpeed = 10f;
    [SerializeField] private float _stationarySpeedThreshold = 0.35f;

    private Rigidbody _rigidbody;
    private SuperfootController _controller;
    private Transform _visualRoot;
    private Transform _leftArmPivot;
    private Transform _rightArmPivot;
    private Transform _leftLegPivot;
    private Transform _rightLegPivot;
    private Renderer _torsoRenderer;
    private Renderer[] _allRenderers;
    private float _moveBlend;
    private bool _rigBuilt;

    public Renderer BodyRenderer => _torsoRenderer;

    public Renderer[] GetAllRenderers()
    {
      if (_allRenderers == null || _allRenderers.Length == 0)
      {
        CacheRenderers();
      }

      return _allRenderers;
    }

    public void SetVisualsVisible(bool visible)
    {
      if (_visualRoot != null)
      {
        _visualRoot.gameObject.SetActive(visible);
        return;
      }

      foreach (var renderer in GetAllRenderers())
      {
        if (renderer != null)
        {
          renderer.enabled = visible;
        }
      }
    }

    private void Awake()
    {
      _rigidbody = GetComponent<Rigidbody>();
      _controller = GetComponent<SuperfootController>();
      BuildSuperheroRigIfNeeded();
    }

    private void LateUpdate()
    {
      if (!_rigBuilt)
      {
        BuildSuperheroRigIfNeeded();
      }

      if (_rigidbody == null || _visualRoot == null || !_visualRoot.gameObject.activeSelf)
      {
        return;
      }

      var horizontalVelocity = Vector3.ProjectOnPlane(_rigidbody.linearVelocity, Vector3.up);
      var speed = horizontalVelocity.magnitude;
      var isMoving = speed > _stationarySpeedThreshold;
      var targetBlend = isMoving ? 1f : 0f;
      _moveBlend = Mathf.Lerp(_moveBlend, targetBlend, Time.deltaTime * _idleBlendSpeed);

      var phaseSpeed = speed * _speedToPhaseMultiplier;
      if (_controller != null && _controller.IsLightningSprinting)
      {
        phaseSpeed *= 2.5f;
      }

      var phase = Time.time * phaseSpeed;
      var legSwing = Mathf.Sin(phase) * _maxLegSwing * _moveBlend;
      var armSwing = Mathf.Sin(phase) * _maxArmSwing * _moveBlend;

      ApplyLimb(_leftLegPivot, legSwing);
      ApplyLimb(_rightLegPivot, -legSwing);
      ApplyLimb(_leftArmPivot, -armSwing);
      ApplyLimb(_rightArmPivot, armSwing);
    }

    private void BuildSuperheroRigIfNeeded()
    {
      if (_rigBuilt)
      {
        return;
      }

      var existingRoot = transform.Find(VisualRootName);
      if (existingRoot != null)
      {
        _visualRoot = existingRoot;
        BindExistingRigReferences();
        _rigBuilt = true;
        CacheRenderers();
        return;
      }

      CleanupLegacyVisuals();

      _visualRoot = new GameObject(VisualRootName).transform;
      _visualRoot.SetParent(transform, false);
      _visualRoot.localPosition = Vector3.zero;
      _visualRoot.localRotation = Quaternion.identity;

      var torso = CreatePart(
        _visualRoot,
        "Torso",
        PrimitiveType.Cube,
        new Vector3(0f, 0.15f, 0f),
        new Vector3(0.62f, 0.72f, 0.34f),
        _bodyMaterial,
        FallbackBodyColor,
        isNeon: false,
        isMetallicBody: true);

      _torsoRenderer = torso.GetComponent<Renderer>();

      CreatePart(
        _visualRoot,
        "Core",
        PrimitiveType.Capsule,
        new Vector3(0f, 0.05f, 0f),
        new Vector3(0.48f, 0.55f, 0.48f),
        _bodyMaterial,
        FallbackBodyColor,
        isNeon: false,
        isMetallicBody: true);

      CreatePart(
        _visualRoot,
        "ChestPlate",
        PrimitiveType.Cube,
        new Vector3(0f, 0.28f, 0.14f),
        new Vector3(0.42f, 0.34f, 0.1f),
        _accentMaterial != null ? _accentMaterial : _limbMaterial,
        FallbackAccentColor,
        isNeon: false,
        isMetallicBody: true);

      CreatePart(
        _visualRoot,
        "Head",
        PrimitiveType.Sphere,
        new Vector3(0f, 0.72f, 0f),
        new Vector3(0.36f, 0.36f, 0.36f),
        _bodyMaterial,
        FallbackSkinColor,
        isNeon: false,
        isMetallicBody: false,
        isSkin: true);

      CreatePart(
        _visualRoot,
        "Visor",
        PrimitiveType.Cube,
        new Vector3(0f, 0.74f, 0.14f),
        new Vector3(0.3f, 0.1f, 0.06f),
        _limbMaterial,
        FallbackNeonColor,
        isNeon: true,
        isMetallicBody: false);

      CreatePart(
        _visualRoot,
        "ShoulderPad_L",
        PrimitiveType.Cube,
        new Vector3(-0.38f, 0.48f, 0f),
        new Vector3(0.18f, 0.12f, 0.22f),
        _accentMaterial != null ? _accentMaterial : _bodyMaterial,
        FallbackAccentColor,
        isNeon: false,
        isMetallicBody: true);

      CreatePart(
        _visualRoot,
        "ShoulderPad_R",
        PrimitiveType.Cube,
        new Vector3(0.38f, 0.48f, 0f),
        new Vector3(0.18f, 0.12f, 0.22f),
        _accentMaterial != null ? _accentMaterial : _bodyMaterial,
        FallbackAccentColor,
        isNeon: false,
        isMetallicBody: true);

      CreatePart(
        _visualRoot,
        "Cape",
        PrimitiveType.Cube,
        new Vector3(0f, 0.2f, -0.22f),
        new Vector3(0.72f, 1.05f, 0.06f),
        null,
        FallbackCapeColor,
        isNeon: false,
        isMetallicBody: false);

      _leftArmPivot = CreateLimbPivot("LeftArm", new Vector3(-0.42f, 0.38f, 0f), new Vector3(0f, -0.22f, 0f));
      _rightArmPivot = CreateLimbPivot("RightArm", new Vector3(0.42f, 0.38f, 0f), new Vector3(0f, -0.22f, 0f));
      _leftLegPivot = CreateLimbPivot("LeftLeg", new Vector3(-0.18f, -0.28f, 0f), new Vector3(0f, -0.24f, 0f));
      _rightLegPivot = CreateLimbPivot("RightLeg", new Vector3(0.18f, -0.28f, 0f), new Vector3(0f, -0.24f, 0f));

      _rigBuilt = true;
      CacheRenderers();

      var superfoot = GetComponent<SuperfootController>();
      superfoot?.RefreshBodyRenderers();
    }

    private void BindExistingRigReferences()
    {
      _torsoRenderer = _visualRoot.Find("Torso")?.GetComponent<Renderer>();
      _leftArmPivot = _visualRoot.Find("LeftArm");
      _rightArmPivot = _visualRoot.Find("RightArm");
      _leftLegPivot = _visualRoot.Find("LeftLeg");
      _rightLegPivot = _visualRoot.Find("RightLeg");
    }

    private void CacheRenderers()
    {
      if (_visualRoot == null)
      {
        _allRenderers = GetComponentsInChildren<Renderer>(includeInactive: true);
        return;
      }

      _allRenderers = _visualRoot.GetComponentsInChildren<Renderer>(includeInactive: true);
    }

    private void CleanupLegacyVisuals()
    {
      var legacyNames = new[] { "Player_Character", "Player_Body", "PV3D_Body" };
      foreach (var legacyName in legacyNames)
      {
        var legacy = transform.Find(legacyName);
        if (legacy != null && legacy.name != VisualRootName)
        {
          DestroyImmediateSafe(legacy.gameObject);
        }
      }
    }

    private Transform CreateLimbPivot(string name, Vector3 pivotPosition, Vector3 meshOffset)
    {
      var pivot = new GameObject(name).transform;
      pivot.SetParent(_visualRoot, false);
      pivot.localPosition = pivotPosition;
      pivot.localRotation = Quaternion.identity;

      CreatePart(
        pivot,
        $"{name}_Mesh",
        PrimitiveType.Capsule,
        meshOffset,
        new Vector3(0.14f, 0.38f, 0.14f),
        _limbMaterial,
        FallbackLimbColor,
        isNeon: false,
        isMetallicBody: true);

      return pivot;
    }

    private static GameObject CreatePart(
      Transform parent,
      string name,
      PrimitiveType primitive,
      Vector3 localPosition,
      Vector3 localScale,
      Material assignedMaterial,
      Color fallbackColor,
      bool isNeon,
      bool isMetallicBody,
      bool isSkin = false)
    {
      var part = GameObject.CreatePrimitive(primitive);
      part.name = name;
      part.transform.SetParent(parent, false);
      part.transform.localPosition = localPosition;
      part.transform.localRotation = Quaternion.identity;
      part.transform.localScale = localScale;

      var collider = part.GetComponent<Collider>();
      if (collider != null)
      {
        DestroyImmediateSafe(collider);
      }

      var renderer = part.GetComponent<Renderer>();
      if (renderer != null)
      {
        renderer.sharedMaterial = assignedMaterial != null
          ? assignedMaterial
          : CreateRuntimeMaterial(fallbackColor, isNeon, isMetallicBody, isSkin);
      }

      return part;
    }

    private static Material CreateRuntimeMaterial(
      Color color,
      bool isNeon,
      bool isMetallicBody,
      bool isSkin = false)
    {
      var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
      var material = new Material(shader);

      if (material.HasProperty("_BaseColor"))
      {
        material.SetColor("_BaseColor", color);
      }

      if (material.HasProperty("_Color"))
      {
        material.SetColor("_Color", color);
      }

      material.color = color;

      if (isSkin)
      {
        ApplyProceduralTexture(material, CreateSkinTexture(), new Vector2(1f, 1f));
        material.SetFloat("_Smoothness", 0.42f);
        material.SetFloat("_Metallic", 0.02f);
      }
      else if (isNeon)
      {
        if (material.HasProperty("_EmissionColor"))
        {
          material.SetColor("_EmissionColor", color * 2.8f);
        }

        material.EnableKeyword("_EMISSION");
        material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        material.SetFloat("_Smoothness", 0.88f);
      }
      else if (isMetallicBody)
      {
        ApplyProceduralTexture(material, CreateFabricTexture(color), new Vector2(2f, 2f));
        material.SetFloat("_Smoothness", 0.72f);
        material.SetFloat("_Metallic", 0.55f);
      }
      else
      {
        material.SetFloat("_Smoothness", 0.35f);
        material.SetFloat("_Metallic", 0.08f);
      }

      return material;
    }

    private static void ApplyProceduralTexture(Material material, Texture2D texture, Vector2 scale)
    {
      if (material.HasProperty("_BaseMap"))
      {
        material.SetTexture("_BaseMap", texture);
        material.SetTextureScale("_BaseMap", scale);
      }

      if (material.HasProperty("_MainTex"))
      {
        material.SetTexture("_MainTex", texture);
        material.mainTextureScale = scale;
      }
    }

    private static Texture2D CreateSkinTexture()
    {
      const int size = 64;
      var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
      {
        filterMode = FilterMode.Bilinear,
        wrapMode = TextureWrapMode.Repeat
      };

      var baseColor = FallbackSkinColor;
      var shadow = baseColor * 0.82f;
      var highlight = Color.Lerp(baseColor, Color.white, 0.12f);
      var random = new System.Random(9001);

      for (var y = 0; y < size; y++)
      {
        for (var x = 0; x < size; x++)
        {
          var noise = (float)random.NextDouble() * 0.06f;
          var pore = ((x * 17 + y * 31) % 7 == 0) ? -0.04f : 0f;
          var t = (Mathf.Sin(x * 0.18f) + Mathf.Cos(y * 0.22f)) * 0.5f + 0.5f;
          var color = Color.Lerp(shadow, highlight, t) + new Color(noise, noise, noise, 0f);
          color += new Color(pore, pore, pore, 0f);
          texture.SetPixel(x, y, color);
        }
      }

      texture.Apply();
      return texture;
    }

    private static Texture2D CreateFabricTexture(Color baseColor)
    {
      const int size = 64;
      var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
      {
        filterMode = FilterMode.Bilinear,
        wrapMode = TextureWrapMode.Repeat
      };

      var weaveDark = baseColor * 0.88f;
      var weaveLight = Color.Lerp(baseColor, Color.white, 0.08f);

      for (var y = 0; y < size; y++)
      {
        for (var x = 0; x < size; x++)
        {
          var warp = x % 4 < 2;
          var weft = y % 4 < 2;
          var color = warp ^ weft ? weaveLight : weaveDark;
          texture.SetPixel(x, y, color);
        }
      }

      texture.Apply();
      return texture;
    }

    private static void DestroyImmediateSafe(Object target)
    {
      if (target == null)
      {
        return;
      }

      if (Application.isPlaying)
      {
        Destroy(target);
      }
      else
      {
        DestroyImmediate(target);
      }
    }

    private static void ApplyLimb(Transform limbPivot, float swingAngle)
    {
      if (limbPivot == null)
      {
        return;
      }

      limbPivot.localRotation = Quaternion.Euler(swingAngle, 0f, 0f);
    }
  }
}

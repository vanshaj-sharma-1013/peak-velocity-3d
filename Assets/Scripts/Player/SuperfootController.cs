using PeakVelocity3D.Core;
using PeakVelocity3D.Vehicles;
using UnityEngine;

namespace PeakVelocity3D.Player
{
  /// <summary>
  /// Direct-velocity on-foot movement with lightning rail-dash and hijack targeting.
  /// </summary>
  [RequireComponent(typeof(Rigidbody))]
  public class SuperfootController : MonoBehaviour
  {
    private static readonly Color LightningBodyColor = new Color(1f, 0.98f, 0.55f, 1f);
    private static readonly Color LightningEmissionColor = new Color(1.8f, 1.6f, 0.4f, 1f);

    [Header("Movement")]
    [SerializeField] private float _moveSpeed = 12f;
    [SerializeField] private float _rotationSpeed = 18f;
    [SerializeField] private float _airControlMultiplier = 0.55f;
    [SerializeField] private float _groundAcceleration = 52f;
    [SerializeField] private float _groundDeceleration = 68f;
    [SerializeField] private float _airAcceleration = 28f;

    [Header("Lightning Dash")]
    [SerializeField] private float _lightningSpeedMultiplier = 5f;
    [SerializeField] private float _lightningDuration = 0.5f;
    [SerializeField] private float _lightningCooldown = 5f;
    [SerializeField] private int _trailPointCount = 14;
    [SerializeField] private float _trailWidth = 0.35f;

    [Header("Jump")]
    [SerializeField] private float _jumpForce = 6.5f;
    [SerializeField] private float _jumpAnimHoldDuration = 0.55f;
    [SerializeField] private float _groundCheckRadius = 0.28f;
    [SerializeField] private float _groundCheckOffset = 0.08f;
    [SerializeField] private LayerMask _groundMask = ~0;

    [Header("Hijack Detection")]
    [SerializeField] private float _hijackRayDistance = 18f;
    [SerializeField] private LayerMask _hijackableMask;

    private Rigidbody _rigidbody;
    private CapsuleCollider _capsule;
    private PlayerStateManager _stateManager;
    private ProceduralAnimator _proceduralAnimator;
    private PlayerLocomotionAnimator _locomotionAnimator;
    private Renderer[] _bodyRenderers;
    private MaterialPropertyBlock _materialPropertyBlock;
    private LineRenderer _lightningTrail;
    private Vector2 _moveInput;
    private bool _jumpRequested;
    private bool _isGrounded;
    private bool _isLightningSprinting;
    private float _lightningTimer;
    private float _lightningCooldownTimer;
    private Vector3 _lightningDirection = Vector3.forward;
    private bool _savedUseGravity = true;
    private float _jumpPhaseUntil;

    public float MoveSpeed => _moveSpeed;
    public float JumpForce => _jumpForce;
    public bool IsGrounded => _isGrounded;
    public bool HasMoveInput => _moveInput.sqrMagnitude > 0.08f;
    public bool IsInJumpPhase => Time.time < _jumpPhaseUntil || (!_isGrounded && _rigidbody.linearVelocity.y > 0.15f);
    public bool IsLightningSprinting => _isLightningSprinting;
    public float LightningCooldownRemaining => Mathf.Max(0f, _lightningCooldownTimer);
    public float LightningCooldownDuration => _lightningCooldown;
    public bool CanUseLightningDash => !_isLightningSprinting && _lightningCooldownTimer <= 0f;
    public float HorizontalSpeed =>
      _rigidbody == null
        ? 0f
        : Vector3.ProjectOnPlane(_rigidbody.linearVelocity, Vector3.up).magnitude;

    private void Awake()
    {
      _rigidbody = GetComponent<Rigidbody>();
      _capsule = GetComponent<CapsuleCollider>();
      _stateManager = GetComponent<PlayerStateManager>();
      _proceduralAnimator = GetComponent<ProceduralAnimator>();
      _locomotionAnimator = GetComponent<PlayerLocomotionAnimator>();
      _materialPropertyBlock = new MaterialPropertyBlock();

      _rigidbody.constraints = RigidbodyConstraints.FreezeRotation;
      _rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
      _rigidbody.collisionDetectionMode = CollisionDetectionMode.Continuous;
      _rigidbody.linearDamping = 0f;
      _rigidbody.angularDamping = 0f;
      _savedUseGravity = _rigidbody.useGravity;

      EnsureLightningTrail();
    }

    private void Start()
    {
      CacheBodyRenderers();
    }

    private void Update()
    {
      if (!isActiveAndEnabled || IsMovementBlocked())
      {
        return;
      }

      ReadInput();
      UpdateLightningDashTimer();
      UpdateLightningCooldownTimer();
      UpdateLightningVisuals();
      TryHijackFromCameraCenter();
    }

    private void FixedUpdate()
    {
      if (!isActiveAndEnabled || IsMovementBlocked())
      {
        return;
      }

      StabilizeRotation();
      EnforceUprightOrientation();
      UpdateGroundedState();
      ApplyMovement();
      ApplyJump();
      StabilizeRotation();
      EnforceUprightOrientation();
    }

    private void OnCollisionEnter(Collision collision)
    {
      StabilizeRotation();
    }

    private void OnCollisionStay(Collision collision)
    {
      StabilizeRotation();
    }

    private void StabilizeRotation()
    {
      if (_rigidbody == null)
      {
        return;
      }

      _rigidbody.angularVelocity = Vector3.zero;
    }

    public void SetMoveInput(Vector2 input)
    {
      _moveInput = Vector2.ClampMagnitude(input, 1f);
    }

    public void RequestJump()
    {
      _jumpRequested = true;
    }

    public void TriggerLightningDash()
    {
      if (_isLightningSprinting || !CanUseLightningDash)
      {
        return;
      }

      _lightningDirection = transform.forward;
      _lightningTimer = _lightningDuration;
      _isLightningSprinting = true;

      _savedUseGravity = _rigidbody.useGravity;
      _rigidbody.useGravity = false;

      var dashSpeed = _moveSpeed * _lightningSpeedMultiplier;
      _rigidbody.linearVelocity = _lightningDirection * dashSpeed;

      ApplyLightningMaterial(true);
      ResetLightningTrail();
    }

    public bool TryGetHijackableTarget(out RaycastHit hit)
    {
      return TryCastHijackRay(out hit);
    }

    public void RefreshBodyRenderers()
    {
      CacheBodyRenderers();
    }

    private bool IsMovementBlocked()
    {
      return _stateManager != null && _stateManager.IsTransitioning;
    }

    private void ReadInput()
    {
      SetMoveInput(GameInput.Move);

      if (GameInput.JumpPressedThisFrame)
      {
        RequestJump();
      }

      if (GameInput.LightningDashPressedThisFrame)
      {
        TriggerLightningDash();
      }
    }

    private void UpdateLightningDashTimer()
    {
      if (!_isLightningSprinting)
      {
        return;
      }

      _lightningTimer -= Time.deltaTime;
      if (_lightningTimer <= 0f)
      {
        EndLightningDash();
      }
    }

    private void UpdateLightningCooldownTimer()
    {
      if (_lightningCooldownTimer <= 0f)
      {
        return;
      }

      _lightningCooldownTimer -= Time.deltaTime;
    }

    private void EndLightningDash()
    {
      _isLightningSprinting = false;
      _lightningTimer = 0f;
      _lightningCooldownTimer = _lightningCooldown;
      _rigidbody.useGravity = _savedUseGravity;
      ApplyLightningMaterial(false);

      if (_lightningTrail != null)
      {
        _lightningTrail.positionCount = 0;
      }
    }

    private void TryHijackFromCameraCenter()
    {
      if (_stateManager == null || !GameInput.HijackPressedThisFrame)
      {
        return;
      }

      if (!TryCastHijackRay(out var hit))
      {
        return;
      }

      _stateManager.BeginHijackTransition(ResolveVehicleRoot(hit.collider.gameObject));
    }

    private static GameObject ResolveVehicleRoot(GameObject hitObject)
    {
      var controller = hitObject.GetComponentInParent<ArcadeVehicleController>();
      return controller != null ? controller.gameObject : hitObject;
    }

    private bool TryCastHijackRay(out RaycastHit hit)
    {
      hit = default;

      var camera = Camera.main;
      if (camera == null)
      {
        return false;
      }

      var ray = camera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
      return Physics.Raycast(
        ray,
        out hit,
        _hijackRayDistance,
        _hijackableMask,
        QueryTriggerInteraction.Ignore);
    }

    private void EnforceUprightOrientation()
    {
      var euler = _rigidbody.rotation.eulerAngles;
      var upright = Quaternion.Euler(0f, euler.y, 0f);
      _rigidbody.MoveRotation(upright);
    }

    private void UpdateGroundedState()
    {
      var checkPosition = GetGroundCheckPosition();
      _isGrounded = Physics.CheckSphere(
        checkPosition,
        _groundCheckRadius,
        _groundMask,
        QueryTriggerInteraction.Ignore);
    }

    private Vector3 GetGroundCheckPosition()
    {
      if (_capsule == null)
      {
        return transform.position + Vector3.up * _groundCheckOffset;
      }

      var halfHeight = _capsule.height * 0.5f - _capsule.radius;
      var worldCenter = transform.TransformPoint(_capsule.center);
      return worldCenter - Vector3.up * halfHeight + Vector3.up * _groundCheckOffset;
    }

    private void ApplyMovement()
    {
      if (_isLightningSprinting)
      {
        var dashSpeed = _moveSpeed * _lightningSpeedMultiplier;
        _rigidbody.linearVelocity = _lightningDirection * dashSpeed;
        return;
      }

      var currentVelocity = _rigidbody.linearVelocity;

      if (_moveInput.sqrMagnitude < 0.01f)
      {
        var horizontal = new Vector3(currentVelocity.x, 0f, currentVelocity.z);
        var stopped = Vector3.MoveTowards(
          horizontal,
          Vector3.zero,
          _groundDeceleration * Time.fixedDeltaTime);
        _rigidbody.linearVelocity = new Vector3(stopped.x, currentVelocity.y, stopped.z);
        return;
      }

      if (!TryGetMovementDirection(out var moveDirection))
      {
        return;
      }

      var speed = _isGrounded ? _moveSpeed : _moveSpeed * _airControlMultiplier;
      var targetVelocity = moveDirection * speed;
      var acceleration = _isGrounded ? _groundAcceleration : _airAcceleration;
      var currentHorizontal = new Vector3(currentVelocity.x, 0f, currentVelocity.z);
      var blendedHorizontal = Vector3.MoveTowards(
        currentHorizontal,
        targetVelocity,
        acceleration * Time.fixedDeltaTime);

      _rigidbody.linearVelocity = new Vector3(
        blendedHorizontal.x,
        currentVelocity.y,
        blendedHorizontal.z);

      var targetRotation = Quaternion.LookRotation(moveDirection, Vector3.up);
      var nextRotation = Quaternion.Slerp(
        _rigidbody.rotation,
        targetRotation,
        _rotationSpeed * Time.fixedDeltaTime);
      _rigidbody.MoveRotation(Quaternion.Euler(0f, nextRotation.eulerAngles.y, 0f));
    }

    private bool TryGetMovementDirection(out Vector3 moveDirection)
    {
      moveDirection = Vector3.zero;

      if (!TryGetCameraRelativeAxes(out var cameraForward, out var cameraRight))
      {
        return false;
      }

      moveDirection = cameraForward * _moveInput.y + cameraRight * _moveInput.x;
      if (moveDirection.sqrMagnitude < 0.0001f)
      {
        return false;
      }

      moveDirection.Normalize();
      return true;
    }

    private static bool TryGetCameraRelativeAxes(out Vector3 forward, out Vector3 right)
    {
      forward = Vector3.forward;
      right = Vector3.right;

      var camera = Camera.main;
      if (camera == null)
      {
        return false;
      }

      forward = Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up);
      right = Vector3.ProjectOnPlane(camera.transform.right, Vector3.up);

      if (forward.sqrMagnitude < 0.0001f || right.sqrMagnitude < 0.0001f)
      {
        return false;
      }

      forward.Normalize();
      right.Normalize();
      return true;
    }

    private void ApplyJump()
    {
      if (!_jumpRequested)
      {
        return;
      }

      _jumpRequested = false;

      if (!_isGrounded)
      {
        return;
      }

      var velocity = _rigidbody.linearVelocity;
      velocity.x = 0f;
      velocity.z = 0f;
      velocity.y = _jumpForce;
      _rigidbody.linearVelocity = velocity;
      _jumpPhaseUntil = Time.time + _jumpAnimHoldDuration;
    }

    private void CacheBodyRenderers()
    {
      if (_locomotionAnimator != null)
      {
        _bodyRenderers = _locomotionAnimator.GetBodyRenderers();
        if (_bodyRenderers != null && _bodyRenderers.Length > 0)
        {
          return;
        }
      }

      if (_proceduralAnimator != null)
      {
        _bodyRenderers = _proceduralAnimator.GetAllRenderers();
        if (_bodyRenderers != null && _bodyRenderers.Length > 0)
        {
          return;
        }
      }

      _bodyRenderers = GetComponentsInChildren<Renderer>(includeInactive: true);
    }

    private void EnsureLightningTrail()
    {
      var existing = transform.Find("LightningTrail");
      if (existing != null)
      {
        _lightningTrail = existing.GetComponent<LineRenderer>();
        if (_lightningTrail != null)
        {
          return;
        }
      }

      var trailObject = new GameObject("LightningTrail");
      trailObject.transform.SetParent(transform, false);

      _lightningTrail = trailObject.AddComponent<LineRenderer>();
      _lightningTrail.useWorldSpace = true;
      _lightningTrail.positionCount = 0;
      _lightningTrail.startWidth = _trailWidth;
      _lightningTrail.endWidth = _trailWidth * 0.15f;
      _lightningTrail.numCapVertices = 4;
      _lightningTrail.numCornerVertices = 2;
      _lightningTrail.material = new Material(Shader.Find("Sprites/Default"));
      _lightningTrail.startColor = new Color(1f, 0.95f, 0.35f, 0.95f);
      _lightningTrail.endColor = new Color(0.2f, 0.85f, 1f, 0f);
      _lightningTrail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
      _lightningTrail.receiveShadows = false;
    }

    private void ResetLightningTrail()
    {
      if (_lightningTrail == null)
      {
        return;
      }

      _lightningTrail.positionCount = 1;
      _lightningTrail.SetPosition(0, transform.position + Vector3.up * 1.1f);
    }

    private void UpdateLightningVisuals()
    {
      if (!_isLightningSprinting || _lightningTrail == null)
      {
        return;
      }

      var trailPoint = transform.position + Vector3.up * 1.1f;
      var count = _lightningTrail.positionCount;
      if (count >= _trailPointCount)
      {
        for (var i = 0; i < count - 1; i++)
        {
          _lightningTrail.SetPosition(i, _lightningTrail.GetPosition(i + 1));
        }

        _lightningTrail.SetPosition(count - 1, trailPoint);
      }
      else
      {
        _lightningTrail.positionCount = count + 1;
        _lightningTrail.SetPosition(count, trailPoint);
      }
    }

    private void ApplyLightningMaterial(bool isLightning)
    {
      if (_bodyRenderers == null || _bodyRenderers.Length == 0)
      {
        CacheBodyRenderers();
      }

      if (_bodyRenderers == null)
      {
        return;
      }

      foreach (var renderer in _bodyRenderers)
      {
        if (renderer == null)
        {
          continue;
        }

        if (!isLightning)
        {
          renderer.SetPropertyBlock(null);
          continue;
        }

        renderer.GetPropertyBlock(_materialPropertyBlock);
        _materialPropertyBlock.SetColor("_BaseColor", LightningBodyColor);
        _materialPropertyBlock.SetColor("_Color", LightningBodyColor);
        _materialPropertyBlock.SetColor("_EmissionColor", LightningEmissionColor);
        renderer.SetPropertyBlock(_materialPropertyBlock);
      }
    }
  }
}

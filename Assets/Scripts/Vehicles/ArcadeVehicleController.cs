using System.Collections;
using PeakVelocity3D.Core;
using UnityEngine;

namespace PeakVelocity3D.Vehicles
{
  /// <summary>
  /// Arcade vehicle physics with overdrive infusion, drift steering, and explosive eject payload.
  /// </summary>
  [RequireComponent(typeof(Rigidbody))]
  public class ArcadeVehicleController : MonoBehaviour
  {
    [Header("Engine")]
    [SerializeField] private float _acceleration = 58f;
    [SerializeField] private float _brakeForce = 82f;
    [SerializeField] private float _maxForwardSpeed = 34f;
    [SerializeField] private float _maxReverseSpeed = 14f;

    [Header("Overdrive Infusion")]
    [SerializeField] private float _overdriveSpeedMultiplier = 2f;
    [SerializeField] private float _overdriveSteerMultiplier = 1.55f;
    [SerializeField] private float _overdriveGripMultiplier = 1.4f;
    [SerializeField] private float _overdriveAccelerationMultiplier = 1.35f;
    [SerializeField] private Color _overdriveEmissionColor = new Color(1.6f, 1.35f, 0.35f, 1f);
    [SerializeField] private Color _explosionEmissionColor = new Color(2.2f, 0.65f, 0.15f, 1f);

    [Header("Steering")]
    [SerializeField] private float _turnTorque = 58f;
    [SerializeField] private float _stationaryTurnTorque = 34f;
    [SerializeField] private float _steerGripForce = 108f;
    [SerializeField] private float _minSteerSpeed = 0.25f;
    [SerializeField] private float _airSteerMultiplier = 0.3f;
    [SerializeField] private AnimationCurve _steerBySpeed = AnimationCurve.EaseInOut(0f, 1f, 1f, 0.38f);

    [Header("Stability")]
    [SerializeField] private float _downforce = 38f;
    [SerializeField] private float _dragDamping = 2.2f;
    [SerializeField] private float _groundStickDistance = 1.4f;
    [SerializeField] private LayerMask _groundMask = ~0;

    [Header("Explosion Payload")]
    [SerializeField] private float _explosionFlashDuration = 1.2f;
    [SerializeField] private float _explosionLateralChaos = 12f;

    private Rigidbody _rigidbody;
    private PlayerStateManager _stateManager;
    private Renderer[] _bodyRenderers;
    private MaterialPropertyBlock _materialPropertyBlock;
    private float _throttleInput;
    private float _steerInput;
    private bool _isGrounded;
    private bool _isOverdriveActive;
    private bool _isExploding;
    private Coroutine _explosionRoutine;

    public float CurrentSpeed => Vector3.Dot(_rigidbody.linearVelocity, transform.forward);
    public float SteerInput => _steerInput;
    public bool IsOverdriveActive => _isOverdriveActive;

    private float EffectiveMaxForwardSpeed =>
      _maxForwardSpeed * (_isOverdriveActive ? _overdriveSpeedMultiplier : 1f);

    private float EffectiveAcceleration =>
      _acceleration * (_isOverdriveActive ? _overdriveAccelerationMultiplier : 1f);

    private float EffectiveTurnTorque =>
      _turnTorque * (_isOverdriveActive ? _overdriveSteerMultiplier : 1f);

    private float EffectiveSteerGrip =>
      _steerGripForce * (_isOverdriveActive ? _overdriveGripMultiplier : 1f);

    private void Awake()
    {
      _rigidbody = GetComponent<Rigidbody>();
      _materialPropertyBlock = new MaterialPropertyBlock();
      EnsureStateManager();

      _rigidbody.centerOfMass = new Vector3(0f, -0.45f, 0f);
      _rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
      _rigidbody.angularDamping = 0.9f;
      _rigidbody.linearDamping = 0f;

      CacheBodyRenderers();
    }

    private void Update()
    {
      if (!isActiveAndEnabled)
      {
        return;
      }

      EnsureStateManager();
      ReadInput();

      if (_stateManager != null && GameInput.EjectPressedThisFrame)
      {
        _stateManager.EjectPlayer();
      }
    }

    private void FixedUpdate()
    {
      if (!isActiveAndEnabled)
      {
        return;
      }

      UpdateGroundedState();
      ApplyEngineForce();
      ApplySteering();
      ApplyDownforce();
      ApplyDrag();
    }

    public void SetDriveInput(float throttle, float steer)
    {
      _throttleInput = Mathf.Clamp(throttle, -1f, 1f);
      _steerInput = Mathf.Clamp(steer, -1f, 1f);
    }

    public void ActivateOverdrive()
    {
      _isOverdriveActive = true;
      ApplySuperchargeVisuals(true, _overdriveEmissionColor);

      var forwardBoost = transform.forward * EffectiveMaxForwardSpeed * 0.35f;
      var velocity = _rigidbody.linearVelocity;
      _rigidbody.linearVelocity = new Vector3(
        velocity.x + forwardBoost.x,
        velocity.y,
        velocity.z + forwardBoost.z);
    }

    public void DeactivateOverdrive()
    {
      _isOverdriveActive = false;
      if (!_isExploding)
      {
        ApplySuperchargeVisuals(false, Color.black);
      }
    }

    public void TriggerExplosion()
    {
      if (_explosionRoutine != null)
      {
        StopCoroutine(_explosionRoutine);
      }

      _isExploding = true;
      ApplySuperchargeVisuals(true, _explosionEmissionColor);
      _rigidbody.AddTorque(Random.insideUnitSphere * _explosionLateralChaos, ForceMode.VelocityChange);
      _explosionRoutine = StartCoroutine(ExplosionVisualRoutine());
    }

    private IEnumerator ExplosionVisualRoutine()
    {
      yield return new WaitForSeconds(_explosionFlashDuration);
      _isExploding = false;
      ApplySuperchargeVisuals(false, Color.black);
      _explosionRoutine = null;
    }

    private void ReadInput()
    {
      var move = GameInput.Move;
      SetDriveInput(move.y, move.x);
    }

    private void EnsureStateManager()
    {
      if (_stateManager != null)
      {
        return;
      }

      _stateManager = GetComponentInChildren<PlayerStateManager>(includeInactive: true);
      if (_stateManager == null)
      {
        _stateManager = FindAnyObjectByType<PlayerStateManager>();
      }
    }

    private void CacheBodyRenderers()
    {
      _bodyRenderers = GetComponentsInChildren<Renderer>(includeInactive: true);
    }

    private void UpdateGroundedState()
    {
      _isGrounded = Physics.Raycast(
        transform.position + Vector3.up * 0.25f,
        Vector3.down,
        _groundStickDistance,
        _groundMask,
        QueryTriggerInteraction.Ignore);
    }

    private void ApplyEngineForce()
    {
      if (!_isGrounded)
      {
        return;
      }

      var forwardSpeed = CurrentSpeed;
      var forceDirection = transform.forward;
      var maxForward = EffectiveMaxForwardSpeed;

      if (_throttleInput > 0f)
      {
        if (forwardSpeed < maxForward)
        {
          _rigidbody.AddForce(
            forceDirection * (EffectiveAcceleration * _throttleInput),
            ForceMode.Acceleration);
        }
        else if (_isOverdriveActive)
        {
          var targetVelocity = forceDirection * maxForward;
          var planar = Vector3.ProjectOnPlane(_rigidbody.linearVelocity, Vector3.up);
          var blended = Vector3.Lerp(planar, targetVelocity, 0.35f);
          _rigidbody.linearVelocity = new Vector3(blended.x, _rigidbody.linearVelocity.y, blended.z);
        }
      }
      else if (_throttleInput < 0f)
      {
        if (forwardSpeed > 0.5f)
        {
          _rigidbody.AddForce(-forceDirection * _brakeForce, ForceMode.Acceleration);
        }
        else if (forwardSpeed > -_maxReverseSpeed)
        {
          _rigidbody.AddForce(
            forceDirection * (EffectiveAcceleration * _throttleInput),
            ForceMode.Acceleration);
        }
      }
    }

    private void ApplySteering()
    {
      if (Mathf.Abs(_steerInput) < 0.01f)
      {
        return;
      }

      var absSpeed = Mathf.Abs(CurrentSpeed);
      var speedRatio = Mathf.Clamp01(absSpeed / EffectiveMaxForwardSpeed);
      var steerMultiplier = _steerBySpeed.Evaluate(speedRatio);
      var groundedMultiplier = _isGrounded ? 1f : _airSteerMultiplier;

      if (absSpeed >= _minSteerSpeed)
      {
        var steerDirection = CurrentSpeed >= 0f ? 1f : -1f;
        var yawTorque = Vector3.up * (
          EffectiveTurnTorque * _steerInput * steerDirection * steerMultiplier * groundedMultiplier);
        _rigidbody.AddTorque(yawTorque, ForceMode.Acceleration);

        var grip = EffectiveSteerGrip * _steerInput * steerDirection * steerMultiplier * groundedMultiplier;
        _rigidbody.AddForce(transform.right * grip, ForceMode.Acceleration);
      }
      else if (_isGrounded && Mathf.Abs(_throttleInput) > 0.05f)
      {
        var pivotTorque = Vector3.up * (_stationaryTurnTorque * _steerInput * _throttleInput);
        _rigidbody.AddTorque(pivotTorque, ForceMode.Acceleration);
      }
      else if (_isGrounded)
      {
        var idlePivotTorque = Vector3.up * (_stationaryTurnTorque * 0.65f * _steerInput);
        _rigidbody.AddTorque(idlePivotTorque, ForceMode.Acceleration);
      }
    }

    private void ApplyDownforce()
    {
      if (!_isGrounded)
      {
        return;
      }

      var speedFactor = Mathf.Clamp01(Mathf.Abs(CurrentSpeed) / EffectiveMaxForwardSpeed);
      _rigidbody.AddForce(-transform.up * (_downforce * speedFactor), ForceMode.Acceleration);
    }

    private void ApplyDrag()
    {
      var lateralVelocity = transform.right * Vector3.Dot(_rigidbody.linearVelocity, transform.right);
      var drag = _isOverdriveActive ? _dragDamping * 0.75f : _dragDamping;
      _rigidbody.AddForce(-lateralVelocity * drag, ForceMode.Acceleration);
    }

    private void ApplySuperchargeVisuals(bool enabled, Color emissionColor)
    {
      if (_bodyRenderers == null || _bodyRenderers.Length == 0)
      {
        CacheBodyRenderers();
      }

      foreach (var renderer in _bodyRenderers)
      {
        if (renderer == null)
        {
          continue;
        }

        renderer.GetPropertyBlock(_materialPropertyBlock);
        _materialPropertyBlock.SetColor("_EmissionColor", enabled ? emissionColor : Color.black);
        renderer.SetPropertyBlock(_materialPropertyBlock);
      }
    }
  }
}

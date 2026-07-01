using PeakVelocity3D.Core;
using UnityEngine;

namespace PeakVelocity3D.Player
{
  /// <summary>
  /// Orbit follow camera with persistent drag look and slow realignment behind movement.
  /// </summary>
  public class MobileCameraFollow : MonoBehaviour
  {
    [Header("Target")]
    [SerializeField] private Transform _target;

    [Header("Orbit")]
    [SerializeField] private float _orbitDistance = 7.5f;
    [SerializeField] private float _orbitHeight = 4.2f;
    [SerializeField] private float _defaultPitch = 18f;
    [SerializeField] private float _minPitch = 8f;
    [SerializeField] private float _maxPitch = 52f;

    [Header("Drag Look")]
    [SerializeField] private float _dragYawSensitivity = 0.22f;
    [SerializeField] private float _dragPitchSensitivity = 0.18f;

    [Header("Movement Realignment")]
    [SerializeField] private float _movementHeadingMinSpeed = 0.75f;
    [SerializeField] private float _realignSmoothTime = 2.5f;
    [SerializeField] private float _forwardDotThreshold = 0.25f;

    [Header("Smoothing")]
    [SerializeField] private float _positionSmoothSpeed = 0.2f;
    [SerializeField] private float _rotationSmoothSpeed = 0.2f;
    [SerializeField] private float _lookAtHeight = 1.35f;

    private Transform _cachedTransform;
    private float _orbitYaw;
    private float _orbitPitch;
    private float _realignYawVelocity;
    private bool _initializedOrbit;

    public Transform Target => _target;
    public float OrbitYaw => _orbitYaw;

    private Transform CachedTransform
    {
      get
      {
        if (_cachedTransform == null)
        {
          _cachedTransform = transform;
        }

        return _cachedTransform;
      }
    }

    private void Awake()
    {
      _cachedTransform = transform;
      _orbitPitch = _defaultPitch;
    }

    public void SetTarget(Transform newTarget, bool snap = false)
    {
      _target = newTarget;
      _initializedOrbit = false;
      _realignYawVelocity = 0f;

      if (snap && _target != null)
      {
        SnapToTarget();
      }
    }

    public void SnapToTarget()
    {
      if (_target == null)
      {
        return;
      }

      InitializeOrbitFromTarget();
      var cameraTransform = CachedTransform;
      cameraTransform.position = ComputeOrbitPosition();
      cameraTransform.rotation = ComputeLookRotation(cameraTransform.position);
    }

    private void Update()
    {
      if (_target == null)
      {
        return;
      }

      if (!_initializedOrbit)
      {
        InitializeOrbitFromTarget();
      }

      var dragDelta = GameInput.CameraOrbitDelta;
      var isDragging = dragDelta.sqrMagnitude > 0.01f;

      if (isDragging)
      {
        _realignYawVelocity = 0f;
        _orbitYaw += dragDelta.x * _dragYawSensitivity;
        _orbitPitch = Mathf.Clamp(
          _orbitPitch - dragDelta.y * _dragPitchSensitivity,
          _minPitch,
          _maxPitch);
        return;
      }

      if (TryGetForwardMovementHeading(out var headingYaw))
      {
        _orbitYaw = Mathf.SmoothDampAngle(
          _orbitYaw,
          headingYaw,
          ref _realignYawVelocity,
          _realignSmoothTime);
      }
      else
      {
        _realignYawVelocity = 0f;
      }
    }

    private void LateUpdate()
    {
      if (_target == null)
      {
        return;
      }

      var cameraTransform = CachedTransform;
      var desiredPosition = ComputeOrbitPosition();
      var desiredRotation = ComputeLookRotation(cameraTransform.position);

      cameraTransform.position = Vector3.Lerp(
        cameraTransform.position,
        desiredPosition,
        _positionSmoothSpeed);

      cameraTransform.rotation = Quaternion.Slerp(
        cameraTransform.rotation,
        desiredRotation,
        _rotationSmoothSpeed);
    }

    private void InitializeOrbitFromTarget()
    {
      if (_target == null)
      {
        return;
      }

      var flatForward = Vector3.ProjectOnPlane(_target.forward, Vector3.up);
      if (flatForward.sqrMagnitude < 0.0001f)
      {
        flatForward = Vector3.forward;
      }

      _orbitYaw = Mathf.Atan2(flatForward.x, flatForward.z) * Mathf.Rad2Deg;
      _orbitPitch = _defaultPitch;
      _initializedOrbit = true;
    }

    private bool TryGetForwardMovementHeading(out float headingYaw)
    {
      headingYaw = _orbitYaw;

      if (_target == null)
      {
        return false;
      }

      var rigidbody = _target.GetComponentInParent<Rigidbody>();
      if (rigidbody == null)
      {
        return false;
      }

      var planarVelocity = Vector3.ProjectOnPlane(rigidbody.linearVelocity, Vector3.up);
      if (planarVelocity.sqrMagnitude < _movementHeadingMinSpeed * _movementHeadingMinSpeed)
      {
        return false;
      }

      var flatForward = Vector3.ProjectOnPlane(_target.forward, Vector3.up);
      if (flatForward.sqrMagnitude < 0.0001f)
      {
        return false;
      }

      flatForward.Normalize();
      var velocityDirection = planarVelocity.normalized;
      var forwardDot = Vector3.Dot(flatForward, velocityDirection);
      if (forwardDot < _forwardDotThreshold)
      {
        return false;
      }

      headingYaw = Mathf.Atan2(planarVelocity.x, planarVelocity.z) * Mathf.Rad2Deg;
      return true;
    }

    private Vector3 ComputeOrbitPosition()
    {
      var orbitRotation = Quaternion.Euler(_orbitPitch, _orbitYaw, 0f);
      var offset = orbitRotation * new Vector3(0f, 0f, -_orbitDistance);
      offset.y += _orbitHeight;
      return _target.position + offset;
    }

    private Quaternion ComputeLookRotation(Vector3 cameraPosition)
    {
      var lookAtPoint = _target.position + Vector3.up * _lookAtHeight;
      var lookDirection = lookAtPoint - cameraPosition;

      if (lookDirection.sqrMagnitude < 0.0001f)
      {
        return Quaternion.Euler(_orbitPitch, _orbitYaw, 0f);
      }

      return Quaternion.LookRotation(lookDirection.normalized, Vector3.up);
    }
  }
}

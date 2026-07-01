using System.Collections;
using PeakVelocity3D.Player;
using PeakVelocity3D.Vehicles;
using UnityEngine;

namespace PeakVelocity3D.Core
{
  /// <summary>
  /// Gameplay mode authority: on-foot, aerial hijack transitions, overdrive driving, and kinetic eject.
  /// </summary>
  public class PlayerStateManager : MonoBehaviour
  {
    [SerializeField] private GameplayState _currentState = GameplayState.OnFoot;
    [SerializeField] private Transform _playerRoot;
    [SerializeField] private MonoBehaviour _onFootController;

    [Header("Hijack Transition")]
    [SerializeField] private float _hijackLerpDuration = 0.2f;
    [SerializeField] private float _hijackRoofHeight = 1.15f;

    [Header("Kinetic Eject")]
    [SerializeField] private float _playerEjectForwardForce = 28f;
    [SerializeField] private float _playerEjectUpForce = 16f;
    [SerializeField] private float _vehicleEjectForwardForce = 42f;
    [SerializeField] private float _vehicleEjectUpForce = 4f;

    private GameObject _activeVehicle;
    private ArcadeVehicleController _activeVehicleController;
    private MobileCameraFollow _cameraFollow;
    private Rigidbody _playerRigidbody;
    private Coroutine _hijackRoutine;
    private bool _isTransitioning;

    public GameplayState CurrentState => _currentState;
    public GameObject ActiveVehicle => _activeVehicle;
    public bool IsTransitioning => _isTransitioning;

    public event System.Action<GameplayState> OnStateChanged;

    private void Awake()
    {
      if (_playerRoot == null)
      {
        _playerRoot = transform;
      }

      _playerRigidbody = _playerRoot.GetComponent<Rigidbody>();
      CacheCameraFollow();
      DisableAllVehicleControllers();
      ApplyControllerState();
    }

    public void BeginHijackTransition(GameObject vehicle)
    {
      if (vehicle == null || _currentState == GameplayState.Driving || _isTransitioning)
      {
        return;
      }

      if (_hijackRoutine != null)
      {
        StopCoroutine(_hijackRoutine);
      }

      _hijackRoutine = StartCoroutine(HijackTransitionRoutine(vehicle));
    }

    public void EjectPlayer()
    {
      if (_currentState != GameplayState.Driving || _isTransitioning)
      {
        return;
      }

      ExecuteKineticEject();
    }

    private IEnumerator HijackTransitionRoutine(GameObject vehicle)
    {
      _isTransitioning = true;

      var vehicleController = vehicle.GetComponent<ArcadeVehicleController>();
      var startPosition = _playerRoot.position;
      var targetPosition = vehicle.transform.position + Vector3.up * _hijackRoofHeight;
      var elapsed = 0f;

      if (_playerRigidbody != null)
      {
        _playerRigidbody.linearVelocity = Vector3.zero;
        _playerRigidbody.angularVelocity = Vector3.zero;
        _playerRigidbody.useGravity = false;
      }

      if (_onFootController != null)
      {
        _onFootController.enabled = false;
      }

      while (elapsed < _hijackLerpDuration)
      {
        elapsed += Time.deltaTime;
        var t = Mathf.SmoothStep(0f, 1f, elapsed / _hijackLerpDuration);
        _playerRoot.position = Vector3.Lerp(startPosition, targetPosition, t);

        if (_playerRigidbody != null)
        {
          _playerRigidbody.angularVelocity = Vector3.zero;
        }

        yield return null;
      }

      _playerRoot.position = targetPosition;

      if (_playerRigidbody != null)
      {
        _playerRigidbody.useGravity = true;
      }

      CompleteVehicleEntry(vehicle, vehicleController);
      _isTransitioning = false;
      _hijackRoutine = null;
    }

    private void CompleteVehicleEntry(GameObject vehicle, ArcadeVehicleController vehicleController)
    {
      DisableAllVehicleControllers();

      _activeVehicle = vehicle;
      _activeVehicleController = vehicleController;
      SetState(GameplayState.Driving);

      SetPlayerVisualsVisible(false);

      _playerRoot.SetParent(vehicle.transform, worldPositionStays: false);
      _playerRoot.localPosition = Vector3.zero;
      _playerRoot.localRotation = Quaternion.identity;

      if (_activeVehicleController != null)
      {
        _activeVehicleController.enabled = true;
        _activeVehicleController.ActivateOverdrive();
      }

      UpdateCameraTarget(vehicle.transform);
    }

    private void ExecuteKineticEject()
    {
      var vehicle = _activeVehicle;
      var vehicleController = _activeVehicleController;
      var vehicleTransform = vehicle != null ? vehicle.transform : null;
      var ejectForward = vehicleTransform != null ? vehicleTransform.forward : _playerRoot.forward;

      if (vehicleController != null)
      {
        vehicleController.DeactivateOverdrive();
        vehicleController.enabled = false;
      }

      _playerRoot.SetParent(null, worldPositionStays: true);
      SetPlayerVisualsVisible(true);

      if (_playerRigidbody != null)
      {
        _playerRigidbody.linearVelocity = Vector3.zero;
        _playerRigidbody.angularVelocity = Vector3.zero;
        _playerRigidbody.useGravity = true;

        var launchVelocity = ejectForward * _playerEjectForwardForce + Vector3.up * _playerEjectUpForce;
        _playerRigidbody.linearVelocity = launchVelocity;
      }

      if (vehicle != null)
      {
        var vehicleRigidbody = vehicle.GetComponent<Rigidbody>();
        if (vehicleRigidbody != null)
        {
          vehicleRigidbody.AddForce(
            ejectForward * _vehicleEjectForwardForce + Vector3.up * _vehicleEjectUpForce,
            ForceMode.VelocityChange);
        }

        vehicleController?.TriggerExplosion();
      }

      _activeVehicle = null;
      _activeVehicleController = null;

      SetState(GameplayState.Ejected);
      SetState(GameplayState.OnFoot);
      UpdateCameraTarget(_playerRoot);

      var superfoot = _onFootController as SuperfootController;
      superfoot?.RefreshBodyRenderers();
    }

    private void SetState(GameplayState newState)
    {
      if (_currentState == newState)
      {
        return;
      }

      _currentState = newState;
      ApplyControllerState();
      OnStateChanged?.Invoke(_currentState);
    }

    private void ApplyControllerState()
    {
      var onFootEnabled = _currentState == GameplayState.OnFoot || _currentState == GameplayState.Ejected;

      if (_onFootController != null && !_isTransitioning)
      {
        _onFootController.enabled = onFootEnabled;
      }

      if (onFootEnabled)
      {
        DisableAllVehicleControllers();
      }
      else if (_activeVehicleController != null)
      {
        _activeVehicleController.enabled = true;
      }
    }

    private static void DisableAllVehicleControllers()
    {
      var controllers = FindObjectsByType<ArcadeVehicleController>();
      foreach (var controller in controllers)
      {
        if (controller != null)
        {
          controller.enabled = false;
        }
      }
    }

    private void CacheCameraFollow()
    {
      var mainCamera = Camera.main;
      if (mainCamera == null)
      {
        return;
      }

      _cameraFollow = mainCamera.GetComponent<MobileCameraFollow>();
    }

    private void UpdateCameraTarget(Transform target)
    {
      if (_cameraFollow == null)
      {
        CacheCameraFollow();
      }

      if (_cameraFollow == null || target == null)
      {
        return;
      }

      _cameraFollow.SetTarget(target);
    }

    private void SetPlayerVisualsVisible(bool visible)
    {
      if (_playerRoot == null)
      {
        return;
      }

      var locomotion = _playerRoot.GetComponent<PlayerLocomotionAnimator>();
      if (locomotion != null)
      {
        locomotion.SetVisualsVisible(visible);
        return;
      }

      var animator = _playerRoot.GetComponent<ProceduralAnimator>();
      if (animator != null)
      {
        animator.SetVisualsVisible(visible);
        return;
      }

      var renderers = _playerRoot.GetComponentsInChildren<Renderer>(includeInactive: true);
      foreach (var renderer in renderers)
      {
        if (renderer != null)
        {
          renderer.enabled = visible;
        }
      }
    }
  }
}

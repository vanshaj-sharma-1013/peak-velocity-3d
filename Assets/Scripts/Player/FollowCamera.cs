using UnityEngine;

namespace PeakVelocity3D.Player
{
  /// <summary>
  /// Third-person camera that follows the player on foot and while driving.
  /// </summary>
  public class FollowCamera : MonoBehaviour
  {
    [SerializeField] private Transform _target;
    [SerializeField] private Vector3 _offset = new Vector3(0f, 4.5f, -9f);
    [SerializeField] private float _followSmoothing = 8f;
    [SerializeField] private float _lookHeight = 1.4f;
    [SerializeField] private float _minPitch = 10f;

    public Transform Target
    {
      get => _target;
      set => _target = value;
    }

    private void LateUpdate()
    {
      if (_target == null)
      {
        return;
      }

      var yaw = _target.eulerAngles.y;
      var rotation = Quaternion.Euler(_minPitch, yaw, 0f);
      var desiredPosition = _target.position + rotation * _offset;
      transform.position = Vector3.Lerp(
        transform.position,
        desiredPosition,
        _followSmoothing * Time.deltaTime);

      var lookTarget = _target.position + Vector3.up * _lookHeight;
      var lookDirection = lookTarget - transform.position;
      if (lookDirection.sqrMagnitude > 0.01f)
      {
        var targetRotation = Quaternion.LookRotation(lookDirection.normalized, Vector3.up);
        transform.rotation = Quaternion.Slerp(
          transform.rotation,
          targetRotation,
          _followSmoothing * Time.deltaTime);
      }
    }
  }
}

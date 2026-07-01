using UnityEngine;
using UnityEngine.InputSystem;

namespace PeakVelocity3D.Core
{
  /// <summary>
  /// Unified keyboard, mouse, and mobile touch input for Peak Velocity 3D.
  /// Mobile HUD overrides keyboard movement when a joystick touch is active.
  /// </summary>
  public static class GameInput
  {
    private static Vector2 _mobileMoveInput;
    private static bool _mobileMoveActive;
    private static Vector2 _cameraOrbitDelta;
    private static bool _mobileJumpRequested;
    private static bool _mobileHijackRequested;
    private static bool _mobileLightningDashRequested;
    private static bool _mobileEjectRequested;

    public static Vector2 Move
    {
      get
      {
        if (_mobileMoveActive)
        {
          return _mobileMoveInput;
        }

        return ReadKeyboardMove();
      }
    }

    /// <summary>Per-frame mouse / touch delta used to orbit the follow camera.</summary>
    private static bool _suppressMouseCamera;

    public static Vector2 CameraOrbitDelta
    {
      get
      {
        if (_cameraOrbitDelta.sqrMagnitude > 0.0001f)
        {
          return _cameraOrbitDelta;
        }

        if (_suppressMouseCamera)
        {
          return Vector2.zero;
        }

        var mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.isPressed)
        {
          return mouse.delta.ReadValue();
        }

        return Vector2.zero;
      }
    }

    public static bool IsCameraDragging => CameraOrbitDelta.sqrMagnitude > 0.01f;

    public static bool JumpPressedThisFrame =>
      Consume(ref _mobileJumpRequested) ||
      (Keyboard.current?.spaceKey.wasPressedThisFrame ?? false);

    public static bool LightningDashPressedThisFrame =>
      Consume(ref _mobileLightningDashRequested) ||
      (Keyboard.current?.leftShiftKey.wasPressedThisFrame ?? false);

    public static bool HijackPressedThisFrame =>
      Consume(ref _mobileHijackRequested) ||
      (Keyboard.current?.eKey.wasPressedThisFrame ?? false);

    public static bool EjectPressedThisFrame =>
      Consume(ref _mobileEjectRequested) ||
      (Keyboard.current?.qKey.wasPressedThisFrame ?? false);

    /// <summary>Resets per-frame camera delta. Called at the start of the HUD update.</summary>
    public static void BeginFrame()
    {
      _cameraOrbitDelta = Vector2.zero;
    }

    public static void SetMobileMove(Vector2 input, bool isActive)
    {
      _mobileMoveInput = Vector2.ClampMagnitude(input, 1f);
      _mobileMoveActive = isActive;
    }

    public static void SetSuppressMouseCamera(bool suppress)
    {
      _suppressMouseCamera = suppress;
    }

    public static void AddCameraOrbitDelta(Vector2 delta)
    {
      _cameraOrbitDelta += delta;
    }

    public static void RequestMobileJump()
    {
      _mobileJumpRequested = true;
    }

    public static void RequestMobileHijack()
    {
      _mobileHijackRequested = true;
    }

    public static void RequestMobileLightningDash()
    {
      _mobileLightningDashRequested = true;
    }

    public static void RequestMobileEject()
    {
      _mobileEjectRequested = true;
    }

    private static bool Consume(ref bool flag)
    {
      if (!flag)
      {
        return false;
      }

      flag = false;
      return true;
    }

    private static Vector2 ReadKeyboardMove()
    {
      var keyboard = Keyboard.current;
      if (keyboard == null)
      {
        return Vector2.zero;
      }

      var x = 0f;
      var y = 0f;

      if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
      {
        x -= 1f;
      }

      if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
      {
        x += 1f;
      }

      if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed)
      {
        y -= 1f;
      }

      if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)
      {
        y += 1f;
      }

      return new Vector2(x, y);
    }
  }
}

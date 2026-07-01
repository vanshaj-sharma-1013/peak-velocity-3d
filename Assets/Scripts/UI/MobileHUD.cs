using PeakVelocity3D.Core;
using PeakVelocity3D.Player;
using PeakVelocity3D.Vehicles;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.InputSystem.UI;
using InputSystemTouch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using InputTouchPhase = UnityEngine.InputSystem.TouchPhase;
using UnityEngine.UI;

namespace PeakVelocity3D.UI
{
  /// <summary>
  /// Programmatic mobile touch HUD: virtual joystick, action buttons, and camera drag routing.
  /// </summary>
  [DefaultExecutionOrder(-200)]
  public class MobileHUD : MonoBehaviour
  {
    private const float JoystickRadius = 110f;
    private const float JoystickDeadZone = 0.12f;
    private const float ButtonSize = 108f;
    private const float ButtonSpacing = 16f;
    private const float EdgeMargin = 28f;

    private static readonly Color JoystickBaseColor = new Color(0.08f, 0.14f, 0.2f, 0.72f);
    private static readonly Color JoystickHandleColor = new Color(0.1f, 0.88f, 1f, 0.92f);
    private static readonly Color JumpButtonColor = new Color(0.18f, 0.72f, 0.42f, 0.9f);
    private static readonly Color HijackButtonColor = new Color(0.92f, 0.42f, 0.18f, 0.9f);
    private static readonly Color DashButtonColor = new Color(0.12f, 0.62f, 1f, 0.92f);
    private static readonly Color EjectButtonColor = new Color(0.95f, 0.22f, 0.18f, 0.92f);

    private Canvas _canvas;
    private RectTransform _joystickBaseRect;
    private RectTransform _joystickTouchZoneRect;
    private RectTransform _joystickHandleRect;
    private RectTransform _ejectButtonRect;
    private RectTransform _dashButtonRect;
    private Image _dashButtonImage;
    private Button _dashButton;
    private RectTransform _actionButtonColumn;
    private PlayerStateManager _stateManager;
    private SuperfootController _superfootController;
    private Font _font;
    private int _joystickPointerId = -1;
    private int _cameraPointerId = -1;
    private bool _mouseJoystickActive;
    private Vector2 _joystickCenterScreen;
    private Vector2 _lastCameraDragPosition;
    private bool _hudBuilt;

    private void Awake()
    {
      EnhancedTouchSupport.Enable();
#if UNITY_EDITOR
      TouchSimulation.Enable();
#endif
      BuildHudIfNeeded();
      CacheStateManager();
    }

    private void OnEnable()
    {
      CacheStateManager();
      if (_stateManager != null)
      {
        _stateManager.OnStateChanged += HandleStateChanged;
        HandleStateChanged(_stateManager.CurrentState);
      }
    }

    private void OnDisable()
    {
      if (_stateManager != null)
      {
        _stateManager.OnStateChanged -= HandleStateChanged;
      }

      GameInput.SetMobileMove(Vector2.zero, false);
    }

    private void Update()
    {
      GameInput.BeginFrame();
      ProcessPointerInput();
    }

    private void LateUpdate()
    {
      UpdateDashButtonCooldownVisual();
    }

    private void CacheStateManager()
    {
      if (_stateManager == null)
      {
        _stateManager = FindAnyObjectByType<PlayerStateManager>();
      }

      if (_superfootController == null)
      {
        _superfootController = FindAnyObjectByType<SuperfootController>();
      }
    }

    private void UpdateDashButtonCooldownVisual()
    {
      if (_dashButtonImage == null || _dashButton == null)
      {
        return;
      }

      if (_superfootController == null)
      {
        _superfootController = FindAnyObjectByType<SuperfootController>();
      }

      if (_superfootController == null)
      {
        return;
      }

      var onCooldown = !_superfootController.CanUseLightningDash;
      _dashButton.interactable = !onCooldown;

      var cooldownRatio = _superfootController.LightningCooldownDuration <= 0f
        ? 0f
        : _superfootController.LightningCooldownRemaining / _superfootController.LightningCooldownDuration;

      var alpha = onCooldown ? Mathf.Lerp(0.35f, 0.55f, cooldownRatio) : 0.92f;
      var tint = DashButtonColor;
      tint.a = alpha;
      _dashButtonImage.color = tint;
    }

    private void HandleStateChanged(GameplayState state)
    {
      if (_ejectButtonRect != null)
      {
        _ejectButtonRect.gameObject.SetActive(state == GameplayState.Driving);
      }
    }

    private void BuildHudIfNeeded()
    {
      if (_hudBuilt)
      {
        return;
      }

      _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
      EnsureEventSystem();

      var canvasObject = new GameObject("PV3D_MobileHUD_Canvas", typeof(RectTransform));
      canvasObject.transform.SetParent(transform, false);

      _canvas = canvasObject.AddComponent<Canvas>();
      _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
      _canvas.sortingOrder = 100;

      var scaler = canvasObject.AddComponent<CanvasScaler>();
      scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
      scaler.referenceResolution = new Vector2(1920f, 1080f);
      scaler.matchWidthOrHeight = 0.5f;

      canvasObject.AddComponent<GraphicRaycaster>();

      BuildJoystick(canvasObject.transform);
      BuildActionButtons(canvasObject.transform);

      _hudBuilt = true;
    }

    private static void EnsureEventSystem()
    {
      var eventSystem = FindAnyObjectByType<EventSystem>();
      if (eventSystem == null)
      {
        var eventSystemObject = new GameObject("EventSystem");
        eventSystemObject.AddComponent<EventSystem>();
        eventSystemObject.AddComponent<InputSystemUIInputModule>();
        DontDestroyOnLoad(eventSystemObject);
        return;
      }

      UpgradeLegacyInputModule(eventSystem.gameObject);
    }

    private static void UpgradeLegacyInputModule(GameObject eventSystemObject)
    {
      var legacyModule = eventSystemObject.GetComponent<StandaloneInputModule>();
      if (legacyModule != null)
      {
        legacyModule.enabled = false;
        Object.Destroy(legacyModule);
      }

      if (eventSystemObject.GetComponent<InputSystemUIInputModule>() == null)
      {
        eventSystemObject.AddComponent<InputSystemUIInputModule>();
      }
    }

    private void BuildJoystick(Transform parent)
    {
      var touchZone = CreateRect("JoystickTouchZone", parent);
      _joystickTouchZoneRect = touchZone;
      touchZone.anchorMin = Vector2.zero;
      touchZone.anchorMax = new Vector2(0.42f, 1f);
      touchZone.offsetMin = Vector2.zero;
      touchZone.offsetMax = Vector2.zero;

      var touchZoneImage = touchZone.gameObject.AddComponent<Image>();
      touchZoneImage.color = new Color(0f, 0f, 0f, 0f);
      touchZoneImage.raycastTarget = false;

      var joystickRoot = CreateRect("Joystick", parent);
      _joystickBaseRect = joystickRoot;
      joystickRoot.anchorMin = Vector2.zero;
      joystickRoot.anchorMax = Vector2.zero;
      joystickRoot.pivot = Vector2.zero;
      joystickRoot.anchoredPosition = new Vector2(EdgeMargin, EdgeMargin);
      joystickRoot.sizeDelta = new Vector2(JoystickRadius * 2f, JoystickRadius * 2f);

      var baseImage = joystickRoot.gameObject.AddComponent<Image>();
      baseImage.color = JoystickBaseColor;
      baseImage.raycastTarget = false;

      var handleObject = CreateRect("Handle", joystickRoot);
      _joystickHandleRect = handleObject;
      handleObject.anchorMin = new Vector2(0.5f, 0.5f);
      handleObject.anchorMax = new Vector2(0.5f, 0.5f);
      handleObject.pivot = new Vector2(0.5f, 0.5f);
      handleObject.sizeDelta = new Vector2(JoystickRadius * 0.55f, JoystickRadius * 0.55f);

      var handleImage = handleObject.gameObject.AddComponent<Image>();
      handleImage.color = JoystickHandleColor;
      handleImage.raycastTarget = false;
    }

    private void BuildActionButtons(Transform parent)
    {
      var buttonColumn = CreateRect("ActionButtons", parent);
      _actionButtonColumn = buttonColumn;
      buttonColumn.anchorMin = new Vector2(1f, 0f);
      buttonColumn.anchorMax = new Vector2(1f, 0f);
      buttonColumn.pivot = new Vector2(1f, 0f);
      buttonColumn.anchoredPosition = new Vector2(-EdgeMargin, EdgeMargin);
      buttonColumn.sizeDelta = new Vector2(ButtonSize, ButtonSize * 4f + ButtonSpacing * 3f);

      CreateActionButton(
        buttonColumn,
        "JumpButton",
        new Vector2(0f, (ButtonSize + ButtonSpacing) * 3f),
        JumpButtonColor,
        "▲",
        GameInput.RequestMobileJump);

      CreateActionButton(
        buttonColumn,
        "HijackButton",
        new Vector2(0f, (ButtonSize + ButtonSpacing) * 2f),
        HijackButtonColor,
        "◎",
        GameInput.RequestMobileHijack);

      _dashButtonRect = CreateActionButton(
        buttonColumn,
        "DashButton",
        new Vector2(0f, ButtonSize + ButtonSpacing),
        DashButtonColor,
        "⚡",
        GameInput.RequestMobileLightningDash);

      _dashButton = _dashButtonRect.GetComponent<Button>();
      _dashButtonImage = _dashButtonRect.GetComponent<Image>();

      _ejectButtonRect = CreateActionButton(
        buttonColumn,
        "EjectButton",
        Vector2.zero,
        EjectButtonColor,
        "⤴",
        GameInput.RequestMobileEject);
    }

    private RectTransform CreateActionButton(
      RectTransform parent,
      string name,
      Vector2 anchoredPosition,
      Color color,
      string icon,
      UnityEngine.Events.UnityAction onPressed)
    {
      var buttonRect = CreateRect(name, parent);
      buttonRect.anchorMin = new Vector2(0f, 0f);
      buttonRect.anchorMax = new Vector2(0f, 0f);
      buttonRect.pivot = new Vector2(0f, 0f);
      buttonRect.anchoredPosition = anchoredPosition;
      buttonRect.sizeDelta = new Vector2(ButtonSize, ButtonSize);

      var image = buttonRect.gameObject.AddComponent<Image>();
      image.color = color;

      var button = buttonRect.gameObject.AddComponent<Button>();
      button.targetGraphic = image;
      button.onClick.AddListener(onPressed);

      var trigger = buttonRect.gameObject.AddComponent<EventTrigger>();
      var downEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
      downEntry.callback.AddListener(_ =>
      {
        onPressed.Invoke();
        buttonRect.localScale = Vector3.one * 0.92f;
      });
      trigger.triggers.Add(downEntry);

      var upEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
      upEntry.callback.AddListener(_ => buttonRect.localScale = Vector3.one);
      trigger.triggers.Add(upEntry);

      var exitEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
      exitEntry.callback.AddListener(_ => buttonRect.localScale = Vector3.one);
      trigger.triggers.Add(exitEntry);

      var labelRect = CreateRect("Icon", buttonRect);
      Stretch(labelRect);
      var label = labelRect.gameObject.AddComponent<Text>();
      label.font = _font;
      label.text = icon;
      label.alignment = TextAnchor.MiddleCenter;
      label.color = Color.white;
      label.resizeTextForBestFit = true;
      label.raycastTarget = false;

      return buttonRect;
    }

    private void ProcessPointerInput()
    {
      var joystickInput = Vector2.zero;
      var joystickActive = false;

      // Route new touches before reading the active joystick so movement starts on the same frame.
      ProcessTouchBeganRouting();
      ProcessActiveTouchJoystick(ref joystickInput, ref joystickActive);
      ProcessTouchCameraDrag();

      if (!joystickActive)
      {
        ProcessMouseJoystick(ref joystickInput, ref joystickActive);
      }

      GameInput.SetMobileMove(joystickInput, joystickActive);
      GameInput.SetSuppressMouseCamera(_mouseJoystickActive || _joystickPointerId >= 0);
    }

    private void ProcessActiveTouchJoystick(ref Vector2 joystickInput, ref bool joystickActive)
    {
      if (_joystickPointerId < 0)
      {
        return;
      }

      if (TryGetTouchById(_joystickPointerId, out var joystickTouch))
      {
        joystickInput = ReadJoystickInput(joystickTouch.ScreenPosition, out joystickActive);
        return;
      }

      _joystickPointerId = -1;
      ResetJoystickHandle();
    }

    private void ProcessTouchCameraDrag()
    {
      if (_cameraPointerId < 0)
      {
        return;
      }

      if (TryGetTouchById(_cameraPointerId, out var cameraTouch))
      {
        if (cameraTouch.Phase == InputTouchPhase.Moved)
        {
          var delta = cameraTouch.ScreenPosition - _lastCameraDragPosition;
          GameInput.AddCameraOrbitDelta(delta);
        }

        _lastCameraDragPosition = cameraTouch.ScreenPosition;

        if (cameraTouch.Phase == InputTouchPhase.Ended || cameraTouch.Phase == InputTouchPhase.Canceled)
        {
          _cameraPointerId = -1;
        }

        return;
      }

      _cameraPointerId = -1;
    }

    private void ProcessTouchBeganRouting()
    {
      foreach (var touch in EnumerateActiveTouches())
      {
        if (touch.Phase != InputTouchPhase.Began)
        {
          if (touch.Id == _cameraPointerId && touch.Phase == InputTouchPhase.Moved)
          {
            var delta = touch.ScreenPosition - _lastCameraDragPosition;
            GameInput.AddCameraOrbitDelta(delta);
            _lastCameraDragPosition = touch.ScreenPosition;
          }

          continue;
        }

        if (_joystickPointerId < 0 &&
            IsInsideJoystickCaptureZone(touch.ScreenPosition) &&
            !IsPointerOverActionButtons(touch.ScreenPosition))
        {
          _joystickPointerId = touch.Id;
          _joystickCenterScreen = touch.ScreenPosition;
          continue;
        }

        if (_cameraPointerId < 0 && !IsPointerOverHud(touch.ScreenPosition))
        {
          _cameraPointerId = touch.Id;
          _lastCameraDragPosition = touch.ScreenPosition;
        }
      }
    }

    private void ProcessMouseJoystick(ref Vector2 joystickInput, ref bool joystickActive)
    {
      var mouse = Mouse.current;
      if (mouse == null)
      {
        return;
      }

      var mousePosition = mouse.position.ReadValue();

      if (mouse.leftButton.wasPressedThisFrame &&
          IsInsideJoystickCaptureZone(mousePosition) &&
          !IsPointerOverActionButtons(mousePosition))
      {
        _mouseJoystickActive = true;
        _joystickCenterScreen = mousePosition;
      }

      if (!_mouseJoystickActive)
      {
        return;
      }

      if (mouse.leftButton.isPressed)
      {
        joystickInput = ReadJoystickInput(mousePosition, out joystickActive);
        return;
      }

      _mouseJoystickActive = false;
      ResetJoystickHandle();
    }

    private Vector2 ReadJoystickInput(Vector2 screenPosition, out bool isActive)
    {
      var offset = screenPosition - _joystickCenterScreen;
      var maxRadius = JoystickRadius * GetCanvasScaleFactor();
      var clampedOffset = Vector2.ClampMagnitude(offset, maxRadius);
      UpdateJoystickHandle(clampedOffset, maxRadius);

      if (clampedOffset.magnitude < maxRadius * JoystickDeadZone)
      {
        isActive = offset.sqrMagnitude > 1f;
        return Vector2.zero;
      }

      isActive = true;
      return clampedOffset / maxRadius;
    }

    private void UpdateJoystickHandle(Vector2 clampedOffset, float maxRadius)
    {
      if (_joystickHandleRect == null)
      {
        return;
      }

      _joystickHandleRect.anchoredPosition = clampedOffset / GetCanvasScaleFactor();
    }

    private void ResetJoystickHandle()
    {
      if (_joystickHandleRect != null)
      {
        _joystickHandleRect.anchoredPosition = Vector2.zero;
      }
    }

    private float GetCanvasScaleFactor()
    {
      return _canvas != null ? _canvas.scaleFactor : 1f;
    }

    private bool IsInsideJoystickCaptureZone(Vector2 screenPosition)
    {
      if (_joystickTouchZoneRect != null &&
          RectTransformUtility.RectangleContainsScreenPoint(_joystickTouchZoneRect, screenPosition, null))
      {
        return true;
      }

      return IsInsideJoystickZone(screenPosition);
    }

    private bool IsInsideJoystickZone(Vector2 screenPosition)
    {
      if (_joystickBaseRect == null)
      {
        return false;
      }

      var scale = GetCanvasScaleFactor();
      var center = _joystickBaseRect.position;
      var radius = JoystickRadius * scale * 1.15f;
      return Vector2.Distance(screenPosition, center) <= radius;
    }

    private bool IsPointerOverActionButtons(Vector2 screenPosition)
    {
      if (_actionButtonColumn == null)
      {
        return false;
      }

      return RectTransformUtility.RectangleContainsScreenPoint(_actionButtonColumn, screenPosition, null);
    }

    private bool IsPointerOverHud(Vector2 screenPosition)
    {
      if (IsInsideJoystickCaptureZone(screenPosition) || IsPointerOverActionButtons(screenPosition))
      {
        return true;
      }

      return false;
    }

    private readonly struct TrackedTouch
    {
      public TrackedTouch(int id, Vector2 screenPosition, InputTouchPhase phase)
      {
        Id = id;
        ScreenPosition = screenPosition;
        Phase = phase;
      }

      public int Id { get; }
      public Vector2 ScreenPosition { get; }
      public InputTouchPhase Phase { get; }
    }

    private static System.Collections.Generic.IEnumerable<TrackedTouch> EnumerateActiveTouches()
    {
      var enhancedCount = InputSystemTouch.activeTouches.Count;
      for (var i = 0; i < enhancedCount; i++)
      {
        var touch = InputSystemTouch.activeTouches[i];
        yield return new TrackedTouch(touch.touchId, touch.screenPosition, touch.phase);
      }

      if (enhancedCount > 0)
      {
        yield break;
      }

      var touchscreen = Touchscreen.current;
      if (touchscreen == null)
      {
        yield break;
      }

      foreach (var control in touchscreen.touches)
      {
        if (!control.press.isPressed)
        {
          continue;
        }

        var phase = control.phase.ReadValue();
        if (phase == UnityEngine.InputSystem.TouchPhase.None ||
            phase == UnityEngine.InputSystem.TouchPhase.Ended ||
            phase == UnityEngine.InputSystem.TouchPhase.Canceled)
        {
          continue;
        }

        yield return new TrackedTouch(
          control.touchId.ReadValue(),
          control.position.ReadValue(),
          (InputTouchPhase)phase);
      }
    }

    private static bool TryGetTouchById(int touchId, out TrackedTouch touch)
    {
      foreach (var activeTouch in EnumerateActiveTouches())
      {
        if (activeTouch.Id == touchId)
        {
          touch = activeTouch;
          return true;
        }
      }

      touch = default;
      return false;
    }

    private static RectTransform CreateRect(string name, Transform parent)
    {
      var rectObject = new GameObject(name, typeof(RectTransform));
      rectObject.transform.SetParent(parent, false);
      return rectObject.GetComponent<RectTransform>();
    }

    private static void Stretch(RectTransform rect)
    {
      rect.anchorMin = Vector2.zero;
      rect.anchorMax = Vector2.one;
      rect.offsetMin = Vector2.zero;
      rect.offsetMax = Vector2.zero;
    }
  }
}

using PeakVelocity3D.Core;
using PeakVelocity3D.Vehicles;
using UnityEngine;
using UnityEngine.UI;

namespace PeakVelocity3D.UI
{
  /// <summary>
  /// Top-down orthographic radar mini-map with live player and vehicle blips.
  /// </summary>
  public class MiniMapSystem : MonoBehaviour
  {
    [Header("Tracking")]
    [SerializeField] private Transform _playerTarget;
    [SerializeField] private int _hijackableLayerMask = 1 << 8;
    [SerializeField] private float _mapWorldRadius = 170f;
    [SerializeField] private float _vehicleScanInterval = 0.35f;

    [Header("Camera")]
    [SerializeField] private float _cameraHeight = 220f;
    [SerializeField] private float _orthographicSize = 110f;
    [SerializeField] private int _renderTextureResolution = 256;

    [Header("UI Layout")]
    [SerializeField] private Vector2 _panelSize = new Vector2(200f, 200f);
    [SerializeField] private Vector2 _panelMargin = new Vector2(18f, 18f);
    [SerializeField] private float _playerDotSize = 12f;
    [SerializeField] private float _vehicleDotSize = 10f;

    [Header("Colors")]
    [SerializeField] private Color _panelBackgroundColor = new Color(0.04f, 0.06f, 0.1f, 0.82f);
    [SerializeField] private Color _playerDotColor = new Color(0.1f, 0.75f, 1f, 1f);
    [SerializeField] private Color _vehicleDotColor = new Color(1f, 0.45f, 0.1f, 1f);

    private Camera _mapCamera;
    private RenderTexture _renderTexture;
    private RectTransform _panelRect;
    private RectTransform _blipContainer;
    private Image _playerDot;
    private float _nextVehicleScanTime;
    private ArcadeVehicleController[] _trackedVehicles = System.Array.Empty<ArcadeVehicleController>();

    private void Awake()
    {
      BuildUiIfNeeded();
      BuildMapCamera();
      RefreshVehicleList();
    }

    private void OnDestroy()
    {
      if (_renderTexture != null)
      {
        _renderTexture.Release();
      }
    }

    private void LateUpdate()
    {
      if (_playerTarget == null)
      {
        TryResolvePlayer();
      }

      if (_playerTarget == null || _mapCamera == null)
      {
        return;
      }

      if (Time.time >= _nextVehicleScanTime)
      {
        RefreshVehicleList();
        _nextVehicleScanTime = Time.time + _vehicleScanInterval;
      }

      UpdateMapCamera();
      UpdateVehicleBlips();
    }

    public void SetPlayerTarget(Transform playerTarget)
    {
      _playerTarget = playerTarget;
    }

    private void TryResolvePlayer()
    {
      var player = GameObject.Find("Player_Setup");
      if (player != null)
      {
        _playerTarget = player.transform;
      }
    }

    private void BuildUiIfNeeded()
    {
      var canvas = GetComponent<Canvas>();
      if (canvas == null)
      {
        canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        gameObject.AddComponent<CanvasScaler>();
        gameObject.AddComponent<GraphicRaycaster>();
      }

      if (transform.childCount > 0)
      {
        return;
      }

      var panelObject = new GameObject("MiniMap_Panel", typeof(RectTransform), typeof(Image));
      panelObject.transform.SetParent(transform, false);
      _panelRect = panelObject.GetComponent<RectTransform>();
      _panelRect.anchorMin = new Vector2(1f, 1f);
      _panelRect.anchorMax = new Vector2(1f, 1f);
      _panelRect.pivot = new Vector2(1f, 1f);
      _panelRect.sizeDelta = _panelSize;
      _panelRect.anchoredPosition = new Vector2(-_panelMargin.x, -_panelMargin.y);

      var panelImage = panelObject.GetComponent<Image>();
      panelImage.color = _panelBackgroundColor;

      var viewObject = new GameObject("MiniMap_View", typeof(RectTransform), typeof(RawImage));
      viewObject.transform.SetParent(panelObject.transform, false);
      var viewRect = viewObject.GetComponent<RectTransform>();
      viewRect.anchorMin = Vector2.zero;
      viewRect.anchorMax = Vector2.one;
      viewRect.offsetMin = new Vector2(8f, 8f);
      viewRect.offsetMax = new Vector2(-8f, -8f);

      var blipContainerObject = new GameObject("MiniMap_Blips", typeof(RectTransform));
      blipContainerObject.transform.SetParent(panelObject.transform, false);
      _blipContainer = blipContainerObject.GetComponent<RectTransform>();
      _blipContainer.anchorMin = Vector2.zero;
      _blipContainer.anchorMax = Vector2.one;
      _blipContainer.offsetMin = new Vector2(8f, 8f);
      _blipContainer.offsetMax = new Vector2(-8f, -8f);

      _playerDot = CreateDot("Player_Dot", _playerDotColor, _playerDotSize);
      _playerDot.rectTransform.anchoredPosition = Vector2.zero;
    }

    private void BuildMapCamera()
    {
      var cameraObject = new GameObject("MiniMap_Camera");
      cameraObject.transform.SetParent(transform, false);
      _mapCamera = cameraObject.AddComponent<Camera>();
      _mapCamera.orthographic = true;
      _mapCamera.orthographicSize = _orthographicSize;
      _mapCamera.clearFlags = CameraClearFlags.SolidColor;
      _mapCamera.backgroundColor = new Color(0.08f, 0.12f, 0.16f, 1f);
      _mapCamera.cullingMask = ~0;
      _mapCamera.depth = -10f;
      _mapCamera.nearClipPlane = 0.3f;
      _mapCamera.farClipPlane = 400f;
      _mapCamera.enabled = true;

      _renderTexture = new RenderTexture(
        _renderTextureResolution,
        _renderTextureResolution,
        16);
      _mapCamera.targetTexture = _renderTexture;

      var rawImage = GetComponentInChildren<RawImage>(true);
      if (rawImage != null)
      {
        rawImage.texture = _renderTexture;
      }
    }

    private void UpdateMapCamera()
    {
      var cameraPosition = _playerTarget.position + Vector3.up * _cameraHeight;
      _mapCamera.transform.position = cameraPosition;
      _mapCamera.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
    }

    private void RefreshVehicleList()
    {
      _trackedVehicles = FindObjectsByType<ArcadeVehicleController>();
    }

    private void UpdateVehicleBlips()
    {
      if (_blipContainer == null)
      {
        return;
      }

      var childIndex = 1;
      for (var i = 0; i < _trackedVehicles.Length; i++)
      {
        var vehicle = _trackedVehicles[i];
        if (vehicle == null || !vehicle.isActiveAndEnabled)
        {
          continue;
        }

        if ((_hijackableLayerMask & (1 << vehicle.gameObject.layer)) == 0)
        {
          continue;
        }

        var offset = vehicle.transform.position - _playerTarget.position;
        offset.y = 0f;
        if (offset.magnitude > _mapWorldRadius)
        {
          continue;
        }

        Image dot;
        if (childIndex < _blipContainer.childCount)
        {
          dot = _blipContainer.GetChild(childIndex).GetComponent<Image>();
        }
        else
        {
          dot = CreateDot($"Vehicle_Dot_{childIndex}", _vehicleDotColor, _vehicleDotSize);
        }

        dot.gameObject.SetActive(true);
        dot.rectTransform.anchoredPosition = WorldOffsetToMapPoint(offset);
        childIndex++;
      }

      for (var i = childIndex; i < _blipContainer.childCount; i++)
      {
        _blipContainer.GetChild(i).gameObject.SetActive(false);
      }
    }

    private Vector2 WorldOffsetToMapPoint(Vector3 worldOffset)
    {
      var usableSize = _panelSize - new Vector2(24f, 24f);
      var normalized = new Vector2(worldOffset.x, worldOffset.z) / (_mapWorldRadius * 2f);
      return new Vector2(normalized.x * usableSize.x, normalized.y * usableSize.y);
    }

    private Image CreateDot(string name, Color color, float size)
    {
      var dotObject = new GameObject(name, typeof(RectTransform), typeof(Image));
      dotObject.transform.SetParent(_blipContainer, false);
      var dot = dotObject.GetComponent<Image>();
      dot.color = color;
      dot.raycastTarget = false;

      var rect = dot.rectTransform;
      rect.sizeDelta = new Vector2(size, size);
      rect.anchorMin = new Vector2(0.5f, 0.5f);
      rect.anchorMax = new Vector2(0.5f, 0.5f);
      rect.pivot = new Vector2(0.5f, 0.5f);
      return dot;
    }
  }
}

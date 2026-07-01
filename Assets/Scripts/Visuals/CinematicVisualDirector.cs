using PeakVelocity3D.Core;
using PeakVelocity3D.Vehicles;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PeakVelocity3D.Visuals
{
  /// <summary>
  /// Peak Velocity cinematic night look: neon pulse, atmosphere, speed-reactive motion blur.
  /// Matches the project's reference art direction — original IP, not tied to any other title.
  /// </summary>
  [DefaultExecutionOrder(-500)]
  public class CinematicVisualDirector : MonoBehaviour
  {
    private const float NeonPulseSpeed = 1.6f;
    private const float NeonPulseMin = 0.72f;
    private const float NeonPulseMax = 1.35f;
    private const float MotionBlurSpeedThreshold = 18f;
    private const float MaxMotionBlurIntensity = 0.45f;

    [SerializeField] private bool _applyAtmosphereOnAwake = true;
    [SerializeField] private Volume _postVolume;

    private MotionBlur _motionBlur;
    private PlayerStateManager _stateManager;
    private ArcadeVehicleController _activeVehicle;
    private Material[] _neonMaterials;
    private Color[] _neonBaseColors;
    private float _neonPhase;

    private void Awake()
    {
      if (_applyAtmosphereOnAwake && !PeakVelocityVisualSettings.IsSceneConfigured)
      {
        ApplyNightAtmosphere();
      }

      CacheNeonMaterials();
      ResolvePostVolume();
    }

    private void OnEnable()
    {
      _stateManager = FindAnyObjectByType<PlayerStateManager>();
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

      SetMotionBlurIntensity(0f);
    }

    private void Update()
    {
      PulseNeonMaterials();
      UpdateDrivingMotionBlur();
    }

    public static void ApplyNightAtmosphere()
    {
      PeakVelocityVisualSettings.ApplyAtmosphere();
    }

    private void HandleStateChanged(GameplayState state)
    {
      if (state != GameplayState.Driving)
      {
        _activeVehicle = null;
        SetMotionBlurIntensity(0f);
        return;
      }

      _activeVehicle = FindAnyObjectByType<ArcadeVehicleController>();
      if (_activeVehicle != null && !_activeVehicle.enabled)
      {
        _activeVehicle = null;
      }
    }

    private void ResolvePostVolume()
    {
      if (_postVolume == null)
      {
        var volumeObject = GameObject.Find("PostProcessing_Volume");
        if (volumeObject != null)
        {
          _postVolume = volumeObject.GetComponent<Volume>();
        }
      }

      if (_postVolume != null && _postVolume.profile != null)
      {
        _postVolume.profile.TryGet(out _motionBlur);
      }
    }

    private void CacheNeonMaterials()
    {
      var renderers = FindObjectsByType<Renderer>();
      var materialList = new System.Collections.Generic.List<Material>();
      var colorList = new System.Collections.Generic.List<Color>();

      foreach (var renderer in renderers)
      {
        if (IsCharacterRenderer(renderer))
        {
          continue;
        }

        foreach (var mat in renderer.sharedMaterials)
        {
          if (mat == null || !mat.IsKeywordEnabled("_EMISSION"))
          {
            continue;
          }

          if (materialList.Contains(mat))
          {
            continue;
          }

          materialList.Add(mat);
          if (mat.HasProperty("_EmissionColor"))
          {
            colorList.Add(mat.GetColor("_EmissionColor"));
          }
          else
          {
            colorList.Add(Color.white);
          }
        }
      }

      _neonMaterials = materialList.ToArray();
      _neonBaseColors = colorList.ToArray();
    }

    private void PulseNeonMaterials()
    {
      if (_neonMaterials == null || _neonMaterials.Length == 0)
      {
        return;
      }

      _neonPhase += Time.deltaTime * NeonPulseSpeed;
      var pulse = Mathf.Lerp(NeonPulseMin, NeonPulseMax, (Mathf.Sin(_neonPhase) + 1f) * 0.5f);

      for (var i = 0; i < _neonMaterials.Length; i++)
      {
        var mat = _neonMaterials[i];
        if (mat == null || !mat.HasProperty("_EmissionColor"))
        {
          continue;
        }

        mat.SetColor("_EmissionColor", _neonBaseColors[i] * pulse);
      }
    }

    private void UpdateDrivingMotionBlur()
    {
      if (_motionBlur == null || _activeVehicle == null)
      {
        return;
      }

      var speed = Mathf.Abs(_activeVehicle.CurrentSpeed);
      var t = Mathf.InverseLerp(MotionBlurSpeedThreshold, 55f, speed);
      SetMotionBlurIntensity(Mathf.Lerp(0f, MaxMotionBlurIntensity, t));
    }

    private void SetMotionBlurIntensity(float intensity)
    {
      if (_motionBlur == null)
      {
        return;
      }

      _motionBlur.active = intensity > 0.01f;
      _motionBlur.intensity.Override(intensity);
    }

    private static bool IsCharacterRenderer(Renderer renderer)
    {
      if (renderer == null)
      {
        return false;
      }

      var current = renderer.transform;
      while (current != null)
      {
        if (current.name == "Mixamo_Visual" || current.name == "ExoGray")
        {
          return true;
        }

        current = current.parent;
      }

      return false;
    }
  }
}

using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace PeakVelocity3D.Player
{
  /// <summary>
  /// Drives Mixamo clips from gameplay state using a lightweight Playable graph (works on device builds).
  /// </summary>
  [DefaultExecutionOrder(50)]
  public class PlayerLocomotionAnimator : MonoBehaviour
  {
    private const float RunBlendFullSpeed = 10f;

    [SerializeField] private MixamoAnimationSet _animationSet;
    [SerializeField] private Transform _visualRoot;

    private SuperfootController _controller;
    private Animator _animator;
    private PlayableGraph _graph;
    private AnimationClipPlayable _currentPlayable;
    private AnimationPlayableOutput _output;
    private AnimationClip _activeClip;
    private LocomotionState _locomotionState;
    private bool _graphInitialized;

    private enum LocomotionState
    {
      Idle,
      Run,
      Jump,
      Dash
    }

    public Transform VisualRoot => _visualRoot;

    public Renderer[] GetBodyRenderers()
    {
      if (_visualRoot == null)
      {
        return GetComponentsInChildren<Renderer>(includeInactive: true);
      }

      return _visualRoot.GetComponentsInChildren<Renderer>(includeInactive: true);
    }

    public void SetVisualsVisible(bool visible)
    {
      if (_visualRoot != null)
      {
        _visualRoot.gameObject.SetActive(visible);
        return;
      }

      foreach (var renderer in GetBodyRenderers())
      {
        if (renderer != null)
        {
          renderer.enabled = visible;
        }
      }
    }

    public void Configure(Transform visualRoot, MixamoAnimationSet animationSet, float modelScale, float modelYOffset)
    {
      _visualRoot = visualRoot;
      _animationSet = animationSet;

      if (_visualRoot != null)
      {
        _visualRoot.localPosition = new Vector3(0f, modelYOffset, 0f);
        if (modelScale > 0f)
        {
          _visualRoot.localScale = Vector3.one * modelScale;
        }
      }

      BindAnimator();
      InitializeGraphIfNeeded();
      PlayState(LocomotionState.Idle, force: true);
    }

    private void Awake()
    {
      _controller = GetComponentInParent<SuperfootController>();
      if (_visualRoot == null)
      {
        _visualRoot = transform;
      }

      BindAnimator();
    }

    private void OnEnable()
    {
      InitializeGraphIfNeeded();
      PlayState(LocomotionState.Idle, force: true);
    }

    private void OnDisable()
    {
      DestroyGraph();
    }

    private void Update()
    {
      if (!_graphInitialized || _controller == null || _animationSet == null)
      {
        return;
      }

      UpdateClipLoop();
      UpdateLocomotionState();
      UpdatePlaybackSpeed();
    }

    private void UpdateClipLoop()
    {
      if (!_graphInitialized || !_currentPlayable.IsValid() || _activeClip == null)
      {
        return;
      }

      if (_locomotionState == LocomotionState.Jump)
      {
        return;
      }

      if (_currentPlayable.GetTime() >= _activeClip.length)
      {
        _currentPlayable.SetTime(0d);
      }
    }

    private void BindAnimator()
    {
      if (_visualRoot == null)
      {
        return;
      }

      _animator = _visualRoot.GetComponentInChildren<Animator>(includeInactive: true);
      if (_animator == null)
      {
        _animator = _visualRoot.gameObject.AddComponent<Animator>();
      }

      _animator.applyRootMotion = false;
      _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
    }

    private void InitializeGraphIfNeeded()
    {
      if (_graphInitialized || _animator == null || _animationSet == null || _animationSet.Idle == null)
      {
        return;
      }

      DestroyGraph();

      _graph = PlayableGraph.Create("PV3D_MixamoLocomotion");
      _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);

      _currentPlayable = AnimationClipPlayable.Create(_graph, _animationSet.Idle);
      ConfigurePlayable(_currentPlayable, _animationSet.Idle, LocomotionState.Idle);

      _output = AnimationPlayableOutput.Create(_graph, "PV3D_Animation", _animator);
      _output.SetSourcePlayable(_currentPlayable);

      _graph.Play();
      _activeClip = _animationSet.Idle;
      _locomotionState = LocomotionState.Idle;
      _graphInitialized = true;
    }

    private void DestroyGraph()
    {
      if (!_graphInitialized)
      {
        return;
      }

      if (_graph.IsValid())
      {
        _graph.Destroy();
      }

      _graphInitialized = false;
      _activeClip = null;
    }

    private void UpdateLocomotionState()
    {
      var targetState = ResolveLocomotionState();
      if (targetState != _locomotionState)
      {
        PlayState(targetState);
      }
    }

    private LocomotionState ResolveLocomotionState()
    {
      if (_controller.IsLightningSprinting)
      {
        return LocomotionState.Dash;
      }

      if (_controller.IsInJumpPhase)
      {
        return LocomotionState.Jump;
      }

      if (_controller.HasMoveInput || _controller.HorizontalSpeed > 0.4f)
      {
        return LocomotionState.Run;
      }

      return LocomotionState.Idle;
    }

    private void PlayState(LocomotionState state, bool force = false)
    {
      var clip = ResolveClip(state);
      if (clip == null)
      {
        return;
      }

      if (!force && clip == _activeClip && _locomotionState == state && state != LocomotionState.Jump)
      {
        return;
      }

      _locomotionState = state;
      SwitchClip(clip, state);
    }

    private AnimationClip ResolveClip(LocomotionState state)
    {
      if (_animationSet == null)
      {
        return null;
      }

      return state switch
      {
        LocomotionState.Run => _animationSet.Run != null ? _animationSet.Run : _animationSet.Idle,
        LocomotionState.Jump => _animationSet.Jump != null ? _animationSet.Jump : _animationSet.Idle,
        LocomotionState.Dash => _animationSet.Dash != null ? _animationSet.Dash : _animationSet.Run,
        _ => _animationSet.Idle
      };
    }

    private void SwitchClip(AnimationClip clip, LocomotionState state)
    {
      if (!_graphInitialized)
      {
        InitializeGraphIfNeeded();
      }

      if (!_graphInitialized)
      {
        return;
      }

      if (_currentPlayable.IsValid())
      {
        _currentPlayable.Destroy();
      }

      _currentPlayable = AnimationClipPlayable.Create(_graph, clip);
      ConfigurePlayable(_currentPlayable, clip, state);
      _output.SetSourcePlayable(_currentPlayable);
      _activeClip = clip;
    }

    private static void ConfigurePlayable(AnimationClipPlayable playable, AnimationClip clip, LocomotionState state)
    {
      playable.SetApplyFootIK(false);
      playable.SetSpeed(1f);
      playable.SetDuration(clip.length);

      if (state == LocomotionState.Jump)
      {
        playable.SetTime(0d);
      }
    }

    private void UpdatePlaybackSpeed()
    {
      if (!_currentPlayable.IsValid())
      {
        return;
      }

      if (_locomotionState == LocomotionState.Run)
      {
        var speed = Mathf.Max(_controller.HorizontalSpeed, _controller.HasMoveInput ? 1f : 0f);
        var normalized = Mathf.InverseLerp(0.4f, RunBlendFullSpeed, speed);
        _currentPlayable.SetSpeed(Mathf.Lerp(0.75f, 1.15f, normalized));
        return;
      }

      if (_locomotionState == LocomotionState.Dash)
      {
        _currentPlayable.SetSpeed(1.25f);
        return;
      }

      _currentPlayable.SetSpeed(1f);
    }
  }
}

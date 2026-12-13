using Arpg.Integration.ActionAnimation;
using Arpg.Presentation.Animation;
using UnityEngine;

namespace Arpg.Sandbox.Animation
{
    public sealed class AnimationLabDriver : MonoBehaviour
    {
        [SerializeField] private Animator _animator;
        [SerializeField] private Transform _marker;
        [SerializeField] private AnimationClip _rise;
        [SerializeField] private AnimationClip _drop;

        [SerializeField] private CharacterActionPlayer _character;
        [SerializeField] private ActionClipDefinition _punch;
        [SerializeField] private ActionClipDefinition _jab;
        [SerializeField] private AvatarMask _upperBody;
        private CharacterPreview _preview;
        private ClipPlayback _playback;
        private ActionBindingLab _runtimeLab;
        private bool _paused;
        private ActionClipTimeMap _actionMap;
        private ActionMarkerCursor _actionMarkers;
        private long _actionSession;
        private float _actionProgress;
        private float _previewProgress;
        private string _events;
        private Vector2 _scroll;
        private float _speed = 3f;
        private Vector2 _localVelocity;
        private bool _directionalBlend;
        private bool _sampleGait;
        private bool _injectSlip;
        private double _gaitPhase;
        private double _slipOffset;
        private FootSlipAccumulator _footSlip;

        private static readonly GaitCycle WalkCycle = new GaitCycle(0.10, 0.65, 0.70, 0.22);
        private static readonly GaitCycle RunCycle = new GaitCycle(0.25, 0.70, 0.52, 0.92);

        private void OnEnable()
        {
            _playback = new ClipPlayback(_animator);
            _paused = true;
            _directionalBlend = false;
            _sampleGait = false;
            _playback.Play(_rise);
        }

        private void Update()
        {
            if (_preview != null)
            {
                _preview.Tick(Time.deltaTime);
                return;
            }
            if (!_paused && _actionMap == null)
                Step(Time.deltaTime);
        }

        private void Step(float deltaSeconds)
        {
            if (!_sampleGait)
            {
                _playback.Advance(deltaSeconds);
                return;
            }

            if (_speed > 0f)
            {
                _gaitPhase = (_gaitPhase + deltaSeconds) % 1d;
                _slipOffset += _injectSlip ? deltaSeconds * 0.2d : 0d;
            }

            _playback.SampleSpeedBlendPhase(WalkCycle, RunCycle, _gaitPhase);
            Vector3 position = _marker.position;
            _footSlip.Observe(position.x + _slipOffset, position.z,
                _speed > 0f && WalkCycle.IsLeftSupporting(_gaitPhase));
        }

        public ActionBindingLab OpenRuntimeBindingLab()
        {
            if (!isActiveAndEnabled)
                throw new System.InvalidOperationException("The Animation Lab must be active.");
            return _runtimeLab ??= new ActionBindingLab(transform, _marker, _rise, _drop);
        }

        public CharacterPreview OpenCharacterPreview()
        {
            if (!isActiveAndEnabled)
                throw new System.InvalidOperationException("The Animation Lab must be active.");
            if (_preview != null)
                return _preview;
            _runtimeLab?.Dispose();
            _runtimeLab = null;
            _preview = new CharacterPreview(transform, _character, _punch, _jab, _upperBody);
            _marker.gameObject.SetActive(false);
            return _preview;
        }

        public void CloseCharacterPreview()
        {
            if (_preview == null)
                return;
            _preview.Dispose();
            _preview = null;
            if (_marker)
                _marker.gameObject.SetActive(true);
        }

        private void OnDisable()
        {
            CloseCharacterPreview();
            _runtimeLab?.Dispose();
            _runtimeLab = null;
            EndAction();
            _events = null;
            _playback?.Dispose();
            _playback = null;
        }

        private void OnGUI()
        {
            if (_playback is null)
                return;

            if (_preview != null)
            {
                GUILayout.BeginArea(new Rect(16, 16, 270, 404), GUI.skin.box);
                _preview.Draw();
                if (GUILayout.Button("Back to marker lab"))
                    CloseCharacterPreview();
                GUILayout.EndArea();
                return;
            }

            _scroll = GUI.BeginScrollView(new Rect(0f, 0f, Screen.width, Screen.height), _scroll, new Rect(0f, 0f, 620f, 1160f));
            GUILayout.BeginArea(new Rect(16, 16, 288, 490), GUI.skin.box);
            GUILayout.Label("KineVance Animation Lab");
            if (GUILayout.Button("Open character preview"))
                OpenCharacterPreview();
            GUILayout.Label($"Clip time: {_playback.TimeSeconds:F2} / {_playback.DurationSeconds:F2} s");
            GUILayout.Label($"Marker local Y: {_marker.localPosition.y:F2}");

            if (GUILayout.Button("Play Rise"))
            {
                _directionalBlend = false;
                _sampleGait = false;
                EndAction();
                _playback.Play(_rise);
                _paused = false;
            }

            if (GUILayout.Button("Play Drop"))
            {
                _directionalBlend = false;
                _sampleGait = false;
                EndAction();
                _playback.Play(_drop);
                _paused = false;
            }

            if (GUILayout.Button(_paused ? "Resume" : "Pause"))
                _paused = !_paused;

            if (GUILayout.Button("CrossFade Rise (1 s)"))
            {
                _directionalBlend = false;
                _sampleGait = false;
                EndAction();
                _playback.CrossFade(_rise, 1f);
            }
            if (GUILayout.Button("CrossFade Drop (1 s)"))
            {
                _directionalBlend = false;
                _sampleGait = false;
                EndAction();
                _playback.CrossFade(_drop, 1f);
            }
            GUILayout.Label($"Mixer inputs: {_playback.InputCount}");

            if (GUILayout.Button("Step 0.25 s"))
            {
                _paused = true;
                if (_actionMap == null)
                    Step(0.25f);
            }

            GUILayout.Label($"Synthetic speed: {_speed:F2} m/s");
            float speed = GUILayout.HorizontalSlider(_speed, 0f, 5f);
            bool applySpeed = GUILayout.Button("Sample walk / run blend");
            if (speed != _speed || applySpeed)
            {
                _directionalBlend = false;
                _sampleGait = false;
                _speed = speed;
                EndAction();
                _playback.SetSpeedBlend(_rise, _drop, 2f, 4f, speed);
            }

            if (GUILayout.Button("Stop"))
            {
                _paused = true;
                _directionalBlend = false;
                _sampleGait = false;
                EndAction();
                _playback.Stop();
            }

            GUILayout.EndArea();
            GUILayout.BeginArea(new Rect(316, 16, 255, 235), GUI.skin.box);
            GUILayout.Label("Directional Blend Lab");
            GUILayout.Label($"X lateral: {_localVelocity.x:F2} m/s");
            float x = GUILayout.HorizontalSlider(_localVelocity.x, -4f, 4f);
            GUILayout.Label($"Z forward: {_localVelocity.y:F2} m/s");
            float z = GUILayout.HorizontalSlider(_localVelocity.y, -4f, 4f);
            var velocity = new Vector2(x, z);
            bool sample = GUILayout.Button("Sample directional blend");
            if (velocity != _localVelocity || sample)
            {
                _localVelocity = velocity;
                EndAction();
                _playback.SetDirectionalBlend(_rise, _drop, _rise, _drop, _rise, 4f, velocity);
                _directionalBlend = true;
                _sampleGait = false;
            }
            if (_directionalBlend)
            {
                GUILayout.Label($"Idle {_playback.GetInputWeight(0):F2}");
                GUILayout.Label($"Forward {_playback.GetInputWeight(1):F2}  Back {_playback.GetInputWeight(2):F2}");
                GUILayout.Label($"Left {_playback.GetInputWeight(3):F2}  Right {_playback.GetInputWeight(4):F2}");
            }
            GUILayout.EndArea();

            GUILayout.BeginArea(new Rect(316, 264, 255, 160), GUI.skin.box);
            GUILayout.Label("Gait Phase Lab");
            _injectSlip = GUILayout.Toggle(_injectSlip, "Inject 0.20 m/s of proxy slip");
            if (GUILayout.Button("Start shared gait clock"))
            {
                _directionalBlend = false;
                EndAction();
                _sampleGait = true;
                _gaitPhase = 0d;
                _slipOffset = 0d;
                _footSlip = default;
                _playback.SetSpeedBlend(_rise, _drop, 2f, 4f, _speed);
                Step(0f);
            }
            if (_sampleGait)
            {
                GUILayout.Label($"Phase: {_gaitPhase:F2}");
                GUILayout.Label($"Left proxy slip: {_footSlip.DistanceMetres:F3} m");
            }
            GUILayout.EndArea();

            GUILayout.BeginArea(new Rect(316f, 435f, 290f, 240f), GUI.skin.box);
            GUILayout.Label("Action Time Lab");
            if (GUILayout.Button("Start / replay action"))
            {
                EndAction();
                _paused = true;
                _directionalBlend = false;
                _sampleGait = false;
                _playback.Play(_rise);
                _actionMap = new ActionClipTimeMap(_playback.DurationSeconds, 0.1, 0.9,
                    new[] { (0d, 0.8), (0.5, 0.8), (0.8, 1.2), (1d, 1.2) });
                _actionMarkers = new ActionMarkerCursor(new[] { (0d, "start"), (0.2, "trail"), (0.55, "cue"), (1d, "end") });
                _actionSession = _actionMarkers.Restart();
                _events = string.Empty;
                ObserveAction(0f);
            }

            if (_actionMap != null)
            {
                if (GUILayout.Button("Advance action by 0.65"))
                    ObserveAction(Mathf.Min(1f, _actionProgress + 0.65f));
                if (GUILayout.Button("Cancel action"))
                {
                    _events += " [cancelled]";
                    EndAction();
                }
                else
                {
                    GUILayout.Label($"Seek without markers: {_previewProgress:F2}");
                    float previewProgress = GUILayout.HorizontalSlider(_previewProgress, 0f, 1f);
                    if (previewProgress != _previewProgress)
                    {
                        _previewProgress = previewProgress;
                        _playback.Seek((float)_actionMap.SampleSeconds(previewProgress));
                    }
                    GUILayout.Label($"Action progress: {_actionProgress:F2}");
                }
            }

            GUILayout.Label("Markers: " + _events);
            GUILayout.EndArea();
            GUILayout.BeginArea(new Rect(316f, 685f, 290f, 450f), GUI.skin.box);
            if (_runtimeLab == null)
            {
                if (GUILayout.Button("Open Action × KV runtime lab"))
                    OpenRuntimeBindingLab();
            }
            else
            {
                _runtimeLab.Draw();
                if (GUILayout.Button("Close runtime lab"))
                {
                    _runtimeLab.Dispose();
                    _runtimeLab = null;
                }
            }
            GUILayout.EndArea();
            GUI.EndScrollView();
        }

        private void ObserveAction(float progress)
        {
            _actionProgress = progress;
            _previewProgress = progress;
            _playback.Seek((float)_actionMap.SampleSeconds(progress));
            foreach (var marker in _actionMarkers.Advance(_actionSession, progress))
                _events += $" {marker.Id}";
        }

        private void EndAction()
        {
            _actionMarkers?.Cancel(_actionSession);
            _actionMarkers = null;
            _actionMap = null;
        }
    }
}

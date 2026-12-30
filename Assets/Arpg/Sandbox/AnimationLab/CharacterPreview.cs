using System;
using Arpg.Gameplay.Action;
using Arpg.Integration.ActionAnimation;
using Arpg.Presentation.Animation;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Arpg.Sandbox.Animation
{
    public sealed class CharacterPreview : IDisposable
    {
        private readonly CharacterActionPlayer _player;
        private readonly ActionClipDefinition _punch;
        private readonly ActionClipDefinition _jab;
        private readonly AvatarMask _upperBody;
        private bool _layered;
        private float _weight = 1;
        private long _active;
        private bool _queueJab;
        private bool _playing;
        private bool _smooth;
        private (float Speed, double Phase)? _resolvedMovement;

        public void SetSmoothTransitions(bool enabled)
        {
            _smooth = enabled;
            if (enabled)
                _player.ConfigureTransitions(.125f, .167f, .20f);
            else
                _player.ConfigureTransitions(0, 0, 0);
        }

        public Transform Actor => _player.transform;
        public float Speed { get; private set; }
        public double Phase { get; private set; }
        public string Motion { get; private set; } = "Gait";
        public string LastMarker { get; private set; } = "";

        private readonly bool _borrowed;
        private int _lastRouteTick = -1;

        // The route host must release its graph before lending this actor.
        internal CharacterPreview(CharacterActionPlayer actor, ActionClipDefinition first,
            ActionClipDefinition next, AvatarMask mask, float speed, double phase)
        {
            _player = actor;
            _punch = first;
            _jab = next;
            _upperBody = mask;
            _borrowed = true;
            if (!Sample(speed, phase))
                throw new InvalidOperationException("The actor cannot accept route playback.");
            _player.Finished += OnFinished;
            _player.Marker += OnMarker;
        }

        // Movement has already been applied. Keep receiving phase even during exclusive playback.
        internal void StepRoute(int tick, LocomotionRoute route, double seconds)
        {
            if (tick <= _lastRouteTick || tick != route.LastTick)
                throw new InvalidOperationException("Expected a new resolved route tick.");
            if (!(seconds > 0) || double.IsInfinity(seconds))
                throw new ArgumentOutOfRangeException(nameof(seconds));
            _lastRouteTick = tick;
            _resolvedMovement = Sample(route.Speed, route.Phase, seconds)
                ? null : (route.Speed, route.Phase);
            if (_active != 0)
                _player.Advance(_active, seconds);
        }

        internal CharacterPreview(Transform parent, CharacterActionPlayer prefab,
            ActionClipDefinition punch, ActionClipDefinition jab, AvatarMask upperBody)
        {
            _upperBody = upperBody;
            _punch = punch;
            _jab = jab;
            _player = Object.Instantiate(prefab, parent, false);
            Actor.localPosition = new Vector3(1.3f, 0, 0);
            Actor.localRotation = Quaternion.Euler(0, 135, 0);
            _player.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
            _player.Finished += OnFinished;
            _player.Marker += OnMarker;
            Sample(2f, 0d);
        }

        public bool Sample(float speed, double phase, double deltaSeconds = 0)
        {
            if (!_player.SampleLocomotionSpeed(speed, phase, deltaSeconds))
                return false;
            Speed = speed;
            Phase = phase - Math.Floor(phase);
            return true;
        }

        /// <summary>Play one sandbox tick from the displacement already resolved by the movement host.</summary>
        public void StepResolvedMovement(Vector3 displacement, double seconds, float metresPerCycle)
        {
            if (!(seconds > 0) || double.IsInfinity(seconds))
                throw new ArgumentOutOfRangeException(nameof(seconds));
            if (!(metresPerCycle > 0) || float.IsInfinity(metresPerCycle))
                throw new ArgumentOutOfRangeException(nameof(metresPerCycle));
            float distance = new Vector2(displacement.x, displacement.z).magnitude;
            float speed = (float)(distance / seconds);
            if (float.IsNaN(speed) || float.IsInfinity(speed))
                throw new ArgumentOutOfRangeException(nameof(displacement));
            double phase = (_resolvedMovement?.Phase ?? Phase) + distance / metresPerCycle;
            _resolvedMovement = Sample(speed, phase, seconds)
                ? null
                : (speed, phase - Math.Floor(phase));
            if (_active != 0)
                _player.Advance(_active, seconds);
        }

        public void ConfigureUpperBody(bool enabled, float weight)
        {
            if (_active != 0)
                throw new InvalidOperationException("Configure the layer before starting an action.");
            if (!(weight >= 0 && weight <= 1))
                throw new ArgumentOutOfRangeException(nameof(weight));
            _layered = enabled;
            _weight = weight;
        }

        private long Start(ActionClipDefinition action) => _layered
            ? _player.StartMaskedAction(action, _upperBody, _weight)
            : _player.StartAction(action);

        public bool Punch(bool followUp)
        {
            if (_active != 0)
                return false;
            LastMarker = "";
            SetSmoothTransitions(_smooth);
            _active = Start(_punch);
            Motion = "Punch";
            _queueJab = followUp;
            return true;
        }

        public bool Cancel() => _active != 0 && _player.Cancel(_active);

        private void OnMarker(long id, string cue) => LastMarker = cue;

        private void OnFinished(ActionClock.Snapshot result)
        {
            if (result.Id != _active) return;
            if (_queueJab && result.Status == ActionClock.State.Completed)
            {
                _queueJab = false;
                // Reach full weight before the short jab accelerates.
                if (_smooth)
                    _player.ConfigureTransitions(.07f, .167f, .20f);
                _active = Start(_jab);
                Motion = "Jab";
                return;
            }
            _active = 0;
            _queueJab = false;
            Motion = "Gait";
            if (_resolvedMovement is { } received)
            {
                _resolvedMovement = null;
                Sample(received.Speed, received.Phase);
            }
        }

        // One shared gait cycle per second for visual inspection, independent of root travel.
        public void Step(double seconds)
        {
            if (seconds < 0 || double.IsNaN(seconds) || double.IsInfinity(seconds))
                throw new ArgumentOutOfRangeException(nameof(seconds));
            if (_active == 0 || _layered)
                Sample(Speed, Phase + seconds, seconds);
            if (_active != 0)
                _player.Advance(_active, seconds);
        }

        internal void Tick(float seconds)
        {
            if (_playing)
                Step(seconds);
        }

        internal void Draw()
        {
            GUILayout.Label($"Character  /  {Motion}    Marker  {LastMarker}");
            bool smooth = GUILayout.Toggle(_smooth, "Blend action handoffs");
            if (smooth != _smooth)
                SetSmoothTransitions(smooth);
            GUI.enabled = _active == 0;
            _layered = GUILayout.Toggle(_layered, "Upper body only");
            if (_layered)
            {
                GUILayout.Label($"Target {_weight:P0}    Active {_player.ActionLayerWeight:P0}");
                _weight = GUILayout.HorizontalSlider(_weight, 0, 1);
            }
            GUI.enabled = _active == 0 || _layered;
            GUILayout.Label($"Speed    {Speed:F2} m/s");
            float speed = GUILayout.HorizontalSlider(Speed, 0f, 4f);
            GUILayout.Label($"Gait phase    {Phase:P1}");
            float phase = GUILayout.HorizontalSlider((float)Phase, 0f, 1f);
            if (speed != Speed || phase != (float)Phase)
            {
                _playing = false;
                Sample(speed, phase);
            }
            GUI.enabled = _active == 0;
            using (new GUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Punch"))
                    Punch(false);
                if (GUILayout.Button("Punch + Jab"))
                    Punch(true);
            }
            GUI.enabled = _active != 0;
            if (GUILayout.Button("Cancel"))
                Cancel();
            GUI.enabled = true;
            using (new GUILayout.HorizontalScope())
            {
                if (GUILayout.Button(_playing ? "Pause" : "Play"))
                    _playing = !_playing;
                if (GUILayout.Button("Step 1/24 s"))
                {
                    _playing = false;
                    Step(1d / 24);
                }
            }
        }

        public void Dispose()
        {
            if (!_player)
                return;
            _player.Finished -= OnFinished;
            _player.Marker -= OnMarker;
            if (_borrowed)
                return;
            _player.gameObject.SetActive(false);
            Object.Destroy(_player.gameObject);
        }
    }
}

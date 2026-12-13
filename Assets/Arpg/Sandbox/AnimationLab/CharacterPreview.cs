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
        private long _active;
        private bool _queueJab;
        private bool _playing;
        private bool _smooth;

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

        internal CharacterPreview(Transform parent, CharacterActionPlayer prefab,
            ActionClipDefinition punch, ActionClipDefinition jab)
        {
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

        public bool Punch(bool followUp)
        {
            if (_active != 0)
                return false;
            LastMarker = "";
            SetSmoothTransitions(_smooth);
            _active = _player.StartAction(_punch);
            Motion = "Punch";
            _queueJab = followUp;
            return true;
        }

        public bool Cancel() => _active != 0 && _player.Cancel(_active);

        private void OnMarker(long id, string cue) => LastMarker = cue;

        private void OnFinished(ActionClock.Snapshot result)
        {
            if (_queueJab && result.Status == ActionClock.State.Completed)
            {
                _queueJab = false;
                // Reach full weight before the short jab accelerates.
                if (_smooth)
                    _player.ConfigureTransitions(.07f, .167f, .20f);
                _active = _player.StartAction(_jab);
                Motion = "Jab";
                return;
            }
            _active = 0;
            _queueJab = false;
            Motion = "Gait";
        }

        // One shared gait cycle per second for visual inspection, independent of root travel.
        public void Step(double seconds)
        {
            if (seconds < 0 || double.IsNaN(seconds) || double.IsInfinity(seconds))
                throw new ArgumentOutOfRangeException(nameof(seconds));
            if (_active != 0)
                _player.Advance(_active, seconds);
            else
                Sample(Speed, Phase + seconds, seconds);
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
            GUILayout.Label($"Speed    {Speed:F2} m/s");
            GUI.enabled = _active == 0;
            float speed = GUILayout.HorizontalSlider(Speed, 0f, 4f);
            GUILayout.Label($"Gait phase    {Phase:P1}");
            float phase = GUILayout.HorizontalSlider((float)Phase, 0f, 1f);
            if (speed != Speed || phase != (float)Phase)
            {
                _playing = false;
                Sample(speed, phase);
            }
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
            _player.gameObject.SetActive(false);
            Object.Destroy(_player.gameObject);
        }
    }
}

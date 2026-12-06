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

        private ClipPlayback _playback;
        private bool _paused;
        private float _speed = 3f;
        private Vector2 _localVelocity;
        private bool _directionalBlend;

        private void OnEnable()
        {
            _playback = new ClipPlayback(_animator);
            _paused = true;
            _directionalBlend = false;
            _playback.Play(_rise);
        }

        private void Update()
        {
            if (!_paused)
                _playback.Advance(Time.deltaTime);
        }

        private void OnDisable()
        {
            _playback?.Dispose();
            _playback = null;
        }

        private void OnGUI()
        {
            if (_playback is null)
                return;

            GUILayout.BeginArea(new Rect(16, 16, 288, 440), GUI.skin.box);
            GUILayout.Label("KineVance Animation Lab");
            GUILayout.Label($"Clip time: {_playback.TimeSeconds:F2} / {_playback.DurationSeconds:F2} s");
            GUILayout.Label($"Marker local Y: {_marker.localPosition.y:F2}");

            if (GUILayout.Button("Play Rise"))
            {
                _directionalBlend = false;
                _playback.Play(_rise);
                _paused = false;
            }

            if (GUILayout.Button("Play Drop"))
            {
                _directionalBlend = false;
                _playback.Play(_drop);
                _paused = false;
            }

            if (GUILayout.Button(_paused ? "Resume" : "Pause"))
                _paused = !_paused;

            if (GUILayout.Button("CrossFade Rise (1 s)"))
            {
                _directionalBlend = false;
                _playback.CrossFade(_rise, 1f);
            }
            if (GUILayout.Button("CrossFade Drop (1 s)"))
            {
                _directionalBlend = false;
                _playback.CrossFade(_drop, 1f);
            }
            GUILayout.Label($"Mixer inputs: {_playback.InputCount}");

            if (GUILayout.Button("Step 0.25 s"))
            {
                _paused = true;
                _playback.Advance(0.25f);
            }

            GUILayout.Label($"Synthetic speed: {_speed:F2} m/s");
            float speed = GUILayout.HorizontalSlider(_speed, 0f, 5f);
            bool applySpeed = GUILayout.Button("Sample walk / run blend");
            if (speed != _speed || applySpeed)
            {
                _directionalBlend = false;
                _speed = speed;
                _playback.SetSpeedBlend(_rise, _drop, 2f, 4f, speed);
            }

            if (GUILayout.Button("Stop"))
            {
                _paused = true;
                _directionalBlend = false;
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
                _playback.SetDirectionalBlend(_rise, _drop, _rise, _drop, _rise, 4f, velocity);
                _directionalBlend = true;
            }
            if (_directionalBlend)
            {
                GUILayout.Label($"Idle {_playback.GetInputWeight(0):F2}");
                GUILayout.Label($"Forward {_playback.GetInputWeight(1):F2}  Back {_playback.GetInputWeight(2):F2}");
                GUILayout.Label($"Left {_playback.GetInputWeight(3):F2}  Right {_playback.GetInputWeight(4):F2}");
            }
            GUILayout.EndArea();
        }
    }
}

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

        private void OnEnable()
        {
            _playback = new ClipPlayback(_animator);
            _paused = true;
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

            GUILayout.BeginArea(new Rect(16, 16, 288, 350), GUI.skin.box);
            GUILayout.Label("KineVance Animation Lab");
            GUILayout.Label($"Clip time: {_playback.TimeSeconds:F2} / {_playback.DurationSeconds:F2} s");
            GUILayout.Label($"Marker local Y: {_marker.localPosition.y:F2}");

            if (GUILayout.Button("Play Rise"))
            {
                _playback.Play(_rise);
                _paused = false;
            }

            if (GUILayout.Button("Play Drop"))
            {
                _playback.Play(_drop);
                _paused = false;
            }

            if (GUILayout.Button(_paused ? "Resume" : "Pause"))
                _paused = !_paused;

            if (GUILayout.Button("CrossFade Rise (1 s)"))
                _playback.CrossFade(_rise, 1f);
            if (GUILayout.Button("CrossFade Drop (1 s)"))
                _playback.CrossFade(_drop, 1f);
            GUILayout.Label($"Mixer inputs: {_playback.InputCount}");

            if (GUILayout.Button("Step 0.25 s"))
            {
                _paused = true;
                _playback.Advance(0.25f);
            }

            if (GUILayout.Button("Stop"))
            {
                _paused = true;
                _playback.Stop();
            }

            GUILayout.EndArea();
        }
    }
}

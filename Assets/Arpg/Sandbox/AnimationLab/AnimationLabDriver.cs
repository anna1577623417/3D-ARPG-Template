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
        private ActionClipTimeMap _actionMap;
        private ActionMarkerCursor _actionMarkers;
        private long _actionSession;
        private float _actionProgress;
        private float _previewProgress;
        private string _events;

        private void OnEnable()
        {
            _playback = new ClipPlayback(_animator);
            _paused = true;
            _playback.Play(_rise);
        }

        private void Update()
        {
            if (!_paused && _actionMap == null)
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

            GUILayout.BeginArea(new Rect(16, 16, 288, 272), GUI.skin.box);
            GUILayout.Label("KineVance Animation Lab");
            GUILayout.Label($"Clip time: {_playback.TimeSeconds:F2} / {_playback.DurationSeconds:F2} s");
            GUILayout.Label($"Marker local Y: {_marker.localPosition.y:F2}");

            if (GUILayout.Button("Play Rise"))
            {
                EndAction();
                _playback.Play(_rise);
                _paused = false;
            }

            if (GUILayout.Button("Play Drop"))
            {
                EndAction();
                _playback.Play(_drop);
                _paused = false;
            }

            if (GUILayout.Button(_paused ? "Resume" : "Pause"))
                _paused = !_paused;

            if (GUILayout.Button("Step 0.25 s"))
            {
                _paused = true;
                if (_actionMap == null)
                    _playback.Advance(0.25f);
            }

            if (GUILayout.Button("Stop"))
            {
                _paused = true;
                EndAction();
                _playback.Stop();
            }

            GUILayout.EndArea();

            GUILayout.BeginArea(new Rect(316f, 16f, 290f, 240f), GUI.skin.box);
            GUILayout.Label("Action Time Lab");
            if (GUILayout.Button("Start / replay action"))
            {
                EndAction();
                _paused = true;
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
                    _actionMarkers.Cancel(_actionSession);
                    _events += " [cancelled]";
                    EndAction();
                }
                else
                {
                    GUILayout.Label($"Seek without markers: {_previewProgress:F2}");
                    float sample = GUILayout.HorizontalSlider(_previewProgress, 0f, 1f);
                    if (sample != _previewProgress)
                    {
                        _previewProgress = sample;
                        _playback.Seek((float)_actionMap.SampleSeconds(sample));
                    }
                    GUILayout.Label($"Action progress: {_actionProgress:F2}");
                }
            }

            GUILayout.Label("Markers: " + _events);
            GUILayout.EndArea();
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

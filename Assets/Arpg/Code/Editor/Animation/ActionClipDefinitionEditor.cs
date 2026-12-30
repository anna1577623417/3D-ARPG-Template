using System;
using Arpg.Presentation.Animation;
using UnityEditor;
using UnityEngine;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Arpg.EditMode.Tests.Animation")]

namespace Arpg.Editor.Animation
{
    [CustomEditor(typeof(ActionClipDefinition))]
    internal sealed class ActionClipDefinitionEditor : UnityEditor.Editor
    {
        private ClipPreviewSession _preview;
        private ActionClipTimeMap _map;
        private float _progress;
        private double _sourceQuery;
        private double _windowEnd;
        private int _exitChoice;
        private int _sampleHz = 60;
        private string[] _exitLabels;
        private string _lookupError;
        private (double Progress, string Id)[] _markers;
        private GameObject _previewModel;
        private string _previewError;

        private void OnEnable() => Undo.undoRedoPerformed += InvalidatePreview;

        private void OnDisable()
        {
            Undo.undoRedoPerformed -= InvalidatePreview;
            InvalidatePreview();
        }

        private void InvalidatePreview()
        {
            _preview?.Dispose();
            _preview = null;
            _previewError = null;
            _lookupError = null;
        }

        // Invert the exact playback map only on request. A held pose has no single cue time.
        internal static bool TryLocateSource(ActionClipTimeMap map, (double Progress, double Rate)[] rates,
            double seconds, out double progress, out string error)
        {
            progress = 0;
            if (!(seconds >= map.SampleSeconds(0) && seconds <= map.SampleSeconds(1)))
            {
                error = "Source time is outside the cropped clip.";
                return false;
            }

            for (int i = 1; i < rates.Length; i++)
            {
                if (rates[i - 1].Rate == 0 && rates[i].Rate == 0 &&
                    Math.Abs(map.SampleSeconds(rates[i].Progress) - seconds) <= 1e-9)
                {
                    error = "This pose is held. Choose an action progress within the hold manually.";
                    return false;
                }
            }

            error = null;
            if (seconds == map.SampleSeconds(0))
                return true;
            if (seconds == map.SampleSeconds(1))
            {
                progress = 1;
                return true;
            }

            double low = 0, high = 1;
            for (int i = 0; i < 52; i++)
            {
                double mid = (low + high) * .5;
                if (map.SampleSeconds(mid) < seconds)
                    low = mid;
                else
                    high = mid;
            }
            progress = high;
            return true;
        }

        // Runtime compares double progress against a stored float. Rounding a source cue up
        // can miss an exact tick. Bias only this explicit authoring operation by < 1 float ULP.
        internal static float MarkerProgress(double located)
        {
            if (!(located >= 0 && located <= 1))
                throw new ArgumentOutOfRangeException(nameof(located));
            float rounded = (float)located;
            if (located > 0 && rounded <= float.Epsilon)
                return float.Epsilon;
            return rounded > located
                ? BitConverter.Int32BitsToSingle(BitConverter.SingleToInt32Bits(rounded) - 1)
                : rounded;
        }

        internal static bool TrySetMarker(SerializedObject data, int index, double seconds, out string error)
        {
            return TryWriteSource(data, index, seconds, null, out error);
        }

        internal static bool TryWriteSource(SerializedObject data, int index, double seconds, double? endSeconds,
            out string error, int? exitIndex = null)
        {
            var action = (ActionClipDefinition)data.targetObject;
            var map = action.CreatePreviewMap();
            var rates = action.ReadRates();
            if (!TryLocateSource(map, rates, seconds, out var located, out error))
                return false;

            float proposed = MarkerProgress(located);
            var markers = data.FindProperty("_markers");
            int last = index;
            float end = proposed;
            if (endSeconds.HasValue)
            {
                last = exitIndex ?? index + 1;
                if (!TryLocateSource(map, rates, endSeconds.Value, out var exit, out error))
                    return false;
                end = MarkerProgress(exit);
                if (last <= index || last >= markers.arraySize || end <= proposed)
                {
                    error = "Choose two ordered markers and distinct increasing times after storage.";
                    return false;
                }
            }

            SerializedProperty At(int i) => markers.GetArrayElementAtIndex(i).FindPropertyRelative("Progress");
            if ((last > index + 1 && (proposed > At(index + 1).floatValue || end < At(last - 1).floatValue)) ||
                (index > 0 && proposed < At(index - 1).floatValue) ||
                (last + 1 < markers.arraySize && end > At(last + 1).floatValue))
            {
                error = "This change would reorder markers. Adjust the adjacent markers first.";
                return false;
            }

            // Validate both edges before the first edit. Apply once for a single Undo.
            At(index).floatValue = proposed;
            if (last != index)
                At(last).floatValue = end;
            data.ApplyModifiedProperties();
            return true;
        }

        // Absolute tick grid starting at zero. Compare progress in the same order as
        // ActionClock + ActionMarkerCursor. Ceil(duration * progress * hz) can disagree.
        internal static int? FirstMarkerTick(double duration, double progress, int hz)
        {
            if (hz <= 0 || !(duration > 0) || double.IsInfinity(duration) || !(progress >= 0 && progress <= 1))
                throw new ArgumentOutOfRangeException();
            if (progress == 0)
                return 0;
            int low = 0, high = int.MaxValue;
            if (high / (double)hz / duration < progress)
                return null;
            while (high - low > 1)
            {
                int mid = low + (high - low) / 2;
                if (mid / (double)hz / duration >= progress)
                    high = mid;
                else
                    low = mid;
            }
            return high;
        }

        public override void OnInspectorGUI()
        {
            if (DrawDefaultInspector())
                InvalidatePreview();
            var action = (ActionClipDefinition)target;
            EditorGUI.BeginChangeCheck();
            var model = (GameObject)EditorGUILayout.ObjectField("Preview model", _previewModel, typeof(GameObject), false);
            if (EditorGUI.EndChangeCheck())
            {
                _previewModel = model;
                InvalidatePreview();
            }
            if (_preview == null && GUILayout.Button("Preview action"))
            {
                try
                {
                    _map = action.CreatePreviewMap();
                    _markers = action.ReadMarkers();
                    _exitChoice = 0;
                    _exitLabels = new string[_markers.Length + 1];
                    _exitLabels[0] = "Next marker";
                    for (int i = 0; i < _markers.Length; i++)
                        _exitLabels[i + 1] = $"#{i + 1} {_markers[i].Id}";
                    _sourceQuery = _map.SampleSeconds(_progress);
                    _windowEnd = _map.SampleSeconds(1);
                    var source = _previewModel ? _previewModel :
                        AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GetAssetPath(action.Clip));
                    _preview = new ClipPreviewSession(action.Clip, source);
                    _previewError = null;
                }
                catch (Exception error)
                {
                    _previewError = error.Message;
                }
            }
            if (_previewError != null)
                EditorGUILayout.HelpBox(_previewError, MessageType.Error);
            if (_preview == null)
                return;
            EditorGUILayout.HelpBox("Markers use action progress. Seeking the source only moves the preview.", MessageType.Info);
            _sourceQuery = EditorGUILayout.DoubleField("Find source second", _sourceQuery);
            if (GUILayout.Button("Locate in action") &&
                TryLocateSource(_map, action.ReadRates(), _sourceQuery, out var located, out _lookupError))
                _progress = (float)located;
            if (_lookupError != null)
                EditorGUILayout.HelpBox(_lookupError, MessageType.Warning);
            EditorGUILayout.HelpBox("Set from source writes the source second above to one marker. It may round down by one float step. Recheck after editing rates or crop.", MessageType.Info);
            if (_markers.Length >= 2)
            {
                EditorGUILayout.HelpBox("Choose a later exit for overlapping windows. Only the two selected times change. Pairing is not saved.", MessageType.Info);
                _exitChoice = EditorGUILayout.Popup("Exit marker", _exitChoice, _exitLabels);
                _windowEnd = EditorGUILayout.DoubleField("Window end (source s)", _windowEnd);
            }
            if (_markers.Length > 0)
            {
                _sampleHz = Mathf.Clamp(EditorGUILayout.DelayedIntField("Sample grid (Hz)", _sampleHz), 1, 1000);
                EditorGUILayout.HelpBox("Estimate from tick 0 on an absolute time grid. Delay is relative to the stored marker. Accumulated or uneven steps can differ.", MessageType.Info);
            }
            for (int i = 0; i < _markers.Length; i++)
            {
                var marker = _markers[i];
                if (GUILayout.Button($"{marker.Id}   {marker.Progress:P2}   Action {marker.Progress * action.Duration:F3}s   Source {_map.SampleSeconds(marker.Progress):F3}s"))
                    _progress = (float)marker.Progress;
                var tick = FirstMarkerTick(action.Duration, marker.Progress, _sampleHz);
                if (tick.HasValue)
                {
                    double sampled = tick.Value / (double)_sampleHz;
                    double delayMs = Math.Max(0, sampled - marker.Progress * action.Duration) * 1000;
                    EditorGUILayout.LabelField($"Tick {tick.Value}   {sampled:F6} s   Delay {delayMs:F3} ms");
                }
                else
                    EditorGUILayout.LabelField("Outside supported tick range");
                bool single = GUILayout.Button($"Set {marker.Id} from source ({_sourceQuery:F6}s)");
                int last = _exitChoice == 0 ? i + 1 : _exitChoice - 1;
                bool pair = i < last && last < _markers.Length &&
                    GUILayout.Button($"Set pair #{i + 1}: {marker.Id} → #{last + 1} {_markers[last].Id}");
                if ((single || pair) &&
                    TryWriteSource(serializedObject, i, _sourceQuery, pair ? _windowEnd : (double?)null, out _lookupError, last))
                {
                    _markers = action.ReadMarkers();
                    _progress = (float)_markers[i].Progress;
                }
            }
            _progress = EditorGUILayout.Slider("Action progress", _progress, 0, 1);
            float seconds = (float)_map.SampleSeconds(_progress);
            EditorGUILayout.LabelField("Action seconds", (_progress * action.Duration).ToString("F3"));
            EditorGUILayout.LabelField("Source clip seconds", seconds.ToString("F3"));
            _preview.Seek(seconds);
            var rect = GUILayoutUtility.GetRect(160, 200, GUILayout.ExpandWidth(true));
            if (Event.current.type == EventType.Repaint)
                _preview.Draw(rect);
        }
    }
}

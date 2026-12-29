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
        private string _lookupError;
        private (double Progress, string Id)[] _markers;
        private GameObject _previewModel;
        private string _previewError;

        private void OnDisable()
        {
            _preview?.Dispose();
            _preview = null;
        }

        private void InvalidatePreview()
        {
            OnDisable();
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
                    _sourceQuery = _map.SampleSeconds(_progress);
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
            foreach (var marker in _markers)
            {
                if (GUILayout.Button($"{marker.Id}   {marker.Progress:P2}   Action {marker.Progress * action.Duration:F3}s   Source {_map.SampleSeconds(marker.Progress):F3}s"))
                    _progress = (float)marker.Progress;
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

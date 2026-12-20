using System;
using Arpg.Presentation.Animation;
using UnityEditor;
using UnityEngine;

namespace Arpg.Editor.Animation
{
    [CustomEditor(typeof(ActionClipDefinition))]
    internal sealed class ActionClipDefinitionEditor : UnityEditor.Editor
    {
        private ClipPreviewSession _preview;
        private ActionClipTimeMap _map;
        private float _progress;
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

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

        private void OnDisable()
        {
            _preview?.Dispose();
            _preview = null;
        }

        public override void OnInspectorGUI()
        {
            if (DrawDefaultInspector())
                OnDisable();
            var action = (ActionClipDefinition)target;
            if (_preview == null && GUILayout.Button("Preview action"))
            {
                try
                {
                    _map = action.CreatePreviewMap();
                    var source = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GetAssetPath(action.Clip));
                    _preview = new ClipPreviewSession(action.Clip, source);
                }
                catch (Exception error)
                {
                    EditorGUILayout.HelpBox(error.Message, MessageType.Error);
                }
            }
            if (_preview == null)
                return;
            _progress = EditorGUILayout.Slider("Action progress", _progress, 0, 1);
            float seconds = (float)_map.SampleSeconds(_progress);
            EditorGUILayout.LabelField("Clip seconds", seconds.ToString("F3"));
            _preview.Seek(seconds);
            var rect = GUILayoutUtility.GetRect(160, 200, GUILayout.ExpandWidth(true));
            if (Event.current.type == EventType.Repaint)
                _preview.Draw(rect);
        }
    }
}

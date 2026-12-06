using System;
using UnityEditor;
using UnityEngine;

namespace Arpg.Editor.Animation
{
    internal sealed class ClipPreviewWindow : EditorWindow
    {
        [SerializeField] private AnimationClip _clip;
        private ClipPreviewSession _session;
        private float _time;
        private string _error;

        [MenuItem("Tools/ARPG/Animation/Clip Preview")]
        private static void Open() => GetWindow<ClipPreviewWindow>("KV Clip Preview");

        private void OnEnable()
        {
            AssemblyReloadEvents.beforeAssemblyReload += Release;
            SelectClip(_clip);
        }

        private void OnDisable()
        {
            AssemblyReloadEvents.beforeAssemblyReload -= Release;
            Release();
        }

        private void OnGUI()
        {
            var selected = (AnimationClip)EditorGUILayout.ObjectField("Animation Clip", _clip, typeof(AnimationClip), false);
            if (selected != _clip)
                SelectClip(selected);

            if (_error != null)
                EditorGUILayout.HelpBox(_error, MessageType.Error);
            if (_session == null)
                return;

            float time = EditorGUILayout.Slider("Time (s)", _time, 0f, _session.DurationSeconds);
            if (time != _time)
            {
                _session.Seek(time);
                _time = time;
            }
            EditorGUILayout.LabelField("Marker local position", _session.MarkerPosition.ToString("F3"));
            var rect = GUILayoutUtility.GetRect(100f, 160f, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            if (Event.current.type == EventType.Repaint)
                _session.Draw(rect);
        }

        private void SelectClip(AnimationClip clip)
        {
            Release();
            _clip = clip;
            _time = 0f;
            _error = null;
            if (!clip)
                return;

            try
            {
                _session = new ClipPreviewSession(clip);
            }
            catch (Exception error)
            {
                _error = error.Message;
                Debug.LogException(error);
            }
        }

        private void Release()
        {
            _session?.Dispose();
            _session = null;
        }
    }
}

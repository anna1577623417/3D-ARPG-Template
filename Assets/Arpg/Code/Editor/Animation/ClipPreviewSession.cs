using System;
using Arpg.Presentation.Animation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Arpg.Editor.Animation
{
    /// <summary>Owns the synthetic Marker rig, renderer and sampler used by the preview window.</summary>
    public sealed class ClipPreviewSession : IDisposable
    {
        private PreviewRenderUtility _preview;
        private GameObject _rig;
        private Transform _marker;
        private ClipPlayback _playback;

        public ClipPreviewSession(AnimationClip clip)
        {
            try
            {
                _preview = new PreviewRenderUtility();
                var camera = _preview.camera;
                var scene = camera.gameObject.scene;
                if (!EditorSceneManager.IsPreviewScene(scene))
                    throw new InvalidOperationException("Expected the camera to belong to an isolated preview scene.");

                _rig = ObjectFactory.CreateGameObject(scene, HideFlags.HideAndDontSave, "KineVance Preview Rig", typeof(Animator));
                var marker = ObjectFactory.CreateGameObject(scene, HideFlags.HideAndDontSave, "Marker",
                    typeof(MeshFilter), typeof(MeshRenderer));
                _marker = marker.transform;
                _marker.SetParent(_rig.transform, false);
                marker.GetComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
                marker.GetComponent<MeshRenderer>().sharedMaterial =
                    AssetDatabase.GetBuiltinExtraResource<Material>("Default-Material.mat");

                var animator = _rig.GetComponent<Animator>();
                animator.applyRootMotion = false;
                animator.fireEvents = false;
                _playback = new ClipPlayback(animator);
                _playback.Play(clip);

                camera.orthographic = true;
                camera.orthographicSize = 2.75f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.12f, 0.18f, 0.28f);
                camera.transform.SetPositionAndRotation(new Vector3(0f, 2f, -9f), Quaternion.identity);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public Scene Scene => _rig.scene;
        public Vector3 MarkerPosition => _marker.localPosition;
        public float DurationSeconds => _playback.DurationSeconds;

        public void Seek(float seconds)
        {
            if (_playback == null)
                throw new ObjectDisposedException(nameof(ClipPreviewSession));
            _playback.Seek(seconds);
        }

        internal void Draw(Rect rect)
        {
            _preview.BeginPreview(rect, GUIStyle.none);
            try
            {
                _preview.Render(allowScriptableRenderPipeline: true);
            }
            finally
            {
                _preview.EndAndDrawPreview(rect);
            }
        }

        public void Dispose()
        {
            _playback?.Dispose();
            _playback = null;
            if (_rig)
                Object.DestroyImmediate(_rig);
            _rig = null;
            _preview?.Cleanup();
            _preview = null;
        }
    }
}

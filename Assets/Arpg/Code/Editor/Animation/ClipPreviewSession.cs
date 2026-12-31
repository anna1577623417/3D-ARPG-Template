using System;
using Arpg.Presentation.Animation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Arpg.Editor.Animation
{
    /// <summary>Owns the isolated rig, renderer and sampler used by the preview window.</summary>
    public sealed class ClipPreviewSession : IDisposable
    {
        private const string RigAssetGuid = "eebe492e5ce3f873b9c26512630590fd";
        private PreviewRenderUtility _preview;
        private GameObject _rig;
        private Transform _marker;
        private ClipPlayback _playback;

        public ClipPreviewSession(AnimationClip clip, GameObject model = null)
        {
            if (!clip)
                throw new ArgumentNullException(nameof(clip));

            if (clip.humanMotion && !model)
                throw new ArgumentException("Select a preview model with a valid Humanoid Avatar.", nameof(model));

            var prefab = model ? model : AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(RigAssetGuid));
            if (!prefab)
                throw new InvalidOperationException("The KineVance preview rig asset is missing.");

            try
            {
                _preview = new PreviewRenderUtility();
                var camera = _preview.camera;
                var scene = camera.gameObject.scene;
                if (!EditorSceneManager.IsPreviewScene(scene))
                    throw new InvalidOperationException("Expected the camera to belong to an isolated preview scene.");

                _rig = _preview.InstantiatePrefabInScene(prefab);
                if (!_rig || _rig.scene != scene)
                    throw new InvalidOperationException("The preview rig could not be instantiated in the preview scene.");
                _marker = model ? _rig.transform : _rig.transform.Find("Marker");

                var animator = _rig.GetComponent<Animator>();
                if (!animator)
                    throw new ArgumentException("The preview model needs a root Animator.", nameof(model));
                if (clip.humanMotion && (!animator.avatar || !animator.avatar.isValid || !animator.avatar.isHuman))
                    throw new ArgumentException("Select a preview model with a valid Humanoid Avatar.", nameof(model));
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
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

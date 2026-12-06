using System;
using Arpg.Editor.Animation;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Arpg.Tests.Animation
{
    public class ClipPreviewSessionTests
    {
        private AnimationClip _clip;

        [SetUp]
        public void SetUp()
        {
            _clip = new AnimationClip();
            var binding = EditorCurveBinding.FloatCurve("Marker", typeof(Transform), "m_LocalPosition.y");
            AnimationUtility.SetEditorCurve(_clip, binding, AnimationCurve.Linear(0f, 0f, 1f, 2f));
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_clip);

        [Test]
        public void Seek_WhenDraggedForwardAndBackward_SamplesActualMarkerPose()
        {
            using var preview = new ClipPreviewSession(_clip);
            Assert.That(preview.MarkerPosition.y, Is.EqualTo(0f).Within(0.001f));
            preview.Seek(0.5f);
            Assert.That(preview.MarkerPosition.y, Is.EqualTo(1f).Within(0.001f));
            preview.Seek(1f);
            Assert.That(preview.MarkerPosition.y, Is.EqualTo(2f).Within(0.001f));
            preview.Seek(0.25f);
            Assert.That(preview.MarkerPosition.y, Is.EqualTo(0.5f).Within(0.001f));
        }

        [Test]
        public void Preview_WhenRepeatedAndRejected_ReleasesScenesAndPreservesActiveScene()
        {
            var active = SceneManager.GetActiveScene();
            int rootCount = active.rootCount;
            bool wasDirty = active.isDirty;
            int previewCount = EditorSceneManager.previewSceneCount;

            for (int i = 0; i < 2; i++)
            {
                using (var preview = new ClipPreviewSession(_clip))
                {
                    Assert.That(EditorSceneManager.IsPreviewScene(preview.Scene), Is.True);
                    Assert.That(SceneManager.GetActiveScene(), Is.EqualTo(active));
                    Assert.That(active.rootCount, Is.EqualTo(rootCount));
                    Assert.That(active.isDirty, Is.EqualTo(wasDirty));
                }
                Assert.That(EditorSceneManager.previewSceneCount, Is.EqualTo(previewCount));
            }

            Assert.Throws<ArgumentNullException>(() => new ClipPreviewSession(null));
            var emptyClip = new AnimationClip();
            try
            {
                Assert.Throws<ArgumentException>(() => new ClipPreviewSession(emptyClip));
            }
            finally
            {
                Object.DestroyImmediate(emptyClip);
            }
            Assert.That(EditorSceneManager.previewSceneCount, Is.EqualTo(previewCount));
            Assert.That(SceneManager.GetActiveScene(), Is.EqualTo(active));
            Assert.That(active.rootCount, Is.EqualTo(rootCount));
            Assert.That(active.isDirty, Is.EqualTo(wasDirty));
        }
    }
}

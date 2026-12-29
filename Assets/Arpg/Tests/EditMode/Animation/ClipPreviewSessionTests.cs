using System;
using System.Linq;
using Arpg.Presentation.Animation;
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

        [TestCase(.5, 0)]
        [TestCase(1, 2d / 3)]
        [TestCase(1.5, 1)]
        public void LocateSource_WhenWarped_InvertsCroppedPreview(double source, double expected)
        {
            var rates = new[] { (0d, .25), (1d, 1.75) };
            var map = new ActionClipTimeMap(2, .25, .75, rates);
            Assert.That(ActionClipDefinitionEditor.TryLocateSource(map, rates, source, out var progress, out var error),
                Is.True, error);
            Assert.That(progress, Is.EqualTo(expected).Within(1e-10));
            Assert.That(map.SampleSeconds(progress), Is.EqualTo(source).Within(1e-10));
        }

        [TestCase(.49)]
        [TestCase(1)]
        [TestCase(1.51)]
        [TestCase(double.NaN)]
        public void LocateSource_WhenOutsideCropOrOnHold_RequiresManualChoice(double source)
        {
            var rates = new[] { (0d, 1d), (.25, 0d), (.75, 0d), (1d, 1d) };
            var map = new ActionClipTimeMap(2, .25, .75, rates);
            Assert.That(ActionClipDefinitionEditor.TryLocateSource(map, rates, source, out _, out var error), Is.False);
            Assert.That(error, Is.Not.Empty);
        }

        [Test]
        public void QuickJab_WhenPreviewed_SamplesCroppedWarpedPoseInIsolatedScene()
        {
            const string path = "Assets/Arpg/Content/Characters/RobotExpressive/SO_QuickJab.asset";
            var action = AssetDatabase.LoadAssetAtPath<ActionClipDefinition>(path);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GetAssetPath(action.Clip));
            var map = action.CreatePreviewMap();
            Assert.That(map.SampleSeconds(0), Is.EqualTo(.1 * action.Clip.length).Within(.0001));
            Assert.That(map.SampleSeconds(1), Is.EqualTo(.65 * action.Clip.length).Within(.0001));
            using var session = new ClipPreviewSession(action.Clip, model);
            var arm = session.Scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<Transform>())
                .Single(t => t.name == "UpperArm.R");
            session.Seek((float)map.SampleSeconds(0));
            var first = arm.localRotation;
            session.Seek((float)map.SampleSeconds(.5));
            Assert.That(Quaternion.Angle(first, arm.localRotation), Is.GreaterThan(1));
            session.Seek((float)map.SampleSeconds(0));
            Assert.That(Quaternion.Angle(first, arm.localRotation), Is.LessThan(.1f));
        }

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

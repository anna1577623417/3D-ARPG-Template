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

        [TestCase(.6, .6, 50, 18)]
        [TestCase((double).6f, .6, 50, 19)]
        [TestCase(.6, (double).6f, 50, 19)]
        [TestCase((double).4666667f, .25, 60, 8)]
        [TestCase((double).4666667f, .75, 60, 22)]
        [TestCase(14d / 30, .25, 60, 7)]
        [TestCase(1, 0, 30, 0)]
        [TestCase((double).6f, 1, 60, 37)]
        public void FirstMarkerTick_UsesStoredThresholdAndAbsoluteTime(double duration, double progress, int hz, int expected)
        {
            Assert.That(ActionClipDefinitionEditor.FirstMarkerTick(duration, progress, hz), Is.EqualTo(expected));
            var cursor = new ActionMarkerCursor(new[] { (progress, "probe") });
            long id = cursor.Restart();
            for (int i = 0; i <= expected; i++)
                Assert.That(cursor.Advance(id, Math.Min(1, i / (double)hz / duration)).Length,
                    Is.EqualTo(i == expected ? 1 : 0));
        }

        [Test]
        public void FirstMarkerTick_RejectsInvalidGridAndHandlesOutOfRangeTimes()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => ActionClipDefinitionEditor.FirstMarkerTick(1, .5, 0));
            Assert.That(ActionClipDefinitionEditor.FirstMarkerTick(float.MaxValue, 1, 60), Is.Null);
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void MarkerProgress_WhenWarpedPeakFallsOnTick_DeliversAtThatTick(int hz)
        {
            var rates = new[] { (0d, .25), (1d, 1.75) };
            var map = new ActionClipTimeMap(1, 0, 1, rates);
            Assert.That(ActionClipDefinitionEditor.TryLocateSource(map, rates, .5, out var located, out _), Is.True);
            double marker = ActionClipDefinitionEditor.MarkerProgress(located);
            var cursor = new ActionMarkerCursor(new[] { (marker, "peak") });
            long session = cursor.Restart();
            int delivered = -1;
            for (int i = 0; i <= hz; i++)
            {
                if (cursor.Advance(session, i / (double)hz).Length == 0)
                    continue;
                Assert.That(delivered, Is.EqualTo(-1));
                delivered = i;
            }
            Assert.That(delivered, Is.EqualTo(hz * 2 / 3));
        }

        [Test]
        public void MarkerProgress_WhenRounding_UsesAdjacentFloatAndPreservesEndpoints()
        {
            Assert.That(ActionClipDefinitionEditor.MarkerProgress(0), Is.Zero);
            Assert.That(ActionClipDefinitionEditor.MarkerProgress(1), Is.EqualTo(1));
            Assert.That(ActionClipDefinitionEditor.MarkerProgress(double.Epsilon), Is.GreaterThan(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => ActionClipDefinitionEditor.MarkerProgress(double.NaN));
            for (int i = 1; i < 1000; i++)
            {
                double time = i / 1000d;
                float saved = ActionClipDefinitionEditor.MarkerProgress(time);
                Assert.That(saved, Is.LessThanOrEqualTo(time));
                Assert.That(BitConverter.Int32BitsToSingle(BitConverter.SingleToInt32Bits(saved) + 1),
                    Is.GreaterThan(time));
            }
        }

        [Test]
        public void SetMarker_WhenSourceIsCropped_RejectsReorderingAndSupportsUndo()
        {
            var action = ScriptableObject.CreateInstance<ActionClipDefinition>();
            try
            {
                using var data = new SerializedObject(action);
                data.FindProperty("_clip").objectReferenceValue = _clip;
                data.FindProperty("_from").floatValue = .25f;
                data.FindProperty("_to").floatValue = .75f;
                var cues = data.FindProperty("_markers");
                cues.arraySize = 2;
                for (int i = 0; i < 2; i++)
                {
                    var cue = cues.GetArrayElementAtIndex(i);
                    cue.FindPropertyRelative("Id").stringValue = "cue" + i;
                    cue.FindPropertyRelative("Progress").floatValue = i == 0 ? .25f : .75f;
                }
                data.ApplyModifiedPropertiesWithoutUndo();
                Assert.That(ActionClipDefinitionEditor.TrySetMarker(data, 0, .8, out _), Is.False);
                Assert.That(ActionClipDefinitionEditor.TrySetMarker(data, 0, .75, out _), Is.False);
                Assert.That(ActionClipDefinitionEditor.TrySetMarker(data, 1, .25, out _), Is.False);
                Assert.That(action.ReadMarkers()[0].Progress, Is.EqualTo(.25));
                Assert.That(action.ReadMarkers()[1].Progress, Is.EqualTo(.75));
                Undo.IncrementCurrentGroup();
                Assert.That(ActionClipDefinitionEditor.TrySetMarker(data, 0, .5, out var error), Is.True, error);
                Assert.That(action.ReadMarkers()[0].Progress, Is.EqualTo(.5));
                Undo.FlushUndoRecordObjects();
                Undo.PerformUndo();
                Assert.That(action.ReadMarkers()[0].Progress, Is.EqualTo(.25));
            }
            finally
            {
                Undo.ClearUndo(action);
                Object.DestroyImmediate(action);
            }
        }

        [Test]
        public void Window_WhenWarped_WritesBothOrNeitherAndUndoesTogether()
        {
            var action = ScriptableObject.CreateInstance<ActionClipDefinition>();
            try
            {
                using var data = new SerializedObject(action);
                data.FindProperty("_clip").objectReferenceValue = _clip;
                data.FindProperty("_from").floatValue = .25f;
                data.FindProperty("_to").floatValue = .75f;
                var rates = data.FindProperty("_rates");
                rates.GetArrayElementAtIndex(0).FindPropertyRelative("Rate").floatValue = .25f;
                rates.GetArrayElementAtIndex(1).FindPropertyRelative("Rate").floatValue = 1.75f;
                var cues = data.FindProperty("_markers");
                cues.arraySize = 4;
                for (int i = 0; i < 4; i++)
                {
                    var item = cues.GetArrayElementAtIndex(i);
                    item.FindPropertyRelative("Id").stringValue = "edge" + i;
                    item.FindPropertyRelative("Progress").floatValue = (i + 1) * .2f;
                }
                data.ApplyModifiedPropertiesWithoutUndo();
                var original = action.ReadMarkers();
                var map = action.CreatePreviewMap();
                bool Set(double a, double b) =>
                    ActionClipDefinitionEditor.TryWriteSource(data, 1, a, b, out _);
                Assert.That(Set(.4, .8), Is.False);
                Assert.That(Set(.5, .4), Is.False);
                Assert.That(Set(.4, .4 + 1e-12), Is.False);
                Assert.That(Set(.25, .5), Is.False);
                Assert.That(Set(.4, .75), Is.False);
                Assert.That(data.hasModifiedProperties, Is.False);
                CollectionAssert.AreEqual(original, action.ReadMarkers());
                Undo.IncrementCurrentGroup();
                Assert.That(Set(.4, .5), Is.True);
                var updated = action.ReadMarkers();
                Assert.That(updated[0], Is.EqualTo(original[0]));
                Assert.That(updated[3], Is.EqualTo(original[3]));
                Assert.That(map.SampleSeconds(updated[1].Progress), Is.EqualTo(.4).Within(1e-7));
                Assert.That(map.SampleSeconds(updated[2].Progress), Is.EqualTo(.5).Within(1e-7));
                Undo.FlushUndoRecordObjects();
                Undo.PerformUndo();
                CollectionAssert.AreEqual(original, action.ReadMarkers());
            }
            finally
            {
                Undo.ClearUndo(action);
                Object.DestroyImmediate(action);
            }
        }

        [Test]
        public void Window_WhenEdgesInterleave_WritesOnlySelectedPairAndRejectsCrossing()
        {
            var action = ScriptableObject.CreateInstance<ActionClipDefinition>();
            try
            {
                using var data = new SerializedObject(action);
                data.FindProperty("_clip").objectReferenceValue = _clip;
                var cues = data.FindProperty("_markers");
                cues.arraySize = 4;
                var names = new[] { "attack+", "input+", "attack-", "input-" };
                for (int i = 0; i < names.Length; i++)
                {
                    var item = cues.GetArrayElementAtIndex(i);
                    item.FindPropertyRelative("Id").stringValue = names[i];
                    item.FindPropertyRelative("Progress").floatValue = (i + 1) * .2f;
                }
                data.ApplyModifiedPropertiesWithoutUndo();
                bool Pair(int start, int end, double a, double b) =>
                    ActionClipDefinitionEditor.TryWriteSource(data, start, a, b, out _, end);
                var initial = action.ReadMarkers();
                Assert.That(Pair(0, 2, .45, .7), Is.False);
                Assert.That(Pair(0, 2, .1, .35), Is.False);
                Assert.That(Pair(1, 0, .25, .7), Is.False);
                Assert.That(Pair(1, 4, .25, .7), Is.False);
                Assert.That(data.hasModifiedProperties, Is.False);
                CollectionAssert.AreEqual(initial, action.ReadMarkers());
                Assert.That(Pair(0, 2, .125, .625), Is.True);
                Assert.That(action.ReadMarkers()[1], Is.EqualTo(initial[1]));
                Assert.That(action.ReadMarkers()[3], Is.EqualTo(initial[3]));
                Assert.That(Pair(1, 3, .375, .875), Is.True);
                CollectionAssert.AreEqual(names, action.ReadMarkers().Select(m => m.Id));
                CollectionAssert.AreEqual(new[] { .125, .375, .625, .875 }, action.ReadMarkers().Select(m => m.Progress));
            }
            finally
            {
                Undo.ClearUndo(action);
                Object.DestroyImmediate(action);
            }
        }

        [TestCase(0)]
        [TestCase(1)]
        public void LocateSource_WhenHoldTouchesCropBoundary_RejectsAmbiguity(int endpoint)
        {
            var rates = endpoint == 0
                ? new[] { (0d, 0d), (.5, 0d), (1d, 1d) }
                : new[] { (0d, 1d), (.5, 0d), (1d, 0d) };
            var map = new ActionClipTimeMap(1, .25, .75, rates);
            Assert.That(ActionClipDefinitionEditor.TryLocateSource(map, rates, map.SampleSeconds(endpoint),
                out _, out var error), Is.False);
            StringAssert.Contains("held", error);
        }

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

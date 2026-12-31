#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using Arpg.Gameplay.Action;
using Arpg.Integration.ActionAnimation;
using Arpg.Presentation.Animation;
using Arpg.Sandbox.Animation;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.Animations;
using UnityEngine.Playables;
using Object = UnityEngine.Object;

namespace Arpg.Tests.Animation
{
    public partial class ClipPlaybackTests
    {
        private const string LabPath = "Assets/Arpg/Sandbox/AnimationLab/";
        private GameObject _target;
        private Animator _animator;
        private Transform _marker;
        private AnimationClip _first;
        private AnimationClip _second;
        private AnimationClip _third;
        private ClipPlayback _playback;
        private Scene _labScene;

        internal static void EnableSmoothBlendCurve(ClipPlayback instance)
        {
            var property = typeof(ClipPlayback).GetProperty("SmoothPoseFadeExperiment",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.That(property, Is.Not.Null);
            property.SetValue(instance, true);
        }

        [TestCase(false, 1f, 3f)]
        [TestCase(true, .625f, 3.375f)]
        public void BlendCurveTracksFrozenSourcesWithoutAdvancingClip(bool smooth, float quarter, float threeQuarters)
        {
            if (smooth)
                EnableSmoothBlendCurve(_playback);
            _playback.Play(_first);
            _playback.PlayFromCurrentPose(_second, .125f);
            AssertPoseY(0);
            _playback.AdvancePoseFade(.03125);
            AssertPoseY(quarter);
            _playback.AdvancePoseFade(0);
            AssertPoseY(quarter);
            _playback.AdvancePoseFade(.03125);
            AssertPoseY(2);
            _playback.AdvancePoseFade(.03125);
            AssertPoseY(threeQuarters);
            _playback.AdvancePoseFade(.0625);
            AssertPoseY(4);
            Assert.That(_playback.TimeSeconds, Is.Zero);
        }

        [Test]
        public void BlendCurveRebasesFromVisiblePoseWithoutExtendingOlderSource()
        {
            EnableSmoothBlendCurve(_playback);
            _playback.Play(_second);
            _playback.PlayFromCurrentPose(_first, .125f);
            _playback.AdvancePoseFade(.0625);
            AssertPoseY(2);
            _playback.PlayFromCurrentPose(_first, .125f);
            AssertPoseY(2);
            _playback.AdvancePoseFade(.03125);
            AssertPoseY(1);
            _playback.AdvancePoseFade(.03125);
            AssertPoseY(0);
            _playback.AdvancePoseFade(.125);
            AssertPoseY(0);
        }

        [SetUp]
        public void SetUp()
        {
            _first = AssetDatabase.LoadAssetAtPath<AnimationClip>(LabPath + "ANIM_MarkerRise.anim");
            _second = AssetDatabase.LoadAssetAtPath<AnimationClip>(LabPath + "ANIM_MarkerDrop.anim");
            Assert.That(_first, Is.Not.Null);
            Assert.That(_second, Is.Not.Null);
            _target = new GameObject("Test Animator", typeof(Animator));
            _animator = _target.GetComponent<Animator>();
            _marker = new GameObject("Marker").transform;
            _marker.SetParent(_target.transform, false);
            _playback = new ClipPlayback(_animator);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            _playback?.Dispose();
            if (_third)
                Object.Destroy(_third);
            if (_target)
                Object.Destroy(_target);
            if (_labScene.IsValid() && _labScene.isLoaded)
                yield return SceneManager.UnloadSceneAsync(_labScene);
            yield return null;
        }

        [Test]
        public void MarkedPlayback_WhenSpeedChanges_ScalesPoseAndMarkerTimeTogether()
        {
            using var player = new MarkedClipPlayer(_animator);
            var markers = new[] { (.5d, "middle"), (1d, "end") };
            var cues = new List<string>();
            var handle = player.Play(_first, 0, markers);
            Assert.That(player.SetSpeed(handle, 0.5f), Is.True);
            Assert.That(player.Advance(handle, 0.5f, cues), Is.True);
            AssertPoseY(.5f);
            Assert.That(player.SetSpeed(handle, 0), Is.True);
            player.Advance(handle, 10, cues);
            AssertPoseY(.5f);
            Assert.That(cues, Is.Empty);
            Assert.That(player.SetSpeed(handle, 2), Is.True);
            Assert.Throws<ArgumentOutOfRangeException>(() => player.SetSpeed(handle, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => player.Advance(handle, float.MaxValue, cues));
            player.Advance(handle, .125f, cues);
            AssertPoseY(1);
            CollectionAssert.AreEqual(new[] { "middle" }, cues);

            var next = player.Play(_first, 0, markers);
            Assert.That(player.SetSpeed(handle, 0), Is.False);
            player.Advance(next, .25f, cues);
            AssertPoseY(.5f);
            player.Advance(next, .75f, cues);
            CollectionAssert.AreEqual(new[] { "middle", "middle", "end" }, cues);
        }

        [Test]
        public void Advance_WhenClipIsBound_SamplesAndHoldsEndPose()
        {
            _playback.Play(_first);
            AssertPoseY(0f);

            _playback.Advance(0.25f);
            AssertPoseY(0.5f);
            Assert.That(_playback.TimeSeconds, Is.EqualTo(0.25f).Within(0.001f));

            _playback.Advance(5f);
            AssertPoseY(2f);
            Assert.That(_playback.TimeSeconds, Is.EqualTo(_playback.DurationSeconds));
            Assert.That(_playback.HasClip, Is.True);
        }

        [Test]
        public void Play_WhenReplacedOrRestarted_SamplesNewClipFromZero()
        {
            _playback.Play(_first);
            _playback.Advance(0.75f);
            AssertPoseY(1.5f);

            _playback.Play(_second);
            AssertPoseY(4f);
            _playback.Advance(0.5f);
            AssertPoseY(3f);

            _playback.Play(_second);
            AssertPoseY(4f);
            Assert.That(_playback.TimeSeconds, Is.Zero);
        }

        [Test]
        public void Play_WhenRejected_PreservesActiveClip()
        {
            _playback.Play(_first);
            _playback.Advance(0.25f);

            Assert.Throws<ArgumentNullException>(() => _playback.Play(null));
            _playback.Advance(0.25f);
            AssertPoseY(1f);
            Assert.That(_playback.HasClip, Is.True);
        }

        [UnityTest]
        public IEnumerator Stop_WhenActive_UnbindsAndAllowsImmediateReplay()
        {
            _playback.Play(_first);
            Assert.That(_animator.hasBoundPlayables, Is.True);

            _playback.Stop();
            _playback.Stop();
            Assert.That(_playback.HasClip, Is.False);
            Assert.That(_playback.TimeSeconds, Is.Zero);
            _playback.Play(_second);
            AssertPoseY(4f);

            _playback.Dispose();
            yield return null;
            Assert.That(_animator.hasBoundPlayables, Is.False);
        }

        [Test]
        public void PlayFromCurrentPose_WhenEnabled_RetainsSourceThenReachesSameTargetAsCut()
        {
            _playback.Play(_first);
            _playback.Seek(.25f);
            _playback.PlayFromCurrentPose(_second, 0);
            AssertPoseY(4);

            _playback.Play(_first);
            _playback.Seek(.25f);
            _playback.PlayFromCurrentPose(_second, .15f);
            AssertPoseY(.5f);
            _playback.AdvancePoseFade(.075);
            AssertPoseY(2.25f);
            _playback.AdvancePoseFade(.08);
            AssertPoseY(4);
        }

        [UnityTest]
        public IEnumerator CharacterPreview_WhenActionCompletes_UsesLatestResolvedMovement() =>
            CheckResolvedMovement(false);

        [UnityTest]
        public IEnumerator CharacterPreview_WhenActionIsCancelled_UsesLatestResolvedMovement() =>
            CheckResolvedMovement(true);

        // Engine capability probe only. ClipPlayback still exposes a single masked overlay.
        [TestCase(0f)]
        [TestCase(.5f)]
        [TestCase(1f)]
        public void ThreeLayerProbe_AddsDeltaAboveOverrideAndReleasesOutput(float weight)
        {
            _playback.Dispose();
            var graph = PlayableGraph.Create("Three layer probe");
            try
            {
                graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                var mixer = AnimationLayerMixerPlayable.Create(graph, 3);
                for (int i = 0; i < 3; i++)
                {
                    var input = AnimationClipPlayable.Create(graph, i == 1 ? _second : _first);
                    input.SetSpeed(0);
                    input.SetTime(.5);
                    graph.Connect(input, 0, mixer, i);
                }
                mixer.SetLayerAdditive(2, true);
                mixer.SetInputWeight(0, 1);
                mixer.SetInputWeight(1, 1);
                mixer.SetInputWeight(2, weight);
                var output = AnimationPlayableOutput.Create(graph, "Pose", _animator);
                output.SetSourcePlayable(mixer);
                graph.Play();
                graph.Evaluate(0);
                AssertPoseY(3 + weight);
                mixer.SetInputWeight(2, 0);
                graph.Evaluate(0);
                AssertPoseY(3);
                mixer.SetInputWeight(1, 0);
                graph.Evaluate(0);
                AssertPoseY(1);
                output.SetTarget(null);
            }
            finally
            {
                graph.Destroy();
            }
            Assert.IsFalse(_animator.hasBoundPlayables);
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(4)]
        public void PoseCadence_ReturnSeeksLivePoseWithoutStoppingAction(int stride)
        {
            var cadence = new PoseCadence(stride, 0, 2);
            var clock = new ActionClock();
            long id = clock.Start(1).Id;
            _playback.Play(_first);
            int samples = 0;
            for (int tick = 0; tick < 60; tick++)
            {
                Assert.IsTrue(clock.TryAdvance(id, 1d / 60, out var state));
                bool visible = tick < 10 || tick >= 37;
                bool sample = cadence.ShouldSample(tick, visible);
                if (tick >= 12 && tick < 37) Assert.IsFalse(sample);
                if (tick == 37) Assert.IsTrue(sample);
                if (!sample) continue;
                samples++;
                _playback.Seek((float)state.Progress);
                AssertPoseY(2f * (tick + 1) / 60);
            }
            Assert.AreEqual(ActionClock.State.Completed, clock.Current.Status);
            Assert.AreEqual(12 / stride + 1 + 60 / stride - (37 / stride + 1), samples);
        }

        [TestCase(2)]
        [TestCase(4)]
        public void PoseCadence_VisibleActionChangeDoesNotWaitOrShiftSlots(int stride)
        {
            var cadence = new PoseCadence(stride, 0, 0);
            Assert.IsTrue(cadence.ShouldSample(152, true));
            Assert.IsTrue(cadence.ShouldSample(153, true, poseChanged: true));
            Assert.AreEqual(154 % stride == 0, cadence.ShouldSample(154, true));
            Assert.IsFalse(cadence.ShouldSample(155, false, poseChanged: true));
            Assert.IsTrue(cadence.ShouldSample(156, true));
            Assert.IsFalse(cadence.ShouldSample(157, true));
        }

        [Test]
        public void PoseCadence_SpreadsSteadyLoadAndRejectsStaleTicks()
        {
            var actors = new PoseCadence[32];
            for (int i = 0; i < actors.Length; i++)
            {
                actors[i] = new PoseCadence(4, i % 4, 2);
                Assert.IsFalse(actors[i].ShouldSample(0, false));
                Assert.IsTrue(actors[i].ShouldSample(1, true));
            }
            for (int tick = 2; tick <= 121; tick++)
            {
                int count = 0;
                foreach (var actor in actors)
                    if (actor.ShouldSample(tick, true)) count++;
                Assert.AreEqual(8, count);
            }
            Assert.Throws<InvalidOperationException>(() => actors[0].ShouldSample(121, false));
            Assert.Throws<InvalidOperationException>(() => actors[0].ShouldSample(120, false));
            Assert.IsFalse(actors[0].ShouldSample(122, true));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PoseCadence(2, 2, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PoseCadence(0, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PoseCadence(1, 0, -1));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CharacterReuse_ReleasesOutputAndRejectsEveryPreviousLease(bool disableObject)
        {
            _playback.Dispose();
            var player = _target.AddComponent<CharacterActionPlayer>();
            var action = CreateDefinition(_first, 1);
            var cancelled = new List<long>();
            player.Finished += snapshot =>
            {
                Assert.AreEqual(ActionClock.State.Cancelled, snapshot.Status);
                cancelled.Add(snapshot.Id);
            };
            try
            {
                for (int i = 0; i < 16; i++)
                {
                    Assert.IsFalse(_animator.hasBoundPlayables);
                    long id = player.StartAction(action);
                    Assert.IsTrue(_animator.hasBoundPlayables);
                    AssertPoseY(0);
                    foreach (long stale in cancelled)
                    {
                        Assert.IsFalse(player.Advance(stale, .25));
                        Assert.IsFalse(player.Cancel(stale));
                    }
                    Assert.IsTrue(player.Advance(id, .5));
                    AssertPoseY(1);
                    if (disableObject)
                        _target.SetActive(false);
                    else
                        player.enabled = false;
                    Assert.IsFalse(_animator.hasBoundPlayables);
                    Assert.AreEqual(i + 1, cancelled.Count);
                    Assert.AreEqual(id, cancelled[i]);
                    Assert.IsFalse(player.Advance(id, .1));
                    if (disableObject)
                        _target.SetActive(true);
                    else
                        player.enabled = true;
                }
            }
            finally
            {
                Object.DestroyImmediate(action);
            }
        }

        [UnityTest]
        public IEnumerator DestroyDuringAction_CancelsOnceAndLeavesPeerAdvancing()
        {
            _playback.Dispose();
            var actor = new GameObject("Retiring actor", typeof(Animator));
            new GameObject("Marker").transform.SetParent(actor.transform, false);
            var action = CreateDefinition(_first, 1);
            try
            {
                var retiring = actor.AddComponent<CharacterActionPlayer>();
                var survivor = _target.AddComponent<CharacterActionPlayer>();
                var ended = new List<ActionClock.Snapshot>();
                retiring.Finished += ended.Add;
                long old = retiring.StartAction(action);
                long live = survivor.StartAction(action);
                Assert.IsTrue(retiring.Advance(old, .25));
                Object.Destroy(actor);
                yield return null;
                Assert.IsTrue(actor == null);
                Assert.AreEqual(1, ended.Count);
                Assert.AreEqual(old, ended[0].Id);
                Assert.AreEqual(ActionClock.State.Cancelled, ended[0].Status);
                Assert.IsTrue(survivor.Advance(live, .75));
                AssertPoseY(1.5f);
                Assert.IsTrue(survivor.Cancel(live));
                Assert.IsFalse(_animator.hasBoundPlayables);
            }
            finally
            {
                if (actor)
                    Object.DestroyImmediate(actor);
                Object.DestroyImmediate(action);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SharedClip_CancellingOneActorDoesNotStopTheOther(bool shareDefinition)
        {
            _playback.Dispose();
            var other = new GameObject("Second actor", typeof(Animator));
            var otherBone = new GameObject("Marker").transform;
            otherBone.SetParent(other.transform, false);
            var primary = CreateDefinition(_first, 1);
            var secondary = shareDefinition ? primary : CreateDefinition(_first, 2);
            try
            {
                var a = _target.AddComponent<CharacterActionPlayer>();
                var b = other.AddComponent<CharacterActionPlayer>();
                Assert.AreSame(primary.Clip, secondary.Clip);
                long first = a.StartAction(primary);
                long second = b.StartAction(secondary);
                Assert.IsTrue(a.Advance(first, .25));
                Assert.IsTrue(b.Advance(second, .25));
                AssertPoseY(.5f);
                Assert.That(otherBone.localPosition.y, Is.EqualTo(.5f / secondary.Duration).Within(.001f));

                Assert.IsTrue(a.Cancel(first));
                Assert.IsFalse(a.Advance(first, .5));
                long replay = a.StartAction(primary);
                AssertPoseY(0);
                Assert.IsTrue(b.Advance(second, .5));
                Assert.That(otherBone.localPosition.y, Is.EqualTo(1.5f / secondary.Duration).Within(.001f));
                AssertPoseY(0);

                Object.DestroyImmediate(other);
                Assert.IsTrue(a.Advance(replay, .75));
                AssertPoseY(1.5f);
                Assert.IsTrue(a.Cancel(replay));
            }
            finally
            {
                if (other)
                    Object.DestroyImmediate(other);
                if (!shareDefinition)
                    Object.DestroyImmediate(secondary);
                Object.DestroyImmediate(primary);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void DefinitionEdit_DuringSourceHold_OnlyAffectsNextPlay(bool cancel)
        {
            _playback.Dispose();
            var player = _target.AddComponent<CharacterActionPlayer>();
            var action = CreateDefinition(_first, 1);
            try
            {
                using var data = new SerializedObject(action);
                data.FindProperty("_from").floatValue = .125f;
                data.FindProperty("_to").floatValue = .875f;
                var rates = data.FindProperty("_rates");
                rates.arraySize = 4;
                for (int i = 0; i < 4; i++)
                {
                    var knot = rates.GetArrayElementAtIndex(i);
                    knot.FindPropertyRelative("Progress").floatValue = new[] { 0f, .25f, .75f, 1f }[i];
                    knot.FindPropertyRelative("Rate").floatValue = i == 0 || i == 3 ? 1 : 0;
                }
                data.ApplyModifiedPropertiesWithoutUndo();
                var preview = action.CreatePreviewMap();
                var events = new List<string>();
                player.Marker += (_, cue) => events.Add(cue);
                player.Finished += result => events.Add(result.Status.ToString());
                long first = player.StartAction(action);
                player.Advance(first, .25);
                AssertPoseY(1);

                data.FindProperty("_clip").objectReferenceValue = _second;
                data.FindProperty("_duration").floatValue = 2;
                data.FindProperty("_markers").GetArrayElementAtIndex(1)
                    .FindPropertyRelative("Id").stringValue = "new";
                data.ApplyModifiedPropertiesWithoutUndo();
                player.Advance(first, .25);
                AssertPoseY((float)preview.SampleSeconds(.5) * 2);
                CollectionAssert.AreEqual(new[] { "start", "cue" }, events);
                if (cancel)
                {
                    Assert.IsTrue(player.Cancel(first));
                    CollectionAssert.AreEqual(new[] { "start", "cue", "Cancelled" }, events);
                }
                else
                {
                    player.Advance(first, .25);
                    AssertPoseY(1);
                    player.Advance(first, .25);
                    CollectionAssert.AreEqual(new[] { "start", "cue", "late", "end", "Completed" }, events);
                }

                events.Clear();
                long next = player.StartAction(action);
                Assert.IsFalse(player.Advance(first, 1));
                Assert.IsFalse(player.Cancel(first));
                player.Advance(next, .5);
                AssertPoseY(3);
                CollectionAssert.AreEqual(new[] { "start" }, events);
                player.Advance(next, .5);
                CollectionAssert.AreEqual(new[] { "start", "new" }, events);
                Assert.IsTrue(player.Cancel(next));
            }
            finally
            {
                Object.DestroyImmediate(action);
            }
        }

        [Test]
        public void ActionDefinition_WhenSavedAndReloaded_BindsCropRateAndMarkerOrder()
        {
            const double actionSeconds = 2d;
            string path = AssetDatabase.GenerateUniqueAssetPath(LabPath + "SO_ActionClipRoundTrip.asset");
            var draft = ScriptableObject.CreateInstance<ActionClipDefinition>();
            try
            {
                using (var serialized = new SerializedObject(draft))
                {
                    serialized.FindProperty("_clip").objectReferenceValue = _first;
                    serialized.FindProperty("_duration").floatValue = (float)actionSeconds;
                    serialized.FindProperty("_from").floatValue = .25f;
                    serialized.FindProperty("_to").floatValue = .75f;
                    var rates = serialized.FindProperty("_rates");
                    rates.GetArrayElementAtIndex(0).FindPropertyRelative("Rate").floatValue = 0;
                    rates.GetArrayElementAtIndex(1).FindPropertyRelative("Rate").floatValue = 2;
                    var markers = serialized.FindProperty("_markers");
                    markers.arraySize = 2;
                    markers.GetArrayElementAtIndex(0).FindPropertyRelative("Progress").floatValue = .5f;
                    markers.GetArrayElementAtIndex(0).FindPropertyRelative("Id").stringValue = "middle";
                    markers.GetArrayElementAtIndex(1).FindPropertyRelative("Progress").floatValue = 1;
                    markers.GetArrayElementAtIndex(1).FindPropertyRelative("Id").stringValue = "end";
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }

                AssetDatabase.CreateAsset(draft, path);
                AssetDatabase.SaveAssetIfDirty(draft);
                Resources.UnloadAsset(draft);
                var action = AssetDatabase.LoadAssetAtPath<ActionClipDefinition>(path);
                Assert.That(action.Clip, Is.EqualTo(_first));
                Assert.That(action.Duration, Is.EqualTo(actionSeconds));
                var map = action.CreatePreviewMap();
                Assert.That(map.SampleSeconds(0), Is.EqualTo(.25).Within(.0001));
                Assert.That(map.SampleSeconds(.5), Is.EqualTo(.375).Within(.0001));
                Assert.That(map.SampleSeconds(1), Is.EqualTo(.75).Within(.0001));

                _playback.Dispose();
                var player = _target.AddComponent<CharacterActionPlayer>();
                var events = new List<string>();
                player.Marker += (_, cue) => events.Add(cue);
                player.Finished += _ => events.Add("finished");
                long id = player.StartAction(action);
                AssertPoseY(.5f);
                Assert.That(player.Advance(id, 1), Is.True);
                AssertPoseY(.75f);
                CollectionAssert.AreEqual(new[] { "middle" }, events);
                Assert.That(player.Advance(id, 1), Is.True);
                CollectionAssert.AreEqual(new[] { "middle", "end", "finished" }, events);
                Assert.That(player.Advance(id, .1), Is.False);
            }
            finally
            {
                AssetDatabase.DeleteAsset(path);
                if (draft)
                    Object.DestroyImmediate(draft);
            }
        }

        [TestCase(.6, .6, 18)]
        [TestCase((double).6f, .6, 19)]
        [TestCase(.6, (double).6f, 19)]
        [TestCase((double).6f, (double).6f, 19)]
        public void MarkerBoundary_SeparatesDurationFromMarkerPrecision(double duration, double progress, int expected)
        {
            _playback.Dispose();
            var player = _target.AddComponent<CharacterActionPlayer>();
            var delivered = new List<int>();
            int tick = 0;
            player.Marker += (_, _) => delivered.Add(tick);
            long id = player.StartClip(_first, duration, 0, 1, new[] { (0d, 1d), (1d, 1d) },
                new[] { (progress, "peak") });
            for (tick = 1; tick <= 20; tick++)
                Assert.That(player.Advance(id, tick / 50d - (tick - 1) / 50d), Is.True);
            tick++;
            Assert.That(player.Advance(id, 1), Is.True);
            CollectionAssert.AreEqual(new[] { expected }, delivered);
        }

        [TestCase(14d / 30)]
        [TestCase(.6)]
        public void DurationScalingPreservesPoseAndRelativeMarkerOrder(double duration)
        {
            _playback.Dispose();
            var player = _target.AddComponent<CharacterActionPlayer>();
            var events = new List<string>();
            player.Marker += (_, cue) => events.Add(cue);
            player.Finished += _ => events.Add("finished");
            long id = player.StartClip(_first, duration, 0, 1, new[] { (0d, 1d), (1d, 1d) },
                new[] { (.25, "early"), (.75, "late") });
            Assert.That(player.Advance(id, duration * .24), Is.True);
            Assert.That(events, Is.Empty);
            AssertPoseY(.48f);
            Assert.That(player.Advance(id, duration * .5), Is.True);
            CollectionAssert.AreEqual(new[] { "early" }, events);
            AssertPoseY(1.48f);
            Assert.That(player.Advance(id, duration * .02), Is.True);
            CollectionAssert.AreEqual(new[] { "early", "late" }, events);
            AssertPoseY(1.52f);
            Assert.That(player.Advance(id, duration), Is.True);
            CollectionAssert.AreEqual(new[] { "early", "late", "finished" }, events);
            Assert.That(player.Advance(id, duration), Is.False);
        }

        [Test]
        public void Advance_WhenMarkerReentersSameAction_PreservesPendingCuesAndClock()
        {
            _playback.Dispose();
            var player = _target.AddComponent<CharacterActionPlayer>();
            var events = new List<string>();
            bool nested = false;
            player.Marker += (id, cue) =>
            {
                events.Add(cue);
                if (cue == "left")
                    nested = player.Advance(id, 1);
            };
            player.Finished += _ => events.Add("finished");
            long current = player.StartClip(_first, 1, 0, 1, new[] { (0d, 1d), (1d, 1d) },
                new[] { (.25, "left"), (.25, "right"), (.5, "middle"), (1d, "end") });
            Assert.That(player.Advance(current, .5), Is.True);
            CollectionAssert.AreEqual(new[] { "left", "right", "middle" }, events);
            Assert.That(nested, Is.False);
            AssertPoseY(1);
            Assert.That(player.Advance(current, .5), Is.True);
            CollectionAssert.AreEqual(new[] { "left", "right", "middle", "end", "finished" }, events);
        }

        [Test]
        public void Advance_WhenMarkerListenerThrows_ReleasesReentryGuard()
        {
            _playback.Dispose();
            var player = _target.AddComponent<CharacterActionPlayer>();
            player.Marker += (_, _) => throw new InvalidOperationException("listener");
            long id = player.StartClip(_first, 1, 0, 1, new[] { (0d, 1d), (1d, 1d) }, new[] { (.25, "cue") });
            Assert.Throws<InvalidOperationException>(() => player.Advance(id, .25));
            Assert.That(player.Advance(id, .5), Is.True);
            AssertPoseY(1.5f);
            Assert.That(player.Cancel(id), Is.True);
        }

        [Test]
        public void StartAction_WhenReplayedFromCancelAndChainedOnFinish_IsolatesEachRun()
        {
            _playback.Dispose();
            var player = _target.AddComponent<CharacterActionPlayer>();
            var first = CreateDefinition(_first, 1);
            var second = CreateDefinition(_second, 2);
            try
            {
                var events = new List<(long, string)>();
                long replay = 0, followUp = 0;
                player.Marker += (id, cue) =>
                {
                    events.Add((id, cue));
                    if (cue == "cue" && replay == 0)
                        Assert.That(player.Cancel(id), Is.True);
                };
                player.Finished += result =>
                {
                    events.Add((result.Id, result.Status.ToString()));
                    if (result.Status == ActionClock.State.Cancelled)
                        replay = player.StartAction(first);
                    else if (result.Id == replay)
                        followUp = player.StartAction(second);
                };

                long original = player.StartAction(first);
                // The same advance covers two cues. Cancelling on the first must discard the second.
                Assert.That(player.Advance(original, .75), Is.True);
                Assert.That(replay, Is.GreaterThan(original));
                Assert.That(player.Advance(original, 1), Is.False);
                Assert.That(player.Cancel(original), Is.False);
                AssertPoseY(0);
                Assert.That(player.Advance(replay, .5), Is.True);
                AssertPoseY(1);
                Assert.That(player.Advance(replay, 0), Is.True);
                Assert.That(player.Advance(replay, .5), Is.True);
                Assert.That(followUp, Is.GreaterThan(replay));
                Assert.That(player.Advance(replay, 1), Is.False);
                Assert.That(player.Cancel(replay), Is.False);
                AssertPoseY(4);
                Assert.That(player.Advance(followUp, 1), Is.True);
                AssertPoseY(3);
                Assert.That(player.Advance(followUp, 1), Is.True);
                CollectionAssert.AreEqual(new[]
                {
                    (original, "start"), (original, "cue"), (original, "Cancelled"),
                    (replay, "start"), (replay, "cue"), (replay, "late"), (replay, "end"), (replay, "Completed"),
                    (followUp, "start"), (followUp, "cue"), (followUp, "late"), (followUp, "end"), (followUp, "Completed")
                }, events);
            }
            finally
            {
                Object.DestroyImmediate(first);
                Object.DestroyImmediate(second);
            }
        }

        [Test]
        public void CharacterRoute_WhenDefinitionChanges_ReopensAtNewTempoAndRestoresGait()
        {
            _playback.Dispose();
            var player = _target.AddComponent<CharacterActionPlayer>();
            using (var setup = new SerializedObject(player))
            {
                setup.FindProperty("_walk").objectReferenceValue = _first;
                setup.FindProperty("_run").objectReferenceValue = _second;
                setup.ApplyModifiedPropertiesWithoutUndo();
            }
            var binding = _target.GetComponent<ActionKineVanceBinding>();
            var events = new List<string>();
            player.Marker += (_, cue) => events.Add(cue);
            player.Finished += _ => events.Add("finished");
            Assert.That(player.SampleLocomotion(1, 0), Is.True);
            AssertPoseY(4);

            string path = AssetDatabase.GenerateUniqueAssetPath(LabPath + "SO_CharacterRoute.asset");
            var action = CreateDefinition(_first, 1);
            try
            {
                AssetDatabase.CreateAsset(action, path);
                void Reopen(AnimationClip clip, float duration)
                {
                    using (var data = new SerializedObject(action))
                    {
                        data.FindProperty("_clip").objectReferenceValue = clip;
                        data.FindProperty("_duration").floatValue = duration;
                        data.ApplyModifiedPropertiesWithoutUndo();
                    }
                    AssetDatabase.SaveAssetIfDirty(action);
                    Resources.UnloadAsset(action);
                    action = AssetDatabase.LoadAssetAtPath<ActionClipDefinition>(path);
                    Assert.That(action.Clip, Is.EqualTo(clip));
                    Assert.That(action.Duration, Is.EqualTo(duration));
                }

                foreach (float seconds in new[] { 1f, 2f })
                {
                    Reopen(_first, seconds);
                    long id = player.StartAction(action);
                    Assert.That(player.Advance(id, .5), Is.True);
                    AssertPoseY(1 / seconds);
                    Assert.That(player.SampleLocomotion(0, .75), Is.False);
                    Assert.That(player.Advance(id, seconds - .5), Is.True);
                    CollectionAssert.AreEqual(new[] { "start", "cue", "late", "end", "finished" }, events);
                    events.Clear();
                    AssertPoseY(4);
                }

                long previous = binding.Current.Id;
                Reopen(null, 1);
                Assert.Throws<ArgumentNullException>(() => player.StartAction(action));
                Reopen(_second, 0);
                Assert.Throws<ArgumentOutOfRangeException>(() => player.StartAction(action));
                Assert.That(events, Is.Empty);
                Assert.That(binding.Current.Id, Is.EqualTo(previous));
                AssertPoseY(4);
                Assert.That(player.SampleLocomotion(0, .25), Is.True);
                AssertPoseY(.5f);

                Reopen(_second, 1);
                long next = player.StartAction(action);
                Assert.That(next, Is.GreaterThan(previous));
                AssertPoseY(4);
                Assert.That(player.Advance(previous, .5), Is.False);
                Assert.That(player.Cancel(next), Is.True);
                CollectionAssert.AreEqual(new[] { "start", "finished" }, events);
                AssertPoseY(.5f);
            }
            finally
            {
                AssetDatabase.DeleteAsset(path);
            }
        }

        private static ActionClipDefinition CreateDefinition(AnimationClip clip, float duration)
        {
            var definition = ScriptableObject.CreateInstance<ActionClipDefinition>();
            using var data = new SerializedObject(definition);
            data.FindProperty("_clip").objectReferenceValue = clip;
            data.FindProperty("_duration").floatValue = duration;
            var markers = data.FindProperty("_markers");
            var cues = new[] { (0f, "start"), (.5f, "cue"), (.75f, "late"), (1f, "end") };
            markers.arraySize = cues.Length;
            for (int i = 0; i < cues.Length; i++)
            {
                var marker = markers.GetArrayElementAtIndex(i);
                marker.FindPropertyRelative("Progress").floatValue = cues[i].Item1;
                marker.FindPropertyRelative("Id").stringValue = cues[i].Item2;
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            return definition;
        }

        [UnityTest]
        public IEnumerator CharacterPreview_WhenBlockedDuringAction_ResumesFromCollisionResult()
        {
            _labScene = EditorSceneManager.LoadSceneInPlayMode(
                LabPath + "SC_AnimationLab.unity", new LoadSceneParameters(LoadSceneMode.Additive));
            yield return null;

            var root = Array.Find(_labScene.GetRootGameObjects(), go => go.TryGetComponent<AnimationLabDriver>(out _));
            var preview = root.GetComponent<AnimationLabDriver>().OpenCharacterPreview();
            var actor = preview.Actor;
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                var origin = new Vector3(200, 30, 200);
                actor.SetPositionAndRotation(origin + .05f * Vector3.up, Quaternion.identity);
                floor.transform.position = origin - .5f * Vector3.up;
                floor.transform.localScale = new Vector3(12, 1, 12);
                wall.transform.position = origin + new Vector3(0, 1, 1.75f);
                wall.transform.localScale = new Vector3(4, 2, .5f);

                var animator = actor.GetComponent<Animator>();
                animator.applyRootMotion = false;
                var controller = actor.gameObject.AddComponent<CharacterController>();
                controller.height = 1.8f;
                controller.center = .9f * Vector3.up;
                controller.radius = .27f;
                controller.minMoveDistance = 0;
                Physics.SyncTransforms();

                const float dt = .05f;
                const float request = 4f;
                const float stride = 2f;
                (CollisionFlags Flags, float Speed) Tick(float speed)
                {
                    var before = actor.position;
                    var flags = controller.Move(Vector3.forward * speed * dt - Vector3.up * .05f);
                    var resolved = actor.position;
                    var displacement = resolved - before;
                    preview.StepResolvedMovement(displacement, dt, stride);
                    Assert.That(Vector3.Distance(actor.position, resolved), Is.LessThan(.0001f));
                    Assert.That(flags.HasFlag(CollisionFlags.Below), Is.True);
                    return (flags, Vector3.ProjectOnPlane(displacement, Vector3.up).magnitude / dt);
                }

                Assert.That(Tick(request).Speed, Is.EqualTo(request).Within(.01f));
                Assert.That(preview.Punch(false), Is.True);
                var blocked = Tick(request);
                for (int i = 0; i < 10 && blocked.Speed > .01f; i++)
                    blocked = Tick(request);
                Assert.That(blocked.Flags.HasFlag(CollisionFlags.Sides), Is.True);
                Assert.That(blocked.Speed, Is.LessThan(.01f));
                Assert.That(preview.Motion, Is.EqualTo("Punch"));
                Assert.That(preview.Cancel(), Is.True);
                Assert.That(preview.Speed, Is.LessThan(.01f));

                double stoppedPhase = preview.Phase;
                Assert.That(Tick(request).Speed, Is.LessThan(.01f));
                Assert.That(preview.Phase, Is.EqualTo(stoppedPhase).Within(.001));
                actor.rotation = Quaternion.Euler(0, 180, 0);
                Assert.That(Tick(-request).Speed, Is.EqualTo(request).Within(.01f));
                Assert.That(preview.Speed, Is.EqualTo(request).Within(.01f));
                Assert.That(preview.Phase, Is.EqualTo((stoppedPhase + request * dt / stride) % 1).Within(.001));
            }
            finally
            {
                Object.DestroyImmediate(floor);
                Object.DestroyImmediate(wall);
            }
        }

        private IEnumerator CheckResolvedMovement(bool cancel)
        {
            _labScene = EditorSceneManager.LoadSceneInPlayMode(
                LabPath + "SC_AnimationLab.unity", new LoadSceneParameters(LoadSceneMode.Additive));
            yield return null;
            var root = Array.Find(_labScene.GetRootGameObjects(), go => go.TryGetComponent<AnimationLabDriver>(out _));
            var preview = root.GetComponent<AnimationLabDriver>().OpenCharacterPreview();
            preview.StepResolvedMovement(Vector3.forward * .2f, .05, 2);
            Assert.That(preview.Speed, Is.EqualTo(4).Within(.001));
            Assert.That(preview.Phase, Is.EqualTo(.1).Within(.001));

            Assert.That(preview.Punch(false), Is.True);
            preview.StepResolvedMovement(Vector3.forward * .2f, .05, 2);
            preview.StepResolvedMovement(Vector3.forward * .1f, .05, 2);
            preview.StepResolvedMovement(Vector3.down * .2f, .05, 2);
            Assert.That(preview.Motion, Is.EqualTo("Punch"));
            if (cancel)
                Assert.That(preview.Cancel(), Is.True);
            else
                preview.StepResolvedMovement(Vector3.zero, 4, 2);
            Assert.That(preview.Motion, Is.EqualTo("Gait"));
            Assert.That(preview.Speed, Is.Zero);
            Assert.That(preview.Phase, Is.EqualTo(.25).Within(.001));

            preview.StepResolvedMovement(Vector3.back * .2f, .05, 2);
            Assert.That(preview.Speed, Is.EqualTo(4).Within(.001));
            Assert.That(preview.Phase, Is.EqualTo(.35).Within(.001));
        }

        [UnityTest]
        public IEnumerator PoseFade_RepeatedOwnershipCyclesReleaseAllGraphs()
        {
            int before = UnityEditor.Playables.Utility.GetAllGraphs().Length;
            for (int i = 0; i < 100; i++)
            {
                _playback.Play(_first);
                _playback.PlayFromCurrentPose(_second, .5f);
                _playback.AdvancePoseFade(.25);
                AssertPoseY(2);
                _playback.PlayFromCurrentPose(_first, .125f);
                AssertPoseY(2);
                _playback.AdvancePoseFade(.125);
                AssertPoseY(0);
                _playback.Stop();
                Assert.That(_animator.hasBoundPlayables, Is.False);
            }
            // Destroy unbinds immediately and Unity retires destroyed graphs at frame end.
            Debug.Log($"Graph count at Stop: {UnityEditor.Playables.Utility.GetAllGraphs().Length}");
            yield return null;
            int after = UnityEditor.Playables.Utility.GetAllGraphs().Length;
            Debug.Log($"Graph count before: {before}, after one frame: {after}");
            Assert.That(after, Is.EqualTo(before));
        }

        [UnityTest]
        public IEnumerator CharacterPreview_StepsThroughGaitChainAndCancellation() => RunPreview(false);

        [UnityTest]
        public IEnumerator CharacterPreview_BlendsGaitChainAndCancellation() => RunPreview(true);

        [UnityTest]
        public IEnumerator CharacterPreview_UpperBodyLeavesGaitUnchanged() => RunPreview(true, true);

#if KV_HUMANOID_PREVIEW
        [TestCase("F")]
        [TestCase("B")]
        [TestCase("Jump")]
        public void MaskStudy_CompareHeadAndChest(string motion)
        {
            const string folder = "Assets/KvLocalHumanoid/";
            AnimationClip Clip(string name) => System.Linq.Enumerable.Single(
                System.Linq.Enumerable.OfType<AnimationClip>(AssetDatabase.LoadAllAssetsAtPath(folder + name + ".fbx")),
                c => !c.name.StartsWith("__preview__"));
            bool jump = motion == "Jump";
            var source = Clip(jump ? "core_main_jump_01" : $"core_main_run_{motion}_01");
            var action = Clip("straight_sword_main_light_attack_01");
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "Armature.fbx");
            string dir = Environment.GetEnvironmentVariable("KV_MASK_CAPTURE");
            var cycle = new GaitCycle(0, .5, .25, .75);
            using var log = string.IsNullOrEmpty(dir) ? null : System.IO.File.CreateText(System.IO.Path.Combine(dir, motion + ".csv"));
            log?.WriteLine("mode,frame,weight,headAngle,chestAngle,headStep,neckLocal,headLocal,headYaw,chestYaw");
            var target = new Quaternion[72];
            var chest = new Quaternion[72];
            var legs = new Quaternion[72, 6];
            var joints = new[] { HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg,
                HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot };
            for (int mode = 0; mode <= 4; mode++)
            {
                var obj = Object.Instantiate(model);
                var mask = mode == 0 ? null : HumanoidMaskPreview.Create((MaskMode)mode);
                try
                {
                    var actor = obj.GetComponent<Animator>();
                    actor.applyRootMotion = false;
                    actor.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    using var player = new ClipPlayback(actor);
                    if (jump) player.Play(source);
                    else player.SetSpeedBlend(source, Clip("core_main_run_R_01"), 0, 1, 0);
                    obj.AddComponent<PreviewHandProp>().Mount();
                    using var file = mode == 0 || log == null ? null : new System.IO.BinaryWriter(
                        System.IO.File.Create(System.IO.Path.Combine(dir, motion + mode + ".bin")));
                    if (mode == 0 && motion == "F" && log != null)
                        WriteRegions(actor, dir);
                    var head = actor.GetBoneTransform(HumanBodyBones.Head);
                    var neck = actor.GetBoneTransform(HumanBodyBones.Neck);
                    var torso = actor.GetBoneTransform(HumanBodyBones.Chest);
                    Quaternion last = Quaternion.identity;
                    float peakHead = 0, peakChest = 0;
                    for (int i = 0; i < 72; i++)
                    {
                        float time = i / 30f;
                        if (jump) player.Seek(Mathf.Max(0, time - .3f));
                        else player.SampleSpeedBlendPhase(cycle, cycle, time / source.length);
                        if (mode == 0)
                        {
                            target[i] = head.rotation;
                            chest[i] = torso.rotation;
                            for (int k = 0; k < joints.Length; k++)
                                legs[i, k] = actor.GetBoneTransform(joints[k]).localRotation;
                        }
                        else
                        {
                            if (i == 12) player.PlayMasked(action, mask, 1, .1f, 0);
                            if (i >= 12 && i <= 55) player.SampleMasked(Mathf.Clamp(time - .4f, 0, action.length), 1d / 30);
                            if (i == 56) player.ReleaseMasked(.2f);
                            if (i >= 56) player.AdvanceLayer(1d / 30);
                            if (mode == 4 && player.LayerWeight > 0) HumanoidMaskPreview.Stabilize(actor, target[i]);
                            for (int k = 0; k < joints.Length; k++)
                                Assert.That(Quaternion.Angle(legs[i, k], actor.GetBoneTransform(joints[k]).localRotation), Is.LessThan(.1f));
                        }
                        float h = Quaternion.Angle(head.rotation, target[i]);
                        float c = Quaternion.Angle(torso.rotation, chest[i]);
                        float step = i == 0 ? 0 : Quaternion.Angle(last, head.rotation);
                        last = head.rotation;
                        peakHead = Mathf.Max(peakHead, h);
                        peakChest = Mathf.Max(peakChest, c);
                        log?.WriteLine(FormattableString.Invariant($"{mode},{i},{player.LayerWeight:R},{h:R},{c:R},{step:R},{Quaternion.Angle(neck.localRotation, Quaternion.identity):R},{Quaternion.Angle(head.localRotation, Quaternion.identity):R},{Mathf.DeltaAngle(0, head.eulerAngles.y):R},{Mathf.DeltaAngle(0, torso.eulerAngles.y):R}"));
                        if (file != null) CaptureGeometry(actor.transform, 72 + i, file);
                    }
                    Debug.Log($"MaskStudy {motion} mode={mode} head={peakHead} chest={peakChest}");
                    if (mode == 4) Assert.That(peakHead, Is.LessThan(.1f));
                    if (mode == 3) Assert.That(peakChest, Is.LessThan(.1f));
                    if (mode == 2 || mode == 4) Assert.That(peakChest, Is.GreaterThan(1f));
                }
                finally
                {
                    Object.DestroyImmediate(obj);
                    if (mask) Object.DestroyImmediate(mask);
                }
            }
        }

        private static void WriteRegions(Animator actor, string directory)
        {
            var regions = new Dictionary<Transform, byte>();
            void Map(HumanBodyBones bone, byte region)
            {
                var t = actor.GetBoneTransform(bone);
                if (t) regions[t] = region;
            }
            Map(HumanBodyBones.Hips, 0);
            Map(HumanBodyBones.Spine, 1);
            Map(HumanBodyBones.Neck, 2);
            Map(HumanBodyBones.Head, 2);
            Map(HumanBodyBones.LeftShoulder, 3);
            Map(HumanBodyBones.RightShoulder, 3);
            Map(HumanBodyBones.LeftUpperArm, 3);
            Map(HumanBodyBones.RightUpperArm, 3);
            using var stream = System.IO.File.Create(System.IO.Path.Combine(directory, "regions.bin"));
            // Match CaptureGeometry renderer order. Face and body may be separate skins.
            foreach (var skin in actor.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var bones = skin.bones;
                var weights = skin.sharedMesh.boneWeights;
                Assert.That(weights.Length, Is.EqualTo(skin.sharedMesh.vertexCount));
                foreach (var weight in weights)
                {
                    var t = bones[weight.boneIndex0];
                    while (t && !regions.ContainsKey(t)) t = t.parent;
                    stream.WriteByte(t ? regions[t] : (byte)0);
                }
            }
        }

        [Test]
        public void PreviewProp_FollowsHandAndLeavesPoseUnchanged() =>
            ThreeViews_CompareBaseActionAndMaskedOutput("Prop");

        [TestCase("F")]
        [TestCase("B")]
        [TestCase("Jump")]
        public void ThreeViews_CompareBaseActionAndMaskedOutput(string motion) => CompareViews(motion, false);

#if KV_KNIGHT_PREVIEW
        [TestCase("F")]
        [TestCase("B")]
        [TestCase("Jump")]
        public void KnightPreview_ReleaseWithLocomotionHead(string motion) => CompareViews(motion, true, true);

        [TestCase("F")]
        [TestCase("B")]
        [TestCase("Jump")]
        public void KnightPreview_DefaultLightAttack(string motion)
        {
            Assert.That(PreviewPropBuilder.DefaultAttack, Is.EqualTo("straight_sword_main_light_attack_01"));
            CompareViews(motion, true);
        }
#endif

        private void CompareViews(string motion, bool knight, bool release = false)
        {
            const string folder = "Assets/KvLocalHumanoid/";
            AnimationClip Clip(string name) => System.Linq.Enumerable.Single(
                System.Linq.Enumerable.OfType<AnimationClip>(AssetDatabase.LoadAllAssetsAtPath(folder + name + ".fbx")),
                c => !c.name.StartsWith("__preview__"));
            bool withProp = motion == "Prop";
            string direction = withProp ? "F" : motion;
            bool jump = motion == "Jump";
            var source = Clip(jump ? "core_main_jump_01" : $"core_main_run_{direction}_01");
            var action = Clip(release ? PreviewPropBuilder.Release : PreviewPropBuilder.DefaultAttack);
            Assert.That(source.humanMotion && action.humanMotion, Is.True);
            Assert.That(source.isLooping, Is.EqualTo(!jump));
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "Armature.fbx");
            var mask = withProp || knight ? HumanoidMaskPreview.Create() : HumanoidMaskPreview.Create(MaskMode.Original);
            var actors = new Animator[3];
            var players = new ClipPlayback[3];
            var files = new System.IO.BinaryWriter[3];
            var captureKey = knight
                ? (release ? "KV_RELEASE_CAPTURE" : "KV_KNIGHT_CAPTURE")
                : (withProp ? "KV_PROP_VIEWS" : "KV_THREE_VIEWS");
            var directory = Environment.GetEnvironmentVariable(captureKey);
            var props = new PreviewHandProp[3];
            try
            {
                for (int j = 0; j < 3; j++)
                {
                    var actor = actors[j] = Object.Instantiate(model).GetComponent<Animator>();
                    actor.applyRootMotion = false;
                    actor.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    if (knight)
                    {
                        Assert.That(mask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.Head), Is.False);
                        Assert.That(mask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.Body), Is.True);
                        var grip = props[j] = PreviewPropBuilder.MountRelease(actor, Clip(PreviewPropBuilder.Release));
                        Assert.That(grip.Visual.name, Does.StartWith("PF_KnightPreview"));
                        Assert.That(grip.Visual.GetComponentInChildren<Collider>(), Is.Null);
                        var mesh = grip.Visual.GetComponentInChildren<MeshFilter>().sharedMesh;
                        Assert.That(mesh.GetIndexCount(0), Is.EqualTo(272 * 3));
                        if (directory != null && motion == "F" && j == 0)
                        {
                            WriteRegions(actor, directory);
                            var uv = Array.ConvertAll(mesh.uv, v => FormattableString.Invariant($"{v.x:R},{v.y:R}"));
                            System.IO.File.WriteAllLines(System.IO.Path.Combine(directory, "uv.csv"), uv);
                        }
                    }
                    else if (withProp)
                    {
                        var prop = props[j] = actor.gameObject.AddComponent<PreviewHandProp>();
                        prop.Mount();
                        Assert.That(prop.Socket.parent, Is.EqualTo(actor.GetBoneTransform(HumanBodyBones.RightHand)));
                        var original = prop.Visual;
                        prop.Replace(original.gameObject);
                        Assert.That(original.gameObject.activeSelf, Is.False);
                        prop.Replace(null);
                        Assert.That(prop.Visual.GetComponentInChildren<Collider>(), Is.Null);
                        prop.enabled = false;
                        Assert.That(prop.Socket.gameObject.activeSelf, Is.False);
                        prop.enabled = true;
                        var bounds = prop.Visual.GetComponent<MeshFilter>().sharedMesh.bounds;
                        float length = bounds.size.y * prop.Visual.lossyScale.y;
                        Debug.Log($"Crystal length={length} humanScale={actor.humanScale}");
                        Assert.That(length, Is.InRange(.55f, 1.1f));
                    }
                    var player = players[j] = new ClipPlayback(actor);
                    if (j == 1) player.Play(action);
                    else if (jump) player.Play(source);
                    else player.SetSpeedBlend(source, Clip("core_main_run_R_01"), 0, 1, 0);
                    if (!string.IsNullOrEmpty(directory))
                        files[j] = new System.IO.BinaryWriter(System.IO.File.Open(
                            System.IO.Path.Combine(directory, motion + j + ".bin"), System.IO.FileMode.CreateNew, System.IO.FileAccess.Write));
                }
                var cycle = new GaitCycle(0, .5, .25, .75);
                var legs = new[] { HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg,
                    HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot };
                var arms = new[] { HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm };
                float Angle(int j, HumanBodyBones bone) => Quaternion.Angle(actors[j].GetBoneTransform(bone).localRotation,
                    actors[2].GetBoneTransform(bone).localRotation);
                float legError = 0, armError = 0, distinct = 0, reach = 0;
                var mixed = players[2];
                var offsets = Array.ConvertAll(props, p => p ? p.Socket.localPosition : Vector3.zero);
                var rotations = Array.ConvertAll(props, p => p ? p.Socket.localRotation : Quaternion.identity);
                for (int i = 0; i < 72; i++)
                {
                    float time = i / 30f;
                    float actionTime = Mathf.Clamp(time - .4f, 0, action.length);
                    for (int j = 0; j <= 2; j += 2)
                    {
                        if (jump) players[j].Seek(Mathf.Max(0, time - .3f));
                        else players[j].SampleSpeedBlendPhase(cycle, cycle, time / source.length);
                    }
                    players[1].Seek(actionTime);
                    if (i == 12) mixed.PlayMasked(action, mask, 1, .1f, 0);
                    if (i >= 12 && i <= 55) mixed.SampleMasked(actionTime, 1d / 30);
                    if (i == 56) mixed.ReleaseMasked(.2f);
                    if (i >= 56) mixed.AdvanceLayer(1d / 30);
                    foreach (var bone in legs)
                        legError = Mathf.Max(legError, Angle(0, bone));
                    if (i >= 16 && i <= 55)
                    {
                        Assert.That(mixed.LayerWeight, Is.EqualTo(1));
                        foreach (var bone in arms)
                        {
                            armError = Mathf.Max(armError, Angle(1, bone));
                            distinct = Mathf.Max(distinct, Angle(0, bone));
                        }
                        foreach (var bone in legs)
                            reach = Mathf.Max(reach, Angle(1, bone));
                    }
                    if (i < 12 || i >= 63)
                        foreach (var bone in arms)
                            Assert.That(Angle(0, bone), Is.LessThan(.1f));
                    for (int j = 0; j < 3; j++)
                    {
                        if (withProp || knight)
                        {
                            var socket = props[j].Socket;
                            var hand = actors[j].GetBoneTransform(HumanBodyBones.RightHand);
                            Assert.That(Vector3.Distance(hand.TransformPoint(offsets[j]), props[j].Visual.position), Is.LessThan(.0001f));
                            Assert.That(Quaternion.Angle(hand.rotation * rotations[j], props[j].Visual.rotation), Is.LessThan(.1f));
                            Assert.That(socket.gameObject.activeInHierarchy, Is.True);
                        }
                        if (files[j] != null) CaptureGeometry(actors[j].transform, 72 + i, files[j]);
                    }
                }
                Debug.Log($"ThreeViews knight={knight} release={release} {motion} length={source.length} legError={legError} armError={armError} armsVsA={distinct} legsVsB={reach}");
                Assert.That(legError, Is.LessThan(.1f));
                Assert.That(armError, Is.LessThan(.1f));
                Assert.That(distinct, Is.GreaterThan(10f));
                Assert.That(reach, Is.GreaterThan(10f));
                Assert.That(mixed.LayerWeight, Is.Zero);
            }
            finally
            {
                for (int j = 0; j < 3; j++)
                {
                    files[j]?.Dispose();
                    players[j]?.Dispose();
                    if (actors[j]) Object.DestroyImmediate(actors[j].gameObject);
                }
                Object.DestroyImmediate(mask);
            }
        }

        // Opt-in dataset. See Docs/Testing/HumanoidStride for required local assets.
        [Test]
        public void HumanoidPreview_RetargetAndKeepStrideDuringUpperBodyAction()
        {
            const string folder = "Assets/KvLocalHumanoid/";
            AnimationClip Load(string name)
            {
                var clip = System.Linq.Enumerable.Single(
                    System.Linq.Enumerable.OfType<AnimationClip>(AssetDatabase.LoadAllAssetsAtPath(folder + name + ".fbx")),
                    c => !c.name.StartsWith("__preview__"));
                Assert.That(clip.humanMotion, Is.True, name);
                return clip;
            }
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "Armature.fbx");
            Assert.That(model, Is.Not.Null);
            var actor = Object.Instantiate(model);
            var control = Object.Instantiate(model);
            var mask = new AvatarMask();
            try
            {
                Animator Prepare(GameObject obj)
                {
                    var animator = obj.GetComponent<Animator>();
                    Assert.That(animator.isHuman && animator.avatar.isValid, Is.True);
                    animator.applyRootMotion = false;
                    animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    return animator;
                }
                var a = Prepare(actor);
                var b = Prepare(control);
                using var layered = new ClipPlayback(a);
                using var runner = new ClipPlayback(b);
                var cycle = new GaitCycle(0, .5, .25, .75);
                var run = Load("core_main_run_F_01");
                var side = Load("core_main_run_R_01");
                var action = Load("straight_sword_main_light_attack_01");
                foreach (var direction in new[] { "F", "FR", "R", "BR", "B", "BL", "L", "FL" })
                {
                    var clip = Load("core_main_run_" + direction + "_01");
                    Assert.That(clip.isLooping, Is.True);
                    runner.SetSpeedBlend(clip, clip == side ? run : side, 0, 1, 0);
                    runner.SampleSpeedBlendPhase(cycle, cycle, 0);
                    var knee = b.GetBoneTransform(HumanBodyBones.RightLowerLeg);
                    var start = knee.localRotation;
                    runner.SampleSpeedBlendPhase(cycle, cycle, .5);
                    Assert.That(Quaternion.Angle(start, knee.localRotation), Is.GreaterThan(1), direction);
                }
                for (var part = AvatarMaskBodyPart.Root; part < AvatarMaskBodyPart.LastBodyPart; part++)
                    mask.SetHumanoidBodyPartActive(part, part == AvatarMaskBodyPart.LeftArm ||
                        part == AvatarMaskBodyPart.RightArm || part == AvatarMaskBodyPart.LeftFingers ||
                        part == AvatarMaskBodyPart.RightFingers || part == AvatarMaskBodyPart.Head ||
                        part == AvatarMaskBodyPart.Body);

                layered.SetSpeedBlend(run, side, 0, 1, 0);
                runner.SetSpeedBlend(run, side, 0, 1, 0);
                var path = Environment.GetEnvironmentVariable("KV_HUMANOID_GEOMETRY");
                using var output = string.IsNullOrEmpty(path) ? null :
                    new System.IO.BinaryWriter(System.IO.File.Open(path, System.IO.FileMode.CreateNew, System.IO.FileAccess.Write));
                using var reference = output == null ? null :
                    new System.IO.BinaryWriter(System.IO.File.Open(path + ".runner", System.IO.FileMode.CreateNew, System.IO.FileAccess.Write));
                float peak = 0, legError = 0, minStride = float.MaxValue, maxStride = float.MinValue;
                var legs = new[] { HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg,
                    HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot };
                const double dt = 1d / 30;
                Debug.Log($"Humanoid run={run.length} action={action.length}");
                for (int i = 0; i < 96; i++)
                {
                    double phase = i * dt / run.length;
                    runner.SampleSpeedBlendPhase(cycle, cycle, phase);
                    layered.SampleSpeedBlendPhase(cycle, cycle, phase);
                    if (i == 15)
                        layered.PlayMasked(action, mask, 1, .1f, 0);
                    if (i >= 15 && i < 75)
                        layered.SampleMasked((i - 15) / 60f * action.length, dt);
                    if (i == 75)
                        layered.ReleaseMasked(.2f);
                    if (i >= 75)
                        layered.AdvanceLayer(dt);
                    foreach (var leg in legs)
                        legError = Mathf.Max(legError, Quaternion.Angle(a.GetBoneTransform(leg).localRotation,
                            b.GetBoneTransform(leg).localRotation));
                    var hand = HumanBodyBones.RightHand;
                    float delta = Vector3.Distance(a.GetBoneTransform(hand).position, b.GetBoneTransform(hand).position);
                    if (i >= 20 && i < 75)
                    {
                        Assert.That(layered.LayerWeight, Is.EqualTo(1));
                        peak = Mathf.Max(peak, delta);
                        float stride = a.GetBoneTransform(HumanBodyBones.RightFoot).position.z -
                            a.GetBoneTransform(HumanBodyBones.LeftFoot).position.z;
                        minStride = Mathf.Min(minStride, stride);
                        maxStride = Mathf.Max(maxStride, stride);
                    }
                    if (i >= 84)
                        Assert.That(delta, Is.LessThan(.001f));
                    if (output != null)
                    {
                        CaptureGeometry(actor.transform, i + 72, output);
                        if (i < 24)
                            CaptureGeometry(control.transform, i + 72, reference);
                    }
                }
                Debug.Log($"Humanoid hand={peak} stride={minStride}..{maxStride} legError={legError}");
                Assert.That(peak, Is.GreaterThan(.25f));
                Assert.That(minStride, Is.LessThan(-.15f));
                Assert.That(maxStride, Is.GreaterThan(.15f));
                Assert.That(legError, Is.LessThan(.1f));
                Assert.That(layered.LayerWeight, Is.Zero);
            }
            finally
            {
                Object.DestroyImmediate(mask);
                Object.DestroyImmediate(actor);
                Object.DestroyImmediate(control);
            }
        }

#endif

        // Optional editor-only diagnostic. Keep mesh data out of the project and player.
        private static void CaptureGeometry(Transform actor, int frame, System.IO.BinaryWriter output)
        {
            var renderers = actor.GetComponentsInChildren<Renderer>();
            output.Write(frame);
            output.Write(renderers.Length);
            var baked = new Mesh();
            try
            {
                foreach (var renderer in renderers)
                {
                    Mesh mesh;
                    if (renderer is SkinnedMeshRenderer skin)
                    {
                        skin.BakeMesh(baked, true);
                        mesh = baked;
                    }
                    else
                        mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                    using var data = UnityEditor.MeshUtility.AcquireReadOnlyMeshData(mesh);
                    var source = data[0];
                    using var points = new Unity.Collections.NativeArray<Vector3>(source.vertexCount, Unity.Collections.Allocator.Temp);
                    source.GetVertices(points);
                    var matrix = actor.worldToLocalMatrix * renderer.localToWorldMatrix;
                    output.Write(renderer.name);
                    output.Write(points.Length);
                    foreach (var point in points)
                    {
                        var p = matrix.MultiplyPoint3x4(point);
                        output.Write(p.x);
                        output.Write(p.y);
                        output.Write(p.z);
                    }
                    if (frame != 72)
                        continue;
                    var materials = renderer.sharedMaterials;
                    output.Write(source.subMeshCount);
                    for (int i = 0; i < source.subMeshCount; ++i)
                    {
                        using var indices = new Unity.Collections.NativeArray<int>(source.GetSubMesh(i).indexCount, Unity.Collections.Allocator.Temp);
                        source.GetIndices(indices, i);
                        output.Write(i < materials.Length && materials[i] ? materials[i].name : "Unassigned");
                        output.Write(indices.Length);
                        foreach (var index in indices)
                            output.Write(index);
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(baked);
            }
        }

        private IEnumerator RunPreview(bool smooth, bool layered = false)
        {
            _labScene = EditorSceneManager.LoadSceneInPlayMode(
                LabPath + "SC_AnimationLab.unity", new LoadSceneParameters(LoadSceneMode.Additive));
            yield return null;
            var root = Array.Find(_labScene.GetRootGameObjects(), go => go.TryGetComponent<AnimationLabDriver>(out _));
            var driver = root.GetComponent<AnimationLabDriver>();
            var preview = driver.OpenCharacterPreview();
            Assert.That(driver.OpenCharacterPreview(), Is.SameAs(preview));
            preview.SetSmoothTransitions(smooth);
            preview.ConfigureUpperBody(layered, 1);
            var actor = preview.Actor;
            var bones = actor.GetComponentsInChildren<Transform>();
            var arm = Array.Find(bones, bone => bone.name == "UpperArm.R");
            var player = actor.GetComponent<CharacterActionPlayer>();
            var path = Environment.GetEnvironmentVariable(layered ? "KV_LAYER_CSV" : smooth ? "KV_FADE_CSV" : "KV_POSE_CSV");
            var tracked = Array.FindAll(bones, t => t.name == "Hips" || t.name.StartsWith("UpperLeg.") ||
                t.name.StartsWith("LowerLeg.") || t.name == "Foot.L" || t.name == "Foot.R");
            if (layered)
            {
                Assert.That(tracked.Length, Is.GreaterThanOrEqualTo(7));
                Assert.That(Array.Exists(tracked, t => t.name == "Foot.L"), Is.True);
                Assert.That(Array.Exists(tracked, t => t.name == "Foot.R"), Is.True);
            }
            var reference = new Vector3[24, tracked.Length];
            var armReference = new Quaternion[24];
            var handReference = new Vector3[24];
            var palm = Array.Find(bones, t => t.name == "Palm2.R");
            var rightFoot = Array.Find(tracked, t => t.name == "Foot.R");
            var leftFoot = Array.Find(tracked, t => t.name == "Foot.L");
            Vector3 Local(Transform joint) => actor.InverseTransformPoint(joint.position);
            int phaseFrame = 0;
            using var output = string.IsNullOrEmpty(path) ? null : new System.IO.StreamWriter(path);
            output?.WriteLine("frame,motion,speed,phase,marker,bone,x,y,z");

            var geometry = layered ? Environment.GetEnvironmentVariable("KV_LAYER_GEOMETRY") : null;
            using var binary = string.IsNullOrEmpty(geometry) ? null :
                new System.IO.BinaryWriter(System.IO.File.Open(geometry, System.IO.FileMode.CreateNew, System.IO.FileAccess.Write));

            void Capture(int frame)
            {
                if (binary != null && frame >= 72)
                    CaptureGeometry(actor, frame, binary);
                if (output == null)
                    return;
                foreach (var bone in bones)
                {
                    if (bone.GetComponent<Renderer>())
                        continue;
                    Vector3 point = actor.InverseTransformPoint(bone.position);
                    output.WriteLine(FormattableString.Invariant(
                        $"{frame},{preview.Motion},{preview.Speed:R},{preview.Phase:R},{preview.LastMarker},{bone.name},{point.x:R},{point.y:R},{point.z:R}"));
                }
            }

            const double step = 1d / 24;
            for (int frame = 0; frame < 96; frame++)
            {
                float speed = Mathf.Clamp01(frame / 24f) * 2f + Mathf.Clamp01((frame - 48) / 24f) * 2f;
                Assert.That(preview.Sample(speed, frame * step), Is.True);
                Capture(frame);
                if (frame >= 72)
                {
                    phaseFrame = frame - 72;
                    if (layered)
                        handReference[phaseFrame] = Local(palm);
                    armReference[phaseFrame] = Quaternion.Inverse(actor.rotation) * arm.rotation;
                    for (int j = 0; j < tracked.Length; j++)
                        reference[phaseFrame, j] = actor.InverseTransformPoint(tracked[j].position);
                }
            }

            void AssertLegs()
            {
                if (!layered)
                    return;
                double phaseError = Math.Abs(preview.Phase - phaseFrame / 24d);
                Assert.That(Math.Min(phaseError, 1 - phaseError), Is.LessThan(.00001));
                for (int j = 0; j < tracked.Length; j++)
                    Assert.That(Vector3.Distance(reference[phaseFrame, j], actor.InverseTransformPoint(tracked[j].position)),
                        Is.LessThan(.0001f), tracked[j].name);
            }

            Vector3[] ReadPose() => Array.ConvertAll(bones, bone => actor.InverseTransformPoint(bone.position));
            void AssertRestored(Vector3[] saved)
            {
                var current = ReadPose();
                for (int i = 0; i < bones.Length; i++)
                    Assert.That(Vector3.Distance(current[i], saved[i]), Is.LessThan(.0001f), bones[i].name);
            }

            var runNodes = ReadPose();
            var runPose = arm.localRotation;
            Assert.That(preview.Punch(true), Is.True);
            if (smooth)
                AssertRestored(runNodes);
            if (!layered)
                Assert.That(preview.Sample(0, 0), Is.False);
            Assert.That(preview.Punch(false), Is.False);
            for (int frame = 96; frame < 138; frame++)
            {
                AssertLegs();
                Capture(frame);
                // One continuous punch must span a change of leading foot.
                // Compare the palm to the pure running pose at the same gait phase.
                if (layered && frame >= 102 && frame <= 104)
                {
                    Assert.That(preview.Motion, Is.EqualTo("Punch"));
                    Assert.That(player.ActionLayerWeight, Is.EqualTo(1));
                    Assert.That(handReference[phaseFrame].z, Is.LessThan(-1f));
                    Assert.That(Local(palm).z, Is.GreaterThan(1f));
                    Assert.That(Local(rightFoot).z - Local(leftFoot).z, Is.GreaterThan(1f));
                }
                if (layered && frame == 115)
                {
                    Assert.That(preview.Motion, Is.EqualTo("Punch"));
                    Assert.That(player.ActionLayerWeight, Is.EqualTo(1));
                    Assert.That(Local(leftFoot).z - Local(rightFoot).z, Is.GreaterThan(1f));
                }
                if (frame == 110)
                {
                    Assert.That(preview.LastMarker, Is.EqualTo("punch"));
                    if (layered)
                    {
                        Assert.That(player.ActionLayerWeight, Is.EqualTo(1));
                        Assert.That(Quaternion.Angle(armReference[phaseFrame], Quaternion.Inverse(actor.rotation) * arm.rotation), Is.GreaterThan(10));
                    }
                    Assert.That(Quaternion.Angle(runPose, arm.localRotation), Is.GreaterThan(1f));
                }
                if (frame == 124)
                {
                    Assert.That(preview.Motion, Is.EqualTo("Jab"));
                    Assert.That(preview.LastMarker, Is.EqualTo("jab"));
                }
                if (frame == 126)
                {
                    Assert.That(preview.Motion, Is.EqualTo("Gait"));
                    if (!smooth)
                    {
                        Assert.That(Quaternion.Angle(runPose, arm.localRotation), Is.LessThan(.1f));
                        AssertRestored(runNodes);
                    }
                }
                // Start the next action from the last recorded pose.
                if (frame < 137)
                {
                    preview.Step(step);
                    phaseFrame = (phaseFrame + 1) % 24;
                }
            }

            if (layered)
                Assert.That(player.ActionLayerWeight, Is.Zero);
            var cancelNodes = ReadPose();
            var beforeCancel = arm.localRotation;
            Assert.That(preview.Punch(true), Is.True);
            for (int frame = 138; frame < 168; frame++)
            {
                if (frame == 149)
                {
                    var interrupted = ReadPose();
                    Assert.That(preview.Cancel(), Is.True);
                    Assert.That(preview.Motion, Is.EqualTo("Gait"));
                    if (smooth)
                        AssertRestored(interrupted);
                    else
                    {
                        Assert.That(Quaternion.Angle(beforeCancel, arm.localRotation), Is.LessThan(.1f));
                        AssertRestored(cancelNodes);
                    }
                }
                AssertLegs();
                Capture(frame);
                preview.Step(step);
                phaseFrame = (phaseFrame + 1) % 24;
            }
            Assert.That(player.ActionLayerWeight, Is.Zero);
            Assert.That(preview.Motion, Is.EqualTo("Gait"));
            driver.CloseCharacterPreview();
            yield return null;
            Assert.That(actor == null, Is.True);
            Assert.That(driver.GetComponentInChildren<Animator>().hasBoundPlayables, Is.True);
            var reopened = driver.OpenCharacterPreview();
            reopened.Punch(true);
            driver.enabled = false;
            yield return null;
            Assert.That(root.GetComponentInChildren<CharacterActionPlayer>(), Is.Null);
        }

        [UnityTest]
        public IEnumerator Lab_WhenOpened_UsesRealGraphAndUnbindsOnDisable()
        {
            _labScene = EditorSceneManager.LoadSceneInPlayMode(
                LabPath + "SC_AnimationLab.unity", new LoadSceneParameters(LoadSceneMode.Additive));
            yield return null;
            Assert.That(_labScene.isLoaded, Is.True);

            var labObject = Array.Find(_labScene.GetRootGameObjects(),
                root => root.TryGetComponent<AnimationLabDriver>(out _));
            Assert.That(labObject, Is.Not.Null);
            var driver = labObject.GetComponent<AnimationLabDriver>();
            var animator = driver.GetComponentInChildren<Animator>();
            var marker = animator.transform.Find("Marker");
            Assert.That(animator.hasBoundPlayables, Is.True);
            driver.enabled = false;
            yield return null;

            Assert.That(animator.hasBoundPlayables, Is.False);
            driver.enabled = true;
            Assert.That(marker.localPosition.y, Is.EqualTo(0f).Within(0.001f));
            Assert.That(animator.hasBoundPlayables, Is.True);
        }

        [UnityTest]
        public IEnumerator LabRuntimeBinding_KeepsRegularGraphAndExercisesActionLifecycle()
        {
            _labScene = EditorSceneManager.LoadSceneInPlayMode(
                LabPath + "SC_AnimationLab.unity", new LoadSceneParameters(LoadSceneMode.Additive));
            yield return null;

            var root = Array.Find(_labScene.GetRootGameObjects(), go => go.TryGetComponent<AnimationLabDriver>(out _));
            Assert.That(root, Is.Not.Null);
            var driver = root.GetComponent<AnimationLabDriver>();
            var regularAnimator = driver.GetComponentInChildren<Animator>();
            var regularMarker = regularAnimator.transform.Find("Marker");
            var lab = driver.OpenRuntimeBindingLab();
            Assert.That(driver.OpenRuntimeBindingLab(), Is.SameAs(lab));
            lab.StartRise();
            long first = lab.Current.Id;
            Assert.That(lab.Step(first, 0.25), Is.True);
            Assert.That(lab.MarkerY, Is.EqualTo(0.5f).Within(0.001f));

            Assert.That(lab.SetPaused(true), Is.True);
            Assert.That(lab.Step(first, 0.25), Is.True);
            Assert.That(lab.MarkerY, Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(lab.SetPaused(false), Is.True);
            lab.TryClipWithAnimationEvent();
            Assert.That(lab.Current.Id, Is.EqualTo(first));
            Assert.That(lab.Receipts, Does.Contain("native AnimationEvent rejected"));

            lab.StartDrop();
            long second = lab.Current.Id;
            Assert.That(lab.Step(first, 1), Is.False);
            Assert.That(lab.MarkerY, Is.EqualTo(4f).Within(0.001f));
            Assert.That(lab.Step(second, 1), Is.True);
            Assert.That(lab.Receipts[lab.Receipts.Count - 2], Is.EqualTo($"{second}: marker end"));
            Assert.That(lab.Receipts[lab.Receipts.Count - 1], Is.EqualTo($"{second}: complete"));
            Assert.That(lab.MarkerY, Is.EqualTo(2f).Within(0.001f));
            Assert.That(regularMarker.localPosition.y, Is.Zero.Within(0.001f));
            Assert.That(regularAnimator.hasBoundPlayables, Is.True);

            lab.StartRise();
            long disabled = lab.Current.Id;
            lab.SetEnabled(false);
            yield return null;
            Assert.That(lab.IsBound, Is.False);
            lab.SetEnabled(true);
            lab.StartDrop();
            Assert.That(lab.Current.Id, Is.GreaterThan(disabled));
            Assert.That(lab.Step(disabled, 1), Is.False);
            driver.enabled = false;
            yield return null;
            Assert.That(lab.IsBound, Is.False);
            Assert.That(regularAnimator.hasBoundPlayables, Is.False);
        }

        [UnityTest]
        public IEnumerator LabRuntimeBinding_WhenAnimatorChangesOwner_RecoversLocomotionPhase()
        {
            _labScene = EditorSceneManager.LoadSceneInPlayMode(
                LabPath + "SC_AnimationLab.unity", new LoadSceneParameters(LoadSceneMode.Additive));
            yield return null;

            var root = Array.Find(_labScene.GetRootGameObjects(), go => go.TryGetComponent<AnimationLabDriver>(out _));
            Assert.That(root, Is.Not.Null);
            var driver = root.GetComponent<AnimationLabDriver>();
            var lab = driver.OpenRuntimeBindingLab();

            Assert.That(lab.ResumeLocomotion(), Is.True);
            float initialPose = lab.MarkerY;
            Assert.That(lab.StepLocomotion(), Is.True);
            float savedPose = lab.MarkerY;
            Assert.That(savedPose, Is.GreaterThan(initialPose));
            lab.TryClipWithAnimationEvent();
            Assert.That(lab.IsLocomotionActive, Is.True);
            Assert.That(lab.IsBound, Is.True);
            Assert.That(lab.MarkerY, Is.EqualTo(savedPose).Within(0.001f));
            Assert.That(lab.Current.Id, Is.Zero);
            Assert.That(lab.Receipts, Does.Contain("native AnimationEvent rejected"));

            lab.StartDrop();
            long id = lab.Current.Id;
            Assert.That(lab.IsLocomotionActive, Is.False);
            Assert.That(lab.ResumeLocomotion(), Is.False);
            Assert.That(lab.StepLocomotion(), Is.False);
            Assert.That(lab.Step(id, 1d), Is.True);
            Assert.That(lab.MarkerY, Is.EqualTo(2f).Within(0.001f));

            Assert.That(lab.ResumeLocomotion(), Is.True);
            Assert.That(lab.MarkerY, Is.EqualTo(savedPose).Within(0.001f));
            Assert.That(lab.Step(id, 1d), Is.False);
            Assert.That(lab.MarkerY, Is.EqualTo(savedPose).Within(0.001f));
            CollectionAssert.AreEqual(new[] { $"{id}: marker end", $"{id}: complete",
                "locomotion resumed", $"{id}: rejected" },
                new List<string>(lab.Receipts).GetRange(lab.Receipts.Count - 4, 4));

            lab.StartRise();
            lab.Cancel();
            Assert.That(lab.ResumeLocomotion(), Is.True);
            Assert.That(lab.MarkerY, Is.EqualTo(savedPose).Within(0.001f));
            driver.enabled = false;
            Assert.That(lab.IsBound, Is.False);
            Assert.That(lab.IsLocomotionActive, Is.False);
        }

        [Test]
        public void CrossFade_WhenInterrupted_PreservesWeightsAndSampledPose()
        {
            _third = Object.Instantiate(_first);
            var binding = EditorCurveBinding.FloatCurve("Marker", typeof(Transform), "m_LocalPosition.y");
            AnimationUtility.SetEditorCurve(_third, binding, AnimationCurve.Linear(0f, 6f, 1f, 8f));
            _playback.Play(_first);
            _playback.CrossFade(_second, 1f);
            _playback.Advance(0.5f);
            AssertPoseY(2f);
            _playback.CrossFade(_third, 1f);
            AssertPoseY(2f);
            Assert.That(_playback.InputCount, Is.EqualTo(3));
            _playback.Advance(0.5f);
            Assert.That(_playback.GetInputWeight(0), Is.EqualTo(0.25f));
            Assert.That(_playback.GetInputWeight(1), Is.EqualTo(0.25f));
            Assert.That(_playback.GetInputWeight(2), Is.EqualTo(0.5f));
            AssertPoseY(4.5f);
            _playback.Advance(0.5f);
            Assert.That(_playback.InputCount, Is.EqualTo(1));
            AssertPoseY(8f);
        }

        [Test]
        public void CrossFade_WhenRapidlyRetargeted_ReleasesUnusedNodes()
        {
            _playback.CrossFade(_first, 1f);
            for (int i = 0; i < 10; i++)
            {
                _playback.CrossFade(_second, 1f);
                _playback.CrossFade(_first, 1f);
            }
            Assert.That(_playback.InputCount, Is.EqualTo(2));
            _playback.Advance(0.25f);
            _playback.CrossFade(_first, 1f);
            Assert.That(_playback.TimeSeconds, Is.EqualTo(0.25f));
            Assert.Throws<ArgumentOutOfRangeException>(() => _playback.CrossFade(_second, -1f));
            _playback.CrossFade(_second, 0f);
            Assert.That(_playback.InputCount, Is.EqualTo(1));
            AssertPoseY(4f);
        }

        [Test]
        public void MultiSampleBlend_CrossesUnevenThresholdsWithoutRestartingSilentClips()
        {
            _third = Object.Instantiate(_first);
            var binding = AnimationUtility.GetCurveBindings(_third)[0];
            AnimationUtility.SetEditorCurve(_third, binding, AnimationCurve.Linear(0f, 6f, 1f, 8f));
            var samples = new[] { (-2f, _first), (0f, _second), (6f, _third) };
            _playback.SetSpeedBlend(samples, -10f);
            _playback.Advance(0.25f);
            AssertPoseY(0.5f);
            _playback.SetSpeedBlend(samples, -1f);
            AssertPoseY(2f);
            _playback.SetSpeedBlend(samples, 0f);
            AssertPoseY(3.5f);
            _playback.SetSpeedBlend(samples, 2f);
            AssertPoseY(4.5f);
            Assert.That(_playback.GetInputWeight(0), Is.Zero);
            _playback.SetSpeedBlend(samples, 10f);
            AssertPoseY(6.5f);
            _playback.CrossFade(_first, 0.5f);
            AssertPoseY(6.5f);
        }

        [Test]
        public void MultiSampleBlend_InvalidFinalSamplePreservesPlayingGraph()
        {
            _playback.SetSpeedBlend(_first, _second, 0f, 2f, 1f);
            _playback.Advance(0.25f);
            var duplicate = new[] { (0f, _first), (2f, _second), (4f, _first) };
            Assert.Throws<ArgumentException>(() => _playback.SetSpeedBlend(duplicate, 0f));
            var unordered = new[] { (2f, _first), (1f, _second) };
            Assert.Throws<ArgumentException>(() => _playback.SetSpeedBlend(unordered, 0f));
            Assert.That(_playback.InputCount, Is.EqualTo(2));
            AssertPoseY(2f);
            Assert.That(_playback.TimeSeconds, Is.EqualTo(0.25f).Within(0.0001f));
        }

        [Test]
        public void SpeedBlend_WhenSpeedChanges_ReweightsWithoutRestartingClips()
        {
            _playback.SetSpeedBlend(_first, _second, 2f, 4f, 0f);
            _playback.Advance(0.25f);
            AssertPoseY(0.5f);
            _playback.SetSpeedBlend(_first, _second, 2f, 4f, 3f);
            AssertPoseY(2f);
            Assert.That(_playback.GetInputWeight(1), Is.EqualTo(0.5f));
            _playback.SetSpeedBlend(_first, _second, 2f, 4f, 9f);
            AssertPoseY(3.5f);
            _playback.Advance(1f);
            AssertPoseY(3.5f);
            Assert.That(_playback.InputCount, Is.EqualTo(2));
        }

        [Test]
        public void SpeedBlend_WhenAxisReverses_ClampsAndCanExitToPlayback()
        {
            _playback.SetSpeedBlend(_first, _second, -2f, 2f, 2f);
            AssertPoseY(4f);
            Assert.Throws<ArgumentException>(() => _playback.SetSpeedBlend(_first, _second, 2f, 2f, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => _playback.SetSpeedBlend(_first, _second, -2f, 2f, float.NaN));
            AssertPoseY(4f);
            _playback.SetSpeedBlend(_first, _second, -2f, 2f, -3f);
            AssertPoseY(0f);
            _playback.CrossFade(_second, 0.5f);
            _playback.Advance(0.5f);
            AssertPoseY(3f);
            Assert.That(_playback.InputCount, Is.EqualTo(1));
        }

        [Test]
        public void DirectionalBlend_WhenVelocityTurnsAndReverses_SamplesCardinalPoses()
        {
            _third = Object.Instantiate(_first);
            var binding = EditorCurveBinding.FloatCurve("Marker", typeof(Transform), "m_LocalPosition.y");
            AnimationUtility.SetEditorCurve(_third, binding, AnimationCurve.Linear(0f, 6f, 1f, 8f));

            _playback.SetDirectionalBlend(_first, _second, _third, _third, _first, 4f, Vector2.zero);
            _playback.Advance(0.25f);
            AssertPoseY(0.5f);
            _playback.SetDirectionalBlend(_first, _second, _third, _third, _first, 4f, new Vector2(-1f, 1f));
            Assert.That(_playback.GetInputWeight(0), Is.EqualTo(0.5f));
            Assert.That(_playback.GetInputWeight(1), Is.EqualTo(0.25f));
            Assert.That(_playback.GetInputWeight(3), Is.EqualTo(0.25f));
            AssertPoseY(2.75f);

            _playback.SetDirectionalBlend(_first, _second, _third, _third, _first, 4f, new Vector2(4f, -4f));
            Assert.That(_playback.GetInputWeight(0), Is.Zero);
            Assert.That(_playback.GetInputWeight(1), Is.Zero);
            Assert.That(_playback.GetInputWeight(2), Is.EqualTo(0.5f));
            Assert.That(_playback.GetInputWeight(4), Is.EqualTo(0.5f));
            AssertPoseY(3.5f);

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                _playback.SetDirectionalBlend(_first, _second, _third, _third, _first, 4f, new Vector2(float.NaN, 0f)));
            AssertPoseY(3.5f);
            _playback.SetSpeedBlend(_first, _second, 2f, 4f, 4f);
            Assert.That(_playback.InputCount, Is.EqualTo(2));
            AssertPoseY(4f);
        }

        [Test]
        public void ThreeCycles_DifferentContactsAndLengths_SampleEachLogicalStrike()
        {
            _third = Object.Instantiate(_second);
            var binding = EditorCurveBinding.FloatCurve("Marker", typeof(Transform), "m_LocalPosition.y");
            AnimationUtility.SetEditorCurve(_third, binding, AnimationCurve.Linear(0f, 4f, 2f, 2f));
            var samples = new[] { (0f, _first), (2f, _second), (4f, _third) };
            var cycles = new[] { new GaitCycle(0, .5, .6, .1), new GaitCycle(.1, .65, .7, .22),
                new GaitCycle(.25, .7, .52, .92) };
            _playback.SetSpeedBlend(samples, 3f);
            _playback.SampleSpeedBlendPhase(cycles, .5);
            AssertPoseY((2.7f + 2.6f) * .5f);
            _playback.SetSpeedBlend(samples, 1f);
            _playback.SampleSpeedBlendPhase(cycles, 1);
            AssertPoseY(1.9f);
        }

        [Test]
        public void SampleSpeedBlendPhase_WhenDurationsDiffer_SamplesTheSameFootStrike()
        {
            _third = Object.Instantiate(_second);
            var binding = EditorCurveBinding.FloatCurve("Marker", typeof(Transform), "m_LocalPosition.y");
            AnimationUtility.SetEditorCurve(_third, binding, AnimationCurve.Linear(0f, 4f, 2f, 2f));
            var walk = new GaitCycle(0.10, 0.65, 0.70, 0.22);
            var run = new GaitCycle(0.25, 0.70, 0.52, 0.92);
            _playback.SetSpeedBlend(_first, _third, 2f, 4f, 3f);

            _playback.SampleSpeedBlendPhase(walk, run, 0d);
            Assert.That(_playback.TimeSeconds, Is.EqualTo(0.5f).Within(0.001f));
            AssertPoseY(1.85f);
            _playback.SampleSpeedBlendPhase(walk, run, 0.5d);
            AssertPoseY(1.95f);
            _playback.SampleSpeedBlendPhase(walk, run, 1d);
            AssertPoseY(1.85f);
        }

        [Test]
        public void CrossFade_WhenLeavingVelocityBlend_KeepsOutgoingInputCyclic()
        {
            _playback.SetSpeedBlend(_first, _second, 2f, 4f, 2f);
            _playback.Advance(0.75f);
            _playback.CrossFade(_second, 1f);
            AssertPoseY(1.5f);
            _playback.Advance(0.5f);
            AssertPoseY(1.75f);
            Assert.That(_playback.GetInputWeight(0), Is.EqualTo(0.5f));
        }

        [Test]
        public void ActionProgress_WhenWarped_SamplesActualPoseAndOnlyAdvanceConsumesMarkers()
        {
            var map = new ActionClipTimeMap(_first.length, 0.2, 0.8, new[] { (0d, 0d), (1d, 2d) });
            var cursor = new ActionMarkerCursor(new[] { (0.6, "cue") });
            long session = cursor.Restart();
            _playback.Play(_first);

            _playback.Seek((float)map.SampleSeconds(0.5));
            AssertPoseY(0.7f);
            _playback.Seek((float)map.SampleSeconds(0.9));
            Assert.That(cursor.Advance(session, 0.5).Length, Is.Zero);
            Assert.That(cursor.Advance(session, 0.7)[0].Id, Is.EqualTo("cue"));
            Assert.That(cursor.Advance(session, 0.7).Length, Is.Zero);
        }

        [Test]
        public void Seek_WhenVelocityInputsAreActive_PreservesTheirSampling()
        {
            _playback.SetSpeedBlend(_first, _second, 2f, 4f, 3f);
            AssertPoseY(2f);
            Assert.Throws<InvalidOperationException>(() => _playback.Seek(0.5f));
            Assert.That(_playback.InputCount, Is.EqualTo(2));
            AssertPoseY(2f);
        }

        [Test]
        public void ScriptedAction_WhenPausedAndResumed_KeepsPoseAndMarkerOrder()
        {
            var source = new ScriptedActionSource(_playback, _first);
            long action = source.Begin();
            Assert.That(source.Advance(action, 0.25), Is.True);
            AssertPoseY(0.5f);
            Assert.That(source.Advance(action, 0.25), Is.True);
            AssertPoseY(0.5f);
            Assert.That(source.Markers, Is.EqualTo(new[] { "start", "cue" }));

            Assert.That(source.Advance(action, 0.8), Is.True);
            AssertPoseY(1.6f);
            Assert.That(source.Advance(action, 1), Is.True);
            Assert.That(source.Advance(action, 1), Is.False);
            AssertPoseY(2f);
            Assert.That(source.Markers, Is.EqualTo(new[] { "start", "cue", "trail", "end" }));
            Assert.That(_target.transform.position, Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void ScriptedAction_WhenReplaced_RejectsLateOldUpdatesBeforeSampling()
        {
            var source = new ScriptedActionSource(_playback, _first);
            long previous = source.Begin();
            Assert.That(source.Advance(previous, 0.75), Is.True);
            Assert.That(source.Cancel(previous), Is.True);
            Assert.That(source.Advance(previous, 1), Is.False);
            AssertPoseY(1.5f);

            long current = source.Begin();
            Assert.That(source.Advance(current, 0.25), Is.True);
            Assert.That(source.Cancel(previous), Is.False);
            Assert.That(source.Advance(previous, 1), Is.False);
            AssertPoseY(0.5f);
            Assert.That(source.Markers, Is.EqualTo(new[] { "start", "cue" }));
            Assert.That(source.Advance(current, 1), Is.True);
            Assert.That(source.Markers, Is.EqualTo(new[] { "start", "cue", "trail", "end" }));
            AssertPoseY(2f);
        }

        // Test-only provider model. Each test drives the actual KV mapper, cursor and PlayableGraph.
        private sealed class ScriptedActionSource
        {
            private readonly ClipPlayback _playback;
            private readonly AnimationClip _clip;
            private readonly ActionClipTimeMap _map;
            private readonly ActionMarkerCursor _cursor = new ActionMarkerCursor(
                new[] { (0d, "start"), (0.25, "cue"), (0.75, "trail"), (1d, "end") });

            private long _active;

            public ScriptedActionSource(ClipPlayback playback, AnimationClip clip)
            {
                _playback = playback;
                _clip = clip;
                _map = new ActionClipTimeMap(clip.length, 0d, 1d, new[] { (0d, 1d), (1d, 1d) });
            }

            public List<string> Markers { get; } = new List<string>();

            public long Begin()
            {
                _playback.Play(_clip);
                Markers.Clear();
                _active = _cursor.Restart();
                return _active;
            }

            public bool Advance(long action, double progress)
            {
                if (_active == 0 || action != _active)
                    return false;

                double clipTime = _map.SampleSeconds(progress);
                var markers = _cursor.Advance(action, progress);
                _playback.Seek((float)clipTime);
                foreach (var marker in markers)
                    Markers.Add(marker.Id);

                if (progress == 1d)
                    _active = 0;
                return true;
            }

            public bool Cancel(long action)
            {
                if (!_cursor.Cancel(action))
                    return false;
                _active = 0;
                return true;
            }
        }

        [Test]
        public void RealAction_WhenPausedAndCompleted_PublishesFinalMarkerBeforeCompletion()
        {
            var action = new ActionClock();
            var binding = new ActionPresentationBinding(_playback, _first);
            long id = action.Start(2d).Id;
            Assert.That(binding.Begin(action.Current), Is.True);

            Assert.That(action.TryAdvance(id, 0.5d, out var tick), Is.True);
            Assert.That(binding.Receive(tick), Is.True);
            AssertPoseY(0.5f);
            Assert.That(action.TrySetPaused(id, true, out var pause), Is.True);
            Assert.That(binding.Receive(pause), Is.True);
            Assert.That(action.TryAdvance(id, 5d, out var held), Is.True);
            Assert.That(binding.Receive(held), Is.True);
            AssertPoseY(0.5f);
            Assert.That(binding.Receipts, Is.EqualTo(new[] { "start", "marker:begin", "marker:cue" }));

            Assert.That(action.TrySetPaused(id, false, out var resume), Is.True);
            Assert.That(binding.Receive(resume), Is.True);
            Assert.That(action.TryAdvance(id, 5d, out var completed), Is.True);
            Assert.That(binding.Receive(completed), Is.True);
            Assert.That(binding.Receive(completed), Is.False);
            Assert.That(binding.Receipts, Is.EqualTo(new[]
                { "start", "marker:begin", "marker:cue", "marker:trail", "marker:end", "complete" }));
            AssertPoseY(2f);
            Assert.That(_target.transform.position, Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void RealAction_WhenReplaced_RejectsOldSnapshotsBeforeTouchingTheGraph()
        {
            var action = new ActionClock();
            var binding = new ActionPresentationBinding(_playback, _first);
            long previous = action.Start(1d).Id;
            Assert.That(binding.Begin(action.Current), Is.True);
            Assert.That(action.TryAdvance(previous, 0.5d, out var lateTick), Is.True);
            Assert.That(binding.Receive(lateTick), Is.True);
            AssertPoseY(1f);

            var replacement = action.Replace(previous, 2d, out var cancellation);
            Assert.That(binding.Begin(replacement), Is.False, "An active binding must receive cancellation first.");
            Assert.That(binding.Receive(cancellation), Is.True);
            AssertPoseY(1f);
            Assert.That(binding.Begin(replacement), Is.True);
            Assert.That(action.TryAdvance(replacement.Id, 0.5d, out var current), Is.True);
            Assert.That(binding.Receive(current), Is.True);
            AssertPoseY(0.5f);

            Assert.That(action.TryAdvance(previous, 1d, out _), Is.False);
            Assert.That(binding.Receive(lateTick), Is.False);
            Assert.That(binding.Receive(cancellation), Is.False);
            Assert.That(binding.Begin(replacement), Is.False);
            AssertPoseY(0.5f);
            Assert.That(binding.Receipts, Is.EqualTo(new[]
                { "start", "marker:begin", "marker:cue", "cancel", "start", "marker:begin", "marker:cue" }));
        }

        // Test-only wiring for one actor. Both endpoints use production implementations.
        private sealed class ActionPresentationBinding
        {
            private readonly ClipPlayback _playback;
            private readonly AnimationClip _clip;
            private readonly ActionClipTimeMap _map;
            private readonly ActionMarkerCursor _cursor = new ActionMarkerCursor(
                new[] { (0d, "begin"), (0.25, "cue"), (0.75, "trail"), (1d, "end") });

            private long _lastActionId;
            private long _markerSession;
            private bool _bound;

            public ActionPresentationBinding(ClipPlayback playback, AnimationClip clip)
            {
                _playback = playback;
                _clip = clip;
                _map = new ActionClipTimeMap(clip.length, 0d, 1d, new[] { (0d, 1d), (1d, 1d) });
            }

            public List<string> Receipts { get; } = new List<string>();

            public bool Begin(ActionClock.Snapshot snapshot)
            {
                if (_bound || snapshot.Id <= _lastActionId || snapshot.Status != ActionClock.State.Running ||
                    snapshot.Progress != 0d)
                    return false;

                _playback.Play(_clip);
                _lastActionId = snapshot.Id;
                _markerSession = _cursor.Restart();
                _bound = true;
                Receipts.Add("start");
                return Receive(snapshot);
            }

            public bool Receive(ActionClock.Snapshot snapshot)
            {
                if (!_bound || snapshot.Id != _lastActionId)
                    return false;
                if (snapshot.Status == ActionClock.State.Cancelled)
                {
                    _cursor.Cancel(_markerSession);
                    _bound = false;
                    Receipts.Add("cancel");
                    return true;
                }

                double seconds = _map.SampleSeconds(snapshot.Progress);
                var markers = _cursor.Advance(_markerSession, snapshot.Progress);
                _playback.Seek((float)seconds);
                foreach (var marker in markers)
                    Receipts.Add("marker:" + marker.Id);

                if (snapshot.Status == ActionClock.State.Completed)
                {
                    _bound = false;
                    Receipts.Add("complete");
                }

                return true;
            }
        }

        [Test]
        public void RuntimeBinding_WhenAnimatorHasLocomotionGraph_RejectsStartWithoutChangingPoseOrActionId()
        {
            _playback.SetSpeedBlend(_first, _second, 2f, 4f, 2f);
            _playback.Advance(0.25f);
            AssertPoseY(0.5f);
            var binding = _target.AddComponent<ActionKineVanceBinding>();

            Assert.Throws<InvalidOperationException>(() => StartBoundAction(binding, _second));
            Assert.That(binding.Current.Id, Is.Zero);
            Assert.That(_animator.hasBoundPlayables, Is.True);
            AssertPoseY(0.5f);
            _playback.Advance(0.25f);
            AssertPoseY(1f);

            _playback.Stop();
            Assert.That(StartBoundAction(binding, _second).Snapshot.Id, Is.EqualTo(1L));
            AssertPoseY(4f);
        }

        [Test]
        public void RuntimeBinding_WhenLocomotionYieldsAndResumes_RestoresSavedPhaseOnSameAnimator()
        {
            var gait = new GaitCycle(0.10, 0.65, 0.70, 0.22);
            const double phase = 0.25d;
            _playback.Play(_first);
            _playback.Advance(0.25f);
            AssertPoseY(0.5f);
            _playback.SetSpeedBlend(_first, _second, 2f, 4f, 2f);
            _playback.SampleSpeedBlendPhase(gait, gait, phase);
            float locomotionPose = _marker.localPosition.y;
            float locomotionTime = _playback.TimeSeconds;

            var binding = _target.AddComponent<ActionKineVanceBinding>();
            _playback.Stop();
            Assert.That(_animator.hasBoundPlayables, Is.False);
            var start = StartBoundAction(binding, _second);
            Assert.That(start.Markers[0].Id, Is.EqualTo("begin"));
            AssertPoseY(4f);

            Assert.That(binding.TryAdvance(start.Snapshot.Id, 0.5d, out var running), Is.True);
            Assert.That(running.Markers.IsEmpty, Is.True);
            AssertPoseY(3f);
            Assert.That(binding.TryAdvance(start.Snapshot.Id, 0.5d, out var completed), Is.True);
            Assert.That(completed.Markers.Length, Is.EqualTo(1));
            Assert.That(completed.Markers[0].Id, Is.EqualTo("end"));
            Assert.That(completed.Snapshot.Status, Is.EqualTo(ActionClock.State.Completed));
            AssertPoseY(2f);

            binding.enabled = false;
            Assert.That(_animator.hasBoundPlayables, Is.False);
            _playback.SetSpeedBlend(_first, _second, 2f, 4f, 2f);
            _playback.SampleSpeedBlendPhase(gait, gait, phase);
            Assert.That(_animator.hasBoundPlayables, Is.True);
            Assert.That(_playback.TimeSeconds, Is.EqualTo(locomotionTime).Within(0.001f));
            AssertPoseY(locomotionPose);
        }

        [Test]
        public void RuntimeBinding_WhenCompletedAndRecreated_HoldsPoseUntilReleaseAndScopesIdToNewBinding()
        {
            var binding = _target.AddComponent<ActionKineVanceBinding>();
            long id = StartBoundAction(binding, _second).Snapshot.Id;
            Assert.That(binding.TryAdvance(id, 1d, out var completed), Is.True);
            Assert.That(completed.Snapshot.Status, Is.EqualTo(ActionClock.State.Completed));
            Assert.That(completed.Markers[0].Id, Is.EqualTo("end"));

            Assert.That(binding.TryAdvance(id, 1d, out var ignored), Is.False);
            Assert.That(ignored.Markers.IsEmpty, Is.True);
            Assert.That(binding.TryCancel(id, out _), Is.False);
            Assert.That(_animator.hasBoundPlayables, Is.True);
            AssertPoseY(2f);

            Object.DestroyImmediate(binding);
            Assert.That(binding == null, Is.True);
            Assert.That(_animator.hasBoundPlayables, Is.False);

            var nextBinding = _target.AddComponent<ActionKineVanceBinding>();
            var next = StartBoundAction(nextBinding, _first);
            Assert.That(next.Snapshot.Id, Is.EqualTo(id));
            Assert.That(next.Markers[0].Id, Is.EqualTo("begin"));
            AssertPoseY(0f);
            Assert.That(nextBinding.TryAdvance(next.Snapshot.Id, 0.25d, out _), Is.True);
            AssertPoseY(0.5f);
        }

        [TestCase(0f)]
        [TestCase(.05f)]
        [TestCase(.1f)]
        [TestCase(.2f)]
        public void PunchHandoff_WhenStationary_BlendsFromTerminalPoseWithoutDelayingCues(float fade)
        {
            _playback.Dispose();
            var player = _target.AddComponent<CharacterActionPlayer>();
            player.ConfigureTransitions(fade, 0, 0);
            var rate = new[] { (0d, 1d), (1d, 1d) };
            var cues = new List<string>();
            player.Marker += (_, cue) => cues.Add(cue);
            long first = player.StartClip(_first, 1, 0, 1, rate, new[] { (1d, "release") });
            long second = 0;
            player.Finished += result =>
            {
                if (result.Id != first) return;
                AssertPoseY(2);
                second = player.StartClip(_second, 1, 0, 1, rate,
                    new[] { (0d, "begin"), (.025d, "strike"), (1d, "end") });
            };
            Assert.That(player.Advance(first, 1), Is.True);
            AssertPoseY(fade == 0 ? 4 : 2);
            Assert.That(cues, Is.EqualTo(new[] { "release", "begin" }));
            Assert.That(player.Advance(first, 1), Is.False);
            double half = fade > 0 ? fade / 2d : .025;
            Assert.That(player.Advance(second, half), Is.True);
            Assert.That(cues, Is.EqualTo(new[] { "release", "begin", "strike" }));
            float incoming = 4 - 2 * (float)half;
            AssertPoseY(fade > 0 ? (2 + incoming) * .5f : incoming);
            Assert.That(player.Advance(second, half), Is.True);
            AssertPoseY(4 - 4 * (float)half);
            Assert.That(player.Advance(second, 1 - 2 * half), Is.True);
            Assert.That(cues, Is.EqualTo(new[] { "release", "begin", "strike", "end" }));
            Assert.That(_animator.hasBoundPlayables, Is.False);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PunchHandoff_WhenNoSuccessor_ReleasesGraphEvenIfListenerThrows(bool throws)
        {
            _playback.Dispose();
            var player = _target.AddComponent<CharacterActionPlayer>();
            player.ConfigureTransitions(.1f, 0, 0);
            long first = StartInputTest(player);
            if (throws)
            {
                player.Finished += _ => throw new InvalidOperationException("test listener");
                Assert.Throws<InvalidOperationException>(() => player.Advance(first, 1));
            }
            else Assert.That(player.Advance(first, 1), Is.True);
            Assert.That(_animator.hasBoundPlayables, Is.False);
        }

        [Test]
        public void PunchHandoff_WhenCancelled_DoesNotRetainStationaryPose()
        {
            _playback.Dispose();
            var player = _target.AddComponent<CharacterActionPlayer>();
            player.ConfigureTransitions(.1f, 0, 0);
            long first = StartInputTest(player);
            Assert.That(player.Advance(first, .5), Is.True);
            Assert.That(player.Cancel(first), Is.True);
            Assert.That(_animator.hasBoundPlayables, Is.False);
        }

        private CharacterActionPlayer BeginInterruptedFade(out long secondId)
        {
            _playback.Dispose();
            var player = _target.AddComponent<CharacterActionPlayer>();
            player.ConfigureTransitions(.25f, 0, 0);
            var rate = new[] { (0d, 1d), (1d, 1d) };
            long first = player.StartClip(_first, 1, 0, 1, rate, Array.Empty<(double, string)>());
            long second = 0;
            player.Finished += result =>
            {
                if (result.Id == first)
                    second = player.StartClip(_second, 1, 0, 1, rate,
                        new[] { (.125, "interrupt"), (.1875, "old") });
            };
            Assert.That(player.Advance(first, 1), Is.True);
            Assert.That(player.Advance(second, .0625), Is.True);
            AssertPoseY(2.46875f); // 75% of 2 plus 25% of 3.875
            secondId = second;
            return player;
        }

        [Test]
        public void BlendInterrupt_WhenPaused_FreezesWeightsClockAndMarkers()
        {
            var player = BeginInterruptedFade(out long second);
            var binding = _target.GetComponent<ActionKineVanceBinding>();
            var cues = new List<string>();
            player.Marker += (_, cue) => cues.Add(cue);
            Assert.That(binding.TrySetPaused(second, true, out _), Is.True);
            Assert.That(player.Advance(second, 4), Is.True);
            Assert.That(binding.Current.ElapsedSeconds, Is.EqualTo(.0625));
            AssertPoseY(2.46875f);
            Assert.That(cues, Is.Empty);
            Assert.That(binding.TrySetPaused(second, false, out _), Is.True);
            Assert.That(player.Advance(second, .0625), Is.True);
            AssertPoseY(2.875f);
            Assert.That(cues, Is.EqualTo(new[] { "interrupt" }));
            Assert.That(player.Advance(second, .125), Is.True);
            AssertPoseY(3.5f);
            Assert.That(cues, Is.EqualTo(new[] { "interrupt", "old" }));
        }

        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void BlendInterrupt_WhenThirdActionStarts_InheritsOnlyOptedInPose(bool blend, bool paused)
        {
            var player = BeginInterruptedFade(out long second);
            var binding = _target.GetComponent<ActionKineVanceBinding>();
            if (paused)
                Assert.That(binding.TrySetPaused(second, true, out _), Is.True);
            player.ConfigureTransitions(blend ? .25f : 0, 0, 0);
            long third = 0;
            var cues = new List<string>();
            player.Marker += (_, cue) => cues.Add(cue);
            player.Finished += result =>
            {
                if (result.Id != second) return;
                Assert.That(result.Status, Is.EqualTo(ActionClock.State.Cancelled));
                third = StartInputTest(player);
            };
            Assert.That(player.Cancel(second), Is.True);
            Assert.That(third, Is.GreaterThan(second));
            AssertPoseY(blend ? 2.46875f : 0);
            Assert.That(player.Cancel(second), Is.False);
            Assert.That(player.Advance(second, 1), Is.False);
            Assert.That(player.Advance(third, .0625), Is.True);
            // The oldest source expires on its original deadline, not a fresh .25 seconds.
            AssertPoseY(blend ? 2f * .5f + 3.875f * .1875f + .125f * .3125f : .125f);
            Assert.That(player.Advance(third, .1875), Is.True);
            AssertPoseY(.5f);
            Assert.That(player.Advance(third, .75), Is.True);
            Assert.That(cues, Is.EqualTo(new[] { "input+", "input-" }));
            Assert.That(_animator.hasBoundPlayables, Is.False);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void BlendInterrupt_WhenNoSuccessor_ReleasesOnCancellation(bool throws)
        {
            var player = BeginInterruptedFade(out long second);
            int cancellations = 0;
            player.Finished += result =>
            {
                Assert.That(result.Status, Is.EqualTo(ActionClock.State.Cancelled));
                cancellations++;
                if (throws) throw new InvalidOperationException("cancel listener");
            };
            if (throws)
                Assert.Throws<InvalidOperationException>(() => player.Cancel(second));
            else Assert.That(player.Cancel(second), Is.True);
            Assert.That(player.Cancel(second), Is.False);
            Assert.That(cancellations, Is.EqualTo(1));
            Assert.That(_animator.hasBoundPlayables, Is.False);
        }

        [Test]
        public void BlendInterrupt_WhenMarkerCancels_DropsRemainderOfOldBatch()
        {
            var player = BeginInterruptedFade(out long second);
            var cues = new List<string>();
            long third = 0;
            player.Finished += result =>
            {
                if (result.Id == second) third = StartInputTest(player);
            };
            player.Marker += (id, cue) =>
            {
                cues.Add(cue);
                if (id == second && cue == "interrupt")
                    Assert.That(player.Cancel(id), Is.True);
            };
            Assert.That(player.Advance(second, .125), Is.True);
            AssertPoseY(2 * .25f + 3.625f * .75f);
            Assert.That(player.Advance(third, 1), Is.True);
            Assert.That(cues, Is.EqualTo(new[] { "interrupt", "input+", "input-" }));
        }

        [UnityTest]
        public IEnumerator BlendInterrupt_WhenRepeated_RetiresGraphsAfterFrameEnd()
        {
            _playback.Dispose();
            int before = UnityEditor.Playables.Utility.GetAllGraphs().Length;
            var player = _target.AddComponent<CharacterActionPlayer>();
            player.ConfigureTransitions(.125f, 0, 0);
            long active = 0;
            bool chain = false;
            player.Finished += result =>
            {
                if (chain) active = StartInputTest(player);
            };
            for (int cycle = 0; cycle < 32; cycle++)
            {
                active = StartInputTest(player);
                chain = true;
                for (int n = 0; n < 6; n++)
                {
                    long old = active;
                    Assert.That(player.Advance(old, .03125), Is.True);
                    Assert.That(player.Cancel(old), Is.True);
                    Assert.That(active, Is.GreaterThan(old));
                    Assert.That(_animator.hasBoundPlayables, Is.True);
                }
                chain = false;
                Assert.That(player.Cancel(active), Is.True);
                Assert.That(_animator.hasBoundPlayables, Is.False);
            }
            yield return null;
            Assert.That(UnityEditor.Playables.Utility.GetAllGraphs().Length, Is.EqualTo(before));
        }

        private long StartInputTest(CharacterActionPlayer player) =>
            player.StartClip(_first, 1, 0, 1, new[] { (0d, 1d), (1d, 1d) },
                new[] { (.25, "input+"), (.75, "input-") });

        [TestCase(.125, .5, .625, 2)]
        [TestCase(.25, .5, .749, 1)]
        [TestCase(.125, .24, .25, 3)]
        [TestCase(.125, .75, .875, 0)]
        [TestCase(.25, .25, .25, 1)]
        [TestCase(.75, .75, .75, 0)]
        public void BurstInput_WhenMultiplePressesArrive_AdmitsFirstValidOnce(
            double first, double second, double third, int expected)
        {
            _playback.Dispose();
            var player = _target.AddComponent<CharacterActionPlayer>();
            using var probe = new ActionWindowProbe(player);
            var cues = new List<string>();
            player.Marker += (_, cue) => cues.Add(cue);
            int consumed = 0;
            probe.FollowUp += _ => consumed++;
            long id = StartInputTest(player);
            long winner = probe.AdvanceWithPresses(id, .875, (1, first), (2, second), (3, third));
            Assert.That(winner, Is.EqualTo(expected));
            Assert.That(probe.Pending, Is.EqualTo(expected != 0));
            Assert.That(probe.Input, Is.False);
            Assert.That(cues, Is.EqualTo(new[] { "input+", "input-" }));
            Assert.That(probe.AdvanceWithPresses(id, .125), Is.Zero);
            Assert.That(consumed, Is.EqualTo(expected == 0 ? 0 : 1));
            Assert.That(probe.Pending, Is.False);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void BurstInput_WhenRejectedEventRepeats_UsesOriginalTimeAndStableOrder(bool split)
        {
            _playback.Dispose();
            var player = _target.AddComponent<CharacterActionPlayer>();
            using var probe = new ActionWindowProbe(player);
            long id = StartInputTest(player);
            if (split)
                Assert.That(probe.AdvanceWithPresses(id, .125, (7, .125)), Is.Zero);
            double at = split ? .125 : .25;
            long winner = probe.AdvanceWithPresses(id, .5, (7, split ? 0 : .125), (7, at), (9, at), (3, at));
            Assert.That(winner, Is.EqualTo(9));
            Assert.That(probe.Pending, Is.True);
            Assert.That(player.Cancel(id), Is.True);
            long next = StartInputTest(player);
            Assert.That(probe.AdvanceWithPresses(next, .5, (7, .25)), Is.EqualTo(7));
        }

        [TestCase(.125, 2)]
        [TestCase(.625, 0)]
        [TestCase(.625, -1)]
        [TestCase(.875, 2)]
        [TestCase(double.NaN, 2)]
        [TestCase(double.PositiveInfinity, 2)]
        public void BurstInput_WhenTailIsInvalid_RejectsWholeBatchBeforeMarkers(double tail, long eventId)
        {
            _playback.Dispose();
            var player = _target.AddComponent<CharacterActionPlayer>();
            var binding = _target.GetComponent<ActionKineVanceBinding>();
            using var probe = new ActionWindowProbe(player);
            long id = StartInputTest(player);
            int cues = 0;
            player.Marker += (_, __) => cues++;
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                probe.AdvanceWithPresses(id, .75, (1, .25), (eventId, tail)));
            Assert.That(binding.Current.ElapsedSeconds, Is.Zero);
            Assert.That(cues, Is.Zero);
            Assert.That(probe.Pending, Is.False);
            Assert.That(probe.AdvanceWithPresses(id, .75, (1, .25)), Is.EqualTo(1));
        }

        [Test]
        public void BurstInput_WhenMarkerMutatesCallerArray_UsesValidatedSnapshot()
        {
            _playback.Dispose();
            var player = _target.AddComponent<CharacterActionPlayer>();
            using var probe = new ActionWindowProbe(player);
            long id = StartInputTest(player);
            var events = new[] { (1L, .125), (2L, .5), (3L, .625) };
            player.Marker += (_, __) => events[2] = (4L, double.NaN);
            Assert.That(probe.AdvanceWithPresses(id, .875, events), Is.EqualTo(2));
            Assert.That(double.IsNaN(events[2].Item2), Is.True);
        }

        [TestCase("input+", 0)]
        [TestCase("input-", 1)]
        public void BurstInput_WhenCancelledOnMarker_StopsBeforeReplacement(string cue, int admitted)
        {
            _playback.Dispose();
            var player = _target.AddComponent<CharacterActionPlayer>();
            var binding = _target.GetComponent<ActionKineVanceBinding>();
            using var probe = new ActionWindowProbe(player);
            probe.FollowUp += _ => Assert.Fail("Cancelled burst escaped");
            long id = StartInputTest(player);
            long next = 0;
            player.Marker += (owner, marker) =>
            {
                if (owner != id || marker != cue) return;
                Assert.That(player.Cancel(owner), Is.True);
                next = StartInputTest(player);
            };
            Assert.That(probe.AdvanceWithPresses(id, 1.25, (1, .25), (2, .75), (3, 1.125)), Is.EqualTo(admitted));
            Assert.That(next, Is.GreaterThan(id));
            Assert.That(binding.Current.ElapsedSeconds, Is.Zero);
            Assert.That(probe.Pending, Is.False);
            Assert.That(probe.AdvanceWithPresses(next, .5, (3, .25)), Is.EqualTo(3));
        }

        [Test]
        public void BurstInput_WhenCompletedMidBatch_DoesNotForwardEventsOrAdvanceNewOwner()
        {
            _playback.Dispose();
            var player = _target.AddComponent<CharacterActionPlayer>();
            var binding = _target.GetComponent<ActionKineVanceBinding>();
            using var probe = new ActionWindowProbe(player);
            long id = StartInputTest(player);
            int consumed = 0;
            probe.FollowUp += owner =>
            {
                Assert.That(owner, Is.EqualTo(id));
                consumed++;
                StartInputTest(player);
            };
            Assert.That(probe.AdvanceWithPresses(id, 1.75, (1, .5), (2, 1), (3, 1.5)), Is.EqualTo(1));
            Assert.That(consumed, Is.EqualTo(1));
            Assert.That(probe.AdvanceWithPresses(id, .5, (3, .25)), Is.Zero);
            Assert.That(binding.Current.ElapsedSeconds, Is.Zero);
            Assert.That(probe.Pending, Is.False);
            Assert.That(player.Advance(binding.Current.Id, 1), Is.True);
            Assert.That(consumed, Is.EqualTo(1));
        }

        [Test]
        public void BurstInput_WhenPaused_DoesNotReplayIgnoredEventsOnResume()
        {
            _playback.Dispose();
            var player = _target.AddComponent<CharacterActionPlayer>();
            var binding = _target.GetComponent<ActionKineVanceBinding>();
            using var probe = new ActionWindowProbe(player);
            long id = StartInputTest(player);
            Assert.That(player.Advance(id, .25), Is.True);
            Assert.That(binding.TrySetPaused(id, true, out _), Is.True);
            Assert.That(probe.AdvanceWithPresses(id, .5, (1, 0), (2, .125)), Is.Zero);
            Assert.That(binding.Current.ElapsedSeconds, Is.EqualTo(.25));
            Assert.That(binding.TrySetPaused(id, false, out _), Is.True);
            Assert.That(probe.AdvanceWithPresses(id, .25, (2, 0), (1, .125), (3, .25)), Is.EqualTo(3));
        }

        [TestCase(.875, .5, false, true)]
        [TestCase(.5, .125, true, false)]
        [TestCase(.875, .25, false, true)]
        [TestCase(.875, .749, false, true)]
        [TestCase(.875, .75, false, false)]
        [TestCase(.25, .25, true, true)]
        [TestCase(.875, .875, false, false)]
        public void TimestampedInput_WhenOneFrameSpansMarkers_MatchesEventTime(
            double end, double press, bool polled, bool expected)
        {
            _playback.Dispose();
            var player = _target.AddComponent<CharacterActionPlayer>();
            var binding = _target.GetComponent<ActionKineVanceBinding>();
            using var probe = new ActionWindowProbe(player);
            long baseline = StartInputTest(player);
            Assert.That(player.Advance(baseline, end), Is.True);
            Assert.That(probe.TryPress(baseline), Is.EqualTo(polled));
            Assert.That(player.Cancel(baseline), Is.True);

            int consumed = 0;
            probe.FollowUp += _ => consumed++;
            var cues = new List<string>();
            player.Marker += (_, cue) => cues.Add(cue);
            long id = StartInputTest(player);
            Assert.That(probe.AdvanceWithPress(id, end, press), Is.EqualTo(expected));
            Assert.That(binding.Current.ElapsedSeconds, Is.EqualTo(end).Within(1e-12));
            Assert.That(probe.Pending, Is.EqualTo(expected));
            Assert.That(player.Advance(id, 1 - end), Is.True);
            Assert.That(cues, Is.EqualTo(new[] { "input+", "input-" }));
            Assert.That(consumed, Is.EqualTo(expected ? 1 : 0));
        }

        [TestCase(-.01, 0)]
        [TestCase(double.PositiveInfinity, .1)]
        [TestCase(double.NaN, .1)]
        [TestCase(.8, -.1)]
        [TestCase(.8, .81)]
        [TestCase(.8, double.NaN)]
        public void TimestampedInput_WhenInvalid_DoesNotPartiallyAdvance(double step, double offset)
        {
            _playback.Dispose();
            var player = _target.AddComponent<CharacterActionPlayer>();
            var binding = _target.GetComponent<ActionKineVanceBinding>();
            using var probe = new ActionWindowProbe(player);
            long id = StartInputTest(player);
            Assert.Throws<ArgumentOutOfRangeException>(() => probe.AdvanceWithPress(id, step, offset));
            Assert.That(binding.Current.ElapsedSeconds, Is.Zero);
            Assert.That(probe.Input || probe.Pending, Is.False);
        }

        [Test]
        public void TimestampedInput_WhenPaused_IgnoresPressAndPreservesClock()
        {
            _playback.Dispose();
            var player = _target.AddComponent<CharacterActionPlayer>();
            var binding = _target.GetComponent<ActionKineVanceBinding>();
            using var probe = new ActionWindowProbe(player);
            int consumed = 0;
            probe.FollowUp += _ => consumed++;
            long id = StartInputTest(player);
            Assert.That(player.Advance(id, .25), Is.True);
            Assert.That(binding.TrySetPaused(id, true, out _), Is.True);
            Assert.That(probe.AdvanceWithPress(id, 2, .25), Is.False);
            Assert.That(binding.Current.ElapsedSeconds, Is.EqualTo(.25));
            Assert.That(probe.Pending, Is.False);
            Assert.That(binding.TrySetPaused(id, false, out _), Is.True);
            Assert.That(probe.AdvanceWithPress(id, .625, 0), Is.True);
            Assert.That(binding.Current.ElapsedSeconds, Is.EqualTo(.875));
            Assert.That(probe.AdvanceWithPress(id, .125, .125), Is.False);
            Assert.That(consumed, Is.EqualTo(1));
        }

        [TestCase(.25, false)]
        [TestCase(.75, true)]
        public void TimestampedInput_WhenCancelledDuringSplit_DoesNotAdvanceReplacement(
            double cancelAt, bool admitted)
        {
            _playback.Dispose();
            var player = _target.AddComponent<CharacterActionPlayer>();
            var binding = _target.GetComponent<ActionKineVanceBinding>();
            using var probe = new ActionWindowProbe(player);
            long id = StartInputTest(player);
            long next = 0;
            probe.FollowUp += _ => Assert.Fail("Cancelled input escaped");
            player.Marker += (owner, cue) =>
            {
                if (owner != id || cue != (cancelAt == .25 ? "input+" : "input-")) return;
                Assert.That(player.Cancel(id), Is.True);
                next = StartInputTest(player);
            };
            Assert.That(probe.AdvanceWithPress(id, .875, .5), Is.EqualTo(admitted));
            Assert.That(probe.Pending, Is.False);
            Assert.That(next, Is.GreaterThan(id));
            Assert.That(probe.AdvanceWithPress(id, .5, .25), Is.False);
            Assert.That(binding.Current.Id, Is.EqualTo(next));
            Assert.That(binding.Current.ElapsedSeconds, Is.Zero);
        }

        [TestCase(.5, true)]
        [TestCase(1, false)]
        [TestCase(1.125, false)]
        public void TimestampedInput_WhenFrameCrossesCompletion_StopsAtOriginalOwner(double press, bool expected)
        {
            _playback.Dispose();
            var player = _target.AddComponent<CharacterActionPlayer>();
            var binding = _target.GetComponent<ActionKineVanceBinding>();
            using var probe = new ActionWindowProbe(player);
            int consumed = 0;
            long first = StartInputTest(player);
            probe.FollowUp += id =>
            {
                Assert.That(id, Is.EqualTo(first));
                consumed++;
                StartInputTest(player);
            };
            Assert.That(probe.AdvanceWithPress(first, 1.5, press), Is.EqualTo(expected));
            Assert.That(probe.AdvanceWithPress(first, .5, .25), Is.False);
            Assert.That(consumed, Is.EqualTo(expected ? 1 : 0));
            Assert.That(binding.Current.Id == first, Is.EqualTo(!expected));
            Assert.That(binding.Current.ElapsedSeconds, Is.EqualTo(expected ? 0 : 1));
            Assert.That(probe.Pending, Is.False);
        }

        [TestCase(.125, false)]
        [TestCase(.25, true)]
        [TestCase(.5, true)]
        [TestCase(.749, true)]
        [TestCase(.75, false)]
        [TestCase(.875, false)]
        public void BufferedInput_WhenSampledAfterTick_UsesHalfOpenWindow(double at, bool accepted)
        {
            _playback.Dispose();
            var player = _target.AddComponent<CharacterActionPlayer>();
            using var probe = new ActionWindowProbe(player);
            int consumed = 0;
            long next = 0;
            long first = StartInputTest(player);
            probe.FollowUp += source =>
            {
                Assert.That(source, Is.EqualTo(first));
                Assert.That(probe.Pending, Is.False);
                Assert.That(probe.Input, Is.False);
                consumed++;
                next = player.StartClip(_second, 1, 0, 1, new[] { (0d, 1d), (1d, 1d) },
                    Array.Empty<(double, string)>());
            };
            Assert.That(player.Advance(first, at), Is.True);
            Assert.That(probe.TryPress(first), Is.EqualTo(accepted));
            Assert.That(probe.TryPress(first), Is.False);
            Assert.That(player.Advance(first, .875 - at), Is.True);
            Assert.That(probe.Input, Is.False);
            Assert.That(probe.Pending, Is.EqualTo(accepted));
            Assert.That(consumed, Is.Zero);
            Assert.That(player.Advance(first, .125), Is.True);
            Assert.That(probe.TryPress(first), Is.False);
            Assert.That(probe.Pending, Is.False);
            if (accepted)
            {
                Assert.That(next, Is.GreaterThan(first));
                AssertPoseY(4);
                Assert.That(player.Advance(next, .5), Is.True);
                AssertPoseY(3);
                Assert.That(player.Advance(next, .5), Is.True);
            }
            else
                Assert.That(next, Is.Zero);
            Assert.That(consumed, Is.EqualTo(accepted ? 1 : 0));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void BufferedInput_WhenInterrupted_DropsPendingAndRejectsStalePress(bool disable)
        {
            _playback.Dispose();
            var player = _target.AddComponent<CharacterActionPlayer>();
            using var probe = new ActionWindowProbe(player);
            int consumed = 0;
            probe.FollowUp += _ => consumed++;
            long first = StartInputTest(player);
            Assert.That(player.Advance(first, .25), Is.True);
            Assert.That(probe.TryPress(first), Is.True);
            if (disable)
            {
                player.enabled = false;
                player.enabled = true;
            }
            else
                Assert.That(player.Cancel(first), Is.True);
            Assert.That(probe.Pending, Is.False);
            long replay = StartInputTest(player);
            Assert.That(player.Advance(replay, .5), Is.True);
            Assert.That(probe.TryPress(first), Is.False);
            Assert.That(player.Advance(replay, .5), Is.True);
            Assert.That(consumed, Is.Zero);
        }

        [Test]
        public void BufferedInput_WhenPaused_RejectsNewPressButRetainsAcceptedOne()
        {
            _playback.Dispose();
            var player = _target.AddComponent<CharacterActionPlayer>();
            var binding = _target.GetComponent<ActionKineVanceBinding>();
            using var probe = new ActionWindowProbe(player);
            int consumed = 0;
            probe.FollowUp += _ => consumed++;
            long id = StartInputTest(player);
            Assert.That(player.Advance(id, .375), Is.True);
            Assert.That(binding.TrySetPaused(id, true, out _), Is.True);
            Assert.That(probe.TryPress(id), Is.False);
            Assert.That(binding.TrySetPaused(id, false, out _), Is.True);
            Assert.That(probe.TryPress(id), Is.True);
            Assert.That(binding.TrySetPaused(id, true, out _), Is.True);
            Assert.That(player.Advance(id, 4), Is.True);
            Assert.That(probe.Pending, Is.True);
            Assert.That(binding.TrySetPaused(id, false, out _), Is.True);
            Assert.That(player.Advance(id, .625), Is.True);
            Assert.That(consumed, Is.EqualTo(1));
        }

        [Test]
        public void BufferedInput_WhenEarlierListenerStartsReplacement_DoesNotStealOwnership()
        {
            _playback.Dispose();
            var player = _target.AddComponent<CharacterActionPlayer>();
            long replay = 0;
            player.Finished += _ =>
            {
                if (replay == 0)
                    replay = StartInputTest(player);
            };
            using var probe = new ActionWindowProbe(player);
            var sources = new List<long>();
            probe.FollowUp += sources.Add;
            long first = StartInputTest(player);
            Assert.That(player.Advance(first, .25), Is.True);
            Assert.That(probe.TryPress(first), Is.True);
            Assert.That(player.Advance(first, .75), Is.True);
            Assert.That(replay, Is.GreaterThan(first));
            Assert.That(probe.Pending, Is.False);
            Assert.That(sources, Is.Empty);
            Assert.That(player.Advance(replay, .25), Is.True);
            Assert.That(probe.TryPress(replay), Is.True);
            Assert.That(player.Advance(replay, .75), Is.True);
            CollectionAssert.AreEqual(new[] { replay }, sources);
        }

        [TestCase(.5, false)]
        [TestCase(.375, true)]
        public void Windows_WhenSecondStarts_TrackChannelsIndependently(double inputStart, bool overlap)
        {
            _playback.Dispose();
            var player = _target.AddComponent<CharacterActionPlayer>();
            using var probe = new ActionWindowProbe(player);
            var markers = overlap
                ? new[] { (0d, "attack+"), (inputStart, "input+"), (.5, "attack-"), (.75, "input-") }
                : new[] { (0d, "attack+"), (.5, "attack-"), (inputStart, "input+"), (.75, "input-") };
            long id = player.StartClip(_first, 1, 0, 1, new[] { (0d, 1d), (1d, 1d) }, markers);
            Assert.That((probe.Attack, probe.Input), Is.EqualTo((true, false)));
            Assert.That(player.Advance(id, .375), Is.True);
            Assert.That((probe.Attack, probe.Input), Is.EqualTo((true, overlap)));
            Assert.That(player.Advance(id, .125), Is.True);
            Assert.That((probe.Attack, probe.Input), Is.EqualTo((false, true)));
            Assert.That(player.Advance(id, .25), Is.True);
            Assert.That((probe.Attack, probe.Input), Is.EqualTo((false, false)));
            Assert.That(player.Advance(id, .25), Is.True);
        }

        [TestCase(1)]
        [TestCase(7)]
        [TestCase(120)]
        public void Windows_WhenStepSkipsEdges_IntegrateCoverageIncludingOverlap(int steps)
        {
            _playback.Dispose();
            var player = _target.AddComponent<CharacterActionPlayer>();
            var binding = _target.GetComponent<ActionKineVanceBinding>();
            using var probe = new ActionWindowProbe(player);
            var log = new List<string>();
            player.Marker += (_, cue) => log.Add(cue);
            long id = player.StartClip(_first, 2, 0, 1, new[] { (0d, .25), (1d, 1.75) },
                new[] { (.25, "attack+"), (.375, "input+"), (.5, "attack-"), (.75, "input-") });
            double attack = 0, input = 0, both = 0;
            for (int i = 1; i <= steps; i++)
            {
                var previous = binding.Current;
                Assert.That(player.Advance(id, 2d * i / steps - previous.ElapsedSeconds), Is.True);
                var next = binding.Current;
                double Measure(double enter, double exit) => ActionWindowProbe.CoveredSeconds(
                    previous.Progress, next.Progress, enter, exit, next.DurationSeconds);
                attack += Measure(.25, .5);
                input += Measure(.375, .75);
                both += Measure(.375, .5);
            }
            Assert.That((probe.Attack, probe.Input), Is.EqualTo((false, false)));
            CollectionAssert.AreEqual(new[] { "attack+", "input+", "attack-", "input-" }, log);
            Assert.That(attack, Is.EqualTo(.5).Within(1e-12));
            Assert.That(input, Is.EqualTo(.75).Within(1e-12));
            Assert.That(both, Is.EqualTo(.25).Within(1e-12));
            Assert.That(attack + input - both, Is.EqualTo(1).Within(1e-12));
            Assert.That(ActionWindowProbe.CoveredSeconds(.4, .4, .25, .5, 2), Is.Zero);
            Assert.Throws<ArgumentException>(() => ActionWindowProbe.CoveredSeconds(.5, .4, .25, .5, 2));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Windows_WhenCancelledFromMarker_KeepNewRunDespiteSubscriberOrder(bool observerFirst)
        {
            _playback.Dispose();
            var player = _target.AddComponent<CharacterActionPlayer>();
            using var early = observerFirst ? new ActionWindowProbe(player) : null;
            var rates = new[] { (0d, 1d), (1d, 1d) };
            long replay = 0;
            player.Marker += (id, cue) =>
            {
                if (cue == "input+")
                    Assert.That(player.Cancel(id), Is.True);
            };
            player.Finished += s =>
            {
                if (s.Status == ActionClock.State.Cancelled)
                    replay = player.StartClip(_second, 1, 0, 1, rates, new[] { (0d, "attack+"), (.5, "attack-") });
            };
            using var late = observerFirst ? null : new ActionWindowProbe(player);
            var probe = early ?? late;
            long first = player.StartClip(_first, 1, 0, 1, rates,
                new[] { (.125, "attack+"), (.25, "input+"), (.5, "attack-"), (.75, "input-") });
            Assert.That(player.Advance(first, .875), Is.True);
            Assert.That(replay, Is.GreaterThan(first));
            Assert.That((probe.Attack, probe.Input), Is.EqualTo((true, false)));
            Assert.That(player.Advance(first, 1), Is.False);
            Assert.That(player.Advance(replay, .5), Is.True);
            Assert.That((probe.Attack, probe.Input), Is.EqualTo((false, false)));
            Assert.That(player.Advance(replay, .5), Is.True);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Window_WhenInterruptedInside_CleansUpAndIsolatesReplay(bool disable)
        {
            _playback.Dispose();
            var player = _target.AddComponent<CharacterActionPlayer>();
            var binding = _target.GetComponent<ActionKineVanceBinding>();
            long open = 0;
            var log = new List<(long, string)>();
            player.Marker += (id, cue) =>
            {
                log.Add((id, cue));
                Assert.That(open, Is.EqualTo(cue == "enter" ? 0 : id));
                open = cue == "enter" ? id : 0;
            };
            player.Finished += state =>
            {
                // Consumer owns the window. Cancellation does not synthesize future markers.
                if (open == state.Id)
                    open = 0;
                log.Add((state.Id, state.Status.ToString()));
            };
            long Start() => player.StartClip(_first, 1, 0, 1, new[] { (0d, 1d), (1d, 1d) },
                new[] { (.25, "enter"), (.5, "exit") });
            long first = Start();
            Assert.That(player.Advance(first, .25), Is.True);
            Assert.That(binding.TrySetPaused(first, true, out _), Is.True);
            Assert.That(player.Advance(first, 2), Is.True);
            Assert.That(open, Is.EqualTo(first));
            Assert.That(log.Count, Is.EqualTo(1));
            if (disable)
            {
                player.enabled = false;
                player.enabled = true;
            }
            else
                Assert.That(player.Cancel(first), Is.True);
            Assert.That(open, Is.Zero);
            long replay = Start();
            Assert.That(replay, Is.GreaterThan(first));
            Assert.That(player.Cancel(first), Is.False);
            Assert.That(player.Advance(first, 1), Is.False);
            Assert.That(player.Advance(replay, .875), Is.True);
            Assert.That(open, Is.Zero);
            Assert.That(player.Advance(replay, .125), Is.True);
            CollectionAssert.AreEqual(new[]
            {
                (first, "enter"), (first, "Cancelled"),
                (replay, "enter"), (replay, "exit"), (replay, "Completed")
            }, log);
        }

        [Test]
        public void RuntimeBinding_WhenPausedOnHeldPose_SeparatesClockPauseFromZeroRate()
        {
            var binding = _target.AddComponent<ActionKineVanceBinding>();
            long id = binding.StartOrReplace(_first, 1, .25, .75,
                new[] { (0d, 1d), (.25, 0d), (.75, 0d), (1d, 1d) },
                new[] { (.25, "hold"), (.5, "during"), (.75, "leave"), (1d, "end") }).Snapshot.Id;
            AssertPoseY(.5f);
            Assert.That(binding.TryAdvance(id, .25, out var start), Is.True);
            Assert.That(start.Markers.Length, Is.EqualTo(1));
            Assert.That(start.Markers[0].Id, Is.EqualTo("hold"));
            AssertPoseY(1);
            Assert.That(binding.TrySetPaused(id, true, out _), Is.True);
            Assert.That(binding.TryAdvance(id, 3, out var paused), Is.True);
            Assert.That(paused.Snapshot.Progress, Is.EqualTo(.25));
            Assert.That(paused.Markers.Length, Is.Zero);
            AssertPoseY(1);
            Assert.That(binding.TrySetPaused(id, false, out _), Is.True);
            Assert.That(binding.TryAdvance(id, .5, out var resumed), Is.True);
            Assert.That(resumed.Snapshot.Progress, Is.EqualTo(.75));
            Assert.That(resumed.Markers.Length, Is.EqualTo(2));
            Assert.That(resumed.Markers[0].Id, Is.EqualTo("during"));
            Assert.That(resumed.Markers[1].Id, Is.EqualTo("leave"));
            AssertPoseY(1);
            Assert.That(binding.TryAdvance(id, 1, out var terminal), Is.True);
            Assert.That(terminal.Markers.Length, Is.EqualTo(1));
            Assert.That(terminal.Markers[0].Id, Is.EqualTo("end"));
            Assert.That(terminal.Snapshot.Status, Is.EqualTo(ActionClock.State.Completed));
            AssertPoseY(1.5f);
        }

        [Test]
        public void RuntimeBinding_WhenPreparationFails_PreservesActiveActionAndPose()
        {
            var binding = _target.AddComponent<ActionKineVanceBinding>();
            long id = StartBoundAction(binding, _first).Snapshot.Id;
            Assert.That(binding.TryAdvance(id, 0.25, out _), Is.True);
            AssertPoseY(0.5f);

            Assert.Throws<ArgumentException>(() => binding.StartOrReplace(_second, 1, 0, 1,
                new[] { (0d, 0d), (1d, 0d) }, Array.Empty<(double, string)>()));
            Assert.Throws<ArgumentException>(() => binding.StartOrReplace(_second, 1, 0, 1,
                new[] { (0d, 1d), (1d, 1d) }, new[] { (0.9, "late"), (0.2, "early") }));

            _third = Object.Instantiate(_second);
            _third.AddEvent(new AnimationEvent { time = 0.25f, functionName = "LegacyCue" });
            Assert.Throws<ArgumentException>(() => StartBoundAction(binding, _third));
            Assert.That(binding.Current.Id, Is.EqualTo(id));
            AssertPoseY(0.5f);
            Assert.That(binding.TryAdvance(id, 0.25, out _), Is.True);
            AssertPoseY(1f);
        }

        [Test]
        public void RuntimeBinding_WhenReplacedAndCompleted_ReturnsScopedReceipts()
        {
            var binding = _target.AddComponent<ActionKineVanceBinding>();
            var start = StartBoundAction(binding, _first);
            Assert.That(start.Markers[0].Id, Is.EqualTo("begin"));
            long old = start.Snapshot.Id;
            Assert.That(binding.TryAdvance(old, 0.25, out _), Is.True);

            var replacement = StartBoundAction(binding, _second);
            long next = replacement.Snapshot.Id;
            Assert.That(replacement.Replaced.Id, Is.EqualTo(old));
            Assert.That(replacement.Replaced.Status, Is.EqualTo(ActionClock.State.Cancelled));
            Assert.That(replacement.Snapshot.Status, Is.EqualTo(ActionClock.State.Running));
            Assert.That(replacement.Markers[0].Id, Is.EqualTo("begin"));
            Assert.That(binding.TryAdvance(old, 2, out _), Is.False);
            Assert.That(binding.TryCancel(old, out _), Is.False);
            AssertPoseY(4f);
            Assert.That(binding.TryAdvance(next, 1, out var completed), Is.True);
            Assert.That(completed.Markers[0].Id, Is.EqualTo("end"));
            Assert.That(completed.Snapshot.Status, Is.EqualTo(ActionClock.State.Completed));
            Assert.That(binding.TryAdvance(next, 1, out _), Is.False);
            AssertPoseY(2f);
        }

        [Test]
        public void RuntimeBinding_WhenDisabled_ReleasesGraphAndRejectsPriorIdAfterEnable()
        {
            var binding = _target.AddComponent<ActionKineVanceBinding>();
            long old = StartBoundAction(binding, _first).Snapshot.Id;
            Assert.That(_animator.hasBoundPlayables, Is.True);
            binding.enabled = false;
            Assert.That(_animator.hasBoundPlayables, Is.False);
            Assert.That(binding.Current.Status, Is.EqualTo(ActionClock.State.Cancelled));

            binding.enabled = true;
            long next = StartBoundAction(binding, _second).Snapshot.Id;
            Assert.That(next, Is.GreaterThan(old));
            Assert.That(binding.TryAdvance(old, 1, out _), Is.False);
            AssertPoseY(4f);
            Object.DestroyImmediate(binding);
            Assert.That(_animator.hasBoundPlayables, Is.False);
        }

        [Test]
        public void RuntimeBinding_WhenTwoActorsShareAnActionId_UpdatesOnlyTheTargetBinding()
        {
            var otherActor = new GameObject("Other Test Animator", typeof(Animator));
            try
            {
                var otherMarker = new GameObject("Marker").transform;
                otherMarker.SetParent(otherActor.transform, false);
                var binding = _target.AddComponent<ActionKineVanceBinding>();
                var otherBinding = otherActor.AddComponent<ActionKineVanceBinding>();
                long actionId = StartBoundAction(binding, _first).Snapshot.Id;
                long otherActionId = StartBoundAction(otherBinding, _second).Snapshot.Id;
                Assert.That(otherActionId, Is.EqualTo(actionId));

                Assert.That(binding.TryAdvance(actionId, 0.25d, out _), Is.True);
                AssertPoseY(0.5f);
                Assert.That(otherBinding.Current.Progress, Is.Zero);
                Assert.That(otherMarker.localPosition.y, Is.EqualTo(4f).Within(0.001f));

                Assert.That(binding.TryCancel(actionId, out _), Is.True);
                Assert.That(otherBinding.Current.Status, Is.EqualTo(ActionClock.State.Running));
                Assert.That(otherBinding.TryAdvance(otherActionId, 1d, out var completed), Is.True);
                Assert.That(completed.Snapshot.Status, Is.EqualTo(ActionClock.State.Completed));
                Assert.That(completed.Markers[0].Id, Is.EqualTo("end"));
                Assert.That(otherMarker.localPosition.y, Is.EqualTo(2f).Within(0.001f));
            }
            finally
            {
                Object.DestroyImmediate(otherActor);
            }
        }

        private static ActionKineVanceBinding.Update StartBoundAction(ActionKineVanceBinding binding, AnimationClip clip) =>
            binding.StartOrReplace(clip, 1d, 0d, 1d, new[] { (0d, 1d), (1d, 1d) },
                new[] { (0d, "begin"), (1d, "end") });

        [Test]
        public void LayerSettings_PreserveBuiltinIndicesAndEmptySlots()
        {
            Assert.AreEqual(0, LayerMask.NameToLayer("Default"));
            Assert.AreEqual(4, LayerMask.NameToLayer("Water"));
            Assert.AreEqual(5, LayerMask.NameToLayer("UI"));
            for (int i = 6; i < 32; i++) Assert.AreEqual("", LayerMask.LayerToName(i));
            Assert.AreEqual("Default", SortingLayer.IDToName(0));
        }

        [Test]
        public void AdditiveEnvelope_UsesMaskedClockAndReleasesOnlyDelta()
        {
            var mask = new AvatarMask();
            try
            {
                mask.AddTransformPath(_target.transform, true);
                _playback.Play(_first);
                _playback.PlayMasked(_second, mask, 1, 0, .5f);
                _playback.PlayAdditive(_first, .5f, 1, .5f);
                AssertPoseY(3);
                _playback.SampleMasked(.5f, .25);
                AssertPoseY(3.5f);
                _playback.AdvanceLayer(.25);
                AssertPoseY(4);
                _playback.SampleAdditive(.25f);
                AssertPoseY(3.5f);
                _playback.ReleaseAdditive(.5f);
                _playback.AdvanceLayer(.25);
                AssertPoseY(3.25f);
                _playback.AdvanceLayer(.25);
                AssertPoseY(3);
                Assert.Throws<InvalidOperationException>(() => _playback.SampleAdditive(0));
            }
            finally { Object.DestroyImmediate(mask); }
        }

        [Test]
        public void AdditiveInterruption_IsPerActorAndRejectsBadReplacement()
        {
            var mask = new AvatarMask();
            var actor = Object.Instantiate(_target);
            try
            {
                using var other = new ClipPlayback(actor.GetComponent<Animator>());
                mask.AddTransformPath(_target.transform, true);
                Assert.Throws<InvalidOperationException>(() => other.PlayAdditive(_first, 0, 1, 0));
                foreach (var player in new[] { _playback, other })
                {
                    player.Play(_first);
                    player.PlayMasked(_second, mask, 1, 0, .5f);
                    player.PlayAdditive(_first, .5f, 1, 0);
                }
                Assert.Throws<ArgumentOutOfRangeException>(() => _playback.PlayAdditive(_first, float.NaN, 1, 0));
                Assert.Throws<ArgumentOutOfRangeException>(() => _playback.ReleaseAdditive(-1));
                AssertPoseY(4);
                _playback.PlayAdditive(_first, .5f, .5f, 0);
                AssertPoseY(3.5f);
                _playback.PlayMasked(_second, mask, 1, 0, .5f);
                AssertPoseY(3);
                Assert.AreEqual(0, _playback.AdditiveWeight);
                other.ReleaseMasked(.5f);
                other.AdvanceLayer(.25);
                Assert.AreEqual(.5f, other.AdditiveWeight);
                other.AdvanceLayer(.25);
                Assert.AreEqual(0, other.AdditiveWeight);
                AssertPoseY(3);
                _playback.Stop();
                Assert.IsFalse(_animator.hasBoundPlayables);
            }
            finally { Object.DestroyImmediate(mask); Object.DestroyImmediate(actor); }
        }

        [Test]
        public void PoseCadence_ClosestVisibleViewWinsAndMeleeRaisesFrequency()
        {
            var a = new GameObject("Far").AddComponent<Camera>();
            var b = new GameObject("Near").AddComponent<Camera>();
            try
            {
                var views = new[] { a, b };
                var cadence = new PoseCadence(4, 0, 0);
                var bounds = new Bounds(Vector3.zero, Vector3.one);
                bool Tick(int tick, bool melee = false) =>
                    cadence.ShouldSampleViews(tick, views, bounds, 5, 15, melee);
                a.transform.position = Vector3.back * 25;
                b.transform.position = Vector3.forward * 2;
                Assert.IsTrue(Tick(0));
                Assert.IsFalse(Tick(1));
                Assert.IsFalse(Tick(2));
                b.transform.position = Vector3.back * 10;
                Assert.IsTrue(Tick(3));
                Assert.IsTrue(Tick(4));
                Assert.IsFalse(Tick(5));
                Assert.IsTrue(Tick(6));
                b.transform.position = Vector3.back * 2;
                Assert.IsTrue(Tick(7));
                Assert.IsTrue(Tick(8));
                Assert.IsTrue(Tick(9));
                b.enabled = false;
                Assert.IsTrue(Tick(10));
                Assert.IsFalse(Tick(11));
                Assert.IsTrue(Tick(12));
                Assert.IsTrue(Tick(13, true));
                Assert.IsTrue(Tick(14, true));
                a.enabled = false;
                Assert.IsFalse(Tick(15, true));
                Assert.IsFalse(Tick(16, true));
                a.enabled = true;
                Assert.IsTrue(Tick(17));
            }
            finally { Object.DestroyImmediate(a.gameObject); Object.DestroyImmediate(b.gameObject); }
        }

        private void AssertPoseY(float expected)
        {
            Assert.That(_marker.localPosition.y, Is.EqualTo(expected).Within(0.001f));
        }
    }
}
#endif

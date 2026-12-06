#if UNITY_EDITOR
using System;
using System.Collections;
using Arpg.Presentation.Animation;
using Arpg.Sandbox.Animation;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Arpg.Tests.Animation
{
    public class ClipPlaybackTests
    {
        private const string LabPath = "Assets/Arpg/Sandbox/AnimationLab/";
        private GameObject _target;
        private Animator _animator;
        private Transform _marker;
        private AnimationClip _first;
        private AnimationClip _second;
        private ClipPlayback _playback;
        private Scene _labScene;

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
            if (_target)
                Object.Destroy(_target);
            if (_labScene.IsValid() && _labScene.isLoaded)
                yield return SceneManager.UnloadSceneAsync(_labScene);
            yield return null;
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

        private void AssertPoseY(float expected)
        {
            Assert.That(_marker.localPosition.y, Is.EqualTo(expected).Within(0.001f));
        }
    }
}
#endif

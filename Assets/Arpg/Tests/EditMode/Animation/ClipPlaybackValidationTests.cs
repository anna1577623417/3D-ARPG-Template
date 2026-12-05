using System;
using Arpg.Presentation.Animation;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Arpg.Tests.Animation
{
    public class ClipPlaybackValidationTests
    {
        private GameObject _target;

        [SetUp]
        public void SetUp()
        {
            _target = new GameObject("Animated Target", typeof(Animator));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_target);
        }

        [Test]
        public void Play_WhenClipIsMissingOrEmpty_RejectsWithoutBinding()
        {
            var target = _target.GetComponent<Animator>();
            var empty = new AnimationClip();

            try
            {
                using var playback = new ClipPlayback(target);
                Assert.Throws<ArgumentNullException>(() => playback.Play(null));
                Assert.Throws<ArgumentException>(() => playback.Play(empty));
                Assert.That(playback.HasClip, Is.False);
                Assert.That(target.hasBoundPlayables, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(empty);
            }
        }

        [Test]
        public void Construct_WhenRootMotionIsEnabled_RejectsTarget()
        {
            var target = _target.GetComponent<Animator>();
            target.applyRootMotion = true;

            Assert.Throws<ArgumentException>(() => new ClipPlayback(target));
        }

        [TestCase(-0.25f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void Advance_WhenDeltaIsInvalid_Throws(float delta)
        {
            using var playback = new ClipPlayback(_target.GetComponent<Animator>());

            Assert.Throws<ArgumentOutOfRangeException>(() => playback.Advance(delta));
            Assert.That(playback.TimeSeconds, Is.Zero);
            Assert.That(playback.HasClip, Is.False);
        }

        [Test]
        public void Advance_WhenStopped_LeavesPlaybackEmpty()
        {
            using var playback = new ClipPlayback(_target.GetComponent<Animator>());
            playback.Stop();
            playback.Advance(0.5f);

            Assert.That(playback.TimeSeconds, Is.Zero);
            Assert.That(playback.DurationSeconds, Is.Zero);
            Assert.That(playback.HasClip, Is.False);
        }

        [Test]
        public void Dispose_WhenRepeated_LeavesPlaybackClosed()
        {
            using var playback = new ClipPlayback(_target.GetComponent<Animator>());
            playback.Dispose();
            playback.Dispose();

            Assert.That(playback.HasClip, Is.False);
            Assert.Throws<ObjectDisposedException>(() => playback.Advance(0.5f));
            Assert.Throws<ObjectDisposedException>(() => playback.Play(null));
        }
    }
}

using System;
using System.Linq;
using Arpg.Presentation.Animation;
using NUnit.Framework;

namespace Arpg.Tests.Animation
{
    public class ActionTimeTests
    {
        [Test]
        public void SampleSeconds_IntegratesResearchCurveAndFitsClipRange()
        {
            var map = new ActionClipTimeMap(2d, 0.2, 0.8,
                new[] { (0d, 0.8), (0.5, 0.8), (0.8, 1.2), (1d, 1.2) });

            Assert.That(map.SampleSeconds(0), Is.EqualTo(0.4));
            Assert.That(map.SampleSeconds(0.5), Is.EqualTo(0.4 + 1.2 * (0.4 / 0.94)).Within(1e-12));
            Assert.That(map.SampleSeconds(0.8), Is.EqualTo(0.4 + 1.2 * (0.7 / 0.94)).Within(1e-12));
            Assert.That(map.SampleSeconds(1), Is.EqualTo(1.6));
        }

        [Test]
        public void SampleSeconds_AcceptsConstantRateAndHoldsThroughZeroRateSegment()
        {
            var constant = new ActionClipTimeMap(2d, 0.25, 0.75, new[] { (0d, 1d), (1d, 1d) });
            Assert.That(constant.SampleSeconds(0.5), Is.EqualTo(1d));
            var pause = new ActionClipTimeMap(1d, 0d, 1d,
                new[] { (0d, 0d), (0.5, 0d), (1d, double.MaxValue) });
            Assert.That(pause.SampleSeconds(0.5), Is.Zero);
            Assert.That(pause.SampleSeconds(0.75), Is.EqualTo(0.25));
        }

        [Test]
        public void InvalidConfig_RejectsZeroCurveDuplicateKnotsAndUnorderedMarkers()
        {
            Assert.Throws<ArgumentException>(() => new ActionClipTimeMap(1d, 0d, 1d, new[] { (0d, 0d), (1d, 0d) }));
            Assert.Throws<ArgumentException>(() => new ActionClipTimeMap(1d, 0d, 1d,
                new[] { (0d, 1d), (0d, 1d), (1d, 1d) }));
            Assert.Throws<ArgumentException>(() => new ActionMarkerCursor(new[] { (0.8, "late"), (0.3, "early") }));
        }

        [Test]
        public void Advance_WhenSkippingFrames_EmitsStableOccurrencesExactlyOnce()
        {
            var cursor = new ActionMarkerCursor(new[] { (0d, "start"), (0.2, "A"), (0.2, "B"), (0.7, "A"), (1d, "end") });
            long session = cursor.Restart();
            Assert.That(cursor.Advance(session, 0.7).ToArray().Select(marker => marker.Id),
                Is.EqualTo(new[] { "start", "A", "B", "A" }));
            Assert.That(cursor.Advance(session, 0.7).Length, Is.Zero);
            Assert.That(cursor.Advance(session, 1d).ToArray().Select(marker => marker.Id), Is.EqualTo(new[] { "end" }));
            Assert.That(cursor.Advance(session, 1d).Length, Is.Zero);
        }

        [Test]
        public void Advance_AfterCancellationOrReplay_IgnoresOldSessionAndSeek()
        {
            var cursor = new ActionMarkerCursor(new[] { (0d, "start"), (0.6, "later") });
            var map = new ActionClipTimeMap(2d, 0d, 1d, new[] { (0d, 1d), (1d, 1d) });
            long first = cursor.Restart();
            Assert.That(cursor.Advance(first, 0d)[0].Id, Is.EqualTo("start"));
            Assert.That(map.SampleSeconds(0.9), Is.EqualTo(1.8));
            Assert.That(cursor.Advance(first, 0.3).Length, Is.Zero);
            Assert.That(cursor.Cancel(first), Is.True);
            Assert.That(cursor.Advance(first, 1d).Length, Is.Zero);
            long next = cursor.Restart();
            Assert.That(cursor.Advance(first, 1d).Length, Is.Zero);
            Assert.That(cursor.Cancel(first), Is.False);
            Assert.That(cursor.Advance(next, 0d)[0].Id, Is.EqualTo("start"));
            Assert.That(cursor.Advance(next, 0.8)[0].Id, Is.EqualTo("later"));
        }
    }
}

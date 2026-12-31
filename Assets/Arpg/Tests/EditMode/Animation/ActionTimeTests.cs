using System;
using System.Collections.Generic;
using System.Linq;
using Arpg.Presentation.Animation;
using NUnit.Framework;

namespace Arpg.Tests.Animation
{
    public class ActionTimeTests
    {
        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        [TestCase(1)]
        public void AdjacentWindows_WhenBoundariesCoincide_RespectAuthoredExitThenEnter(int hz)
        {
            var cursor = new ActionMarkerCursor(new[]
            {
                (0d, "attack+"), (.5, "attack-"), (.5, "input+"), (1d, "input-")
            });
            long session = cursor.Restart();
            var delivered = new List<string>();
            for (int i = 0; i <= hz; i++)
            {
                double t = i / (double)hz;
                foreach (var cue in cursor.Advance(session, t))
                    delivered.Add(cue.Id);
                Assert.That(delivered.Count, Is.EqualTo(t < .5 ? 1 : t < 1 ? 3 : 4));
                Assert.That(cursor.Advance(session, t).Length, Is.Zero);
            }
            CollectionAssert.AreEqual(new[] { "attack+", "attack-", "input+", "input-" }, delivered);
        }

        [TestCase(0d, 1d)]
        [TestCase(.25, .5)]
        [TestCase(.375, .125)]
        public void Window_WhenTickSpansBothEdges_EmitsEnterThenExitOnce(double before, double delta)
        {
            var cursor = new ActionMarkerCursor(new[] { (.375, "enter"), (.5, "exit") });
            long id = cursor.Restart();
            var events = new List<string>();
            foreach (double t in new[] { before, before, before + delta, before + delta, 1 })
            {
                foreach (var cue in cursor.Advance(id, t))
                    events.Add(cue.Id);
                Assert.That(events.Count, Is.EqualTo(t < .375 ? 0 : t < .5 ? 1 : 2));
            }
            CollectionAssert.AreEqual(new[] { "enter", "exit" }, events);
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void Advance_WhenTicksStallAndRepeat_DeliversEveryCrossedCueOnce(int hz)
        {
            var cursor = new ActionMarkerCursor(new[]
            {
                (0d, "start"), (.25, "left"), (.25, "right"), (.500000001, "afterHalf"),
                (.6, "windup"), (.75, "release"), (1d, "end")
            });
            long id = cursor.Restart();
            var delivered = new List<string>();
            // Half a second in one tick, the same sample twice, then an irregular catch-up.
            foreach (int tick in new[] { 0, 1, hz / 2, hz / 2, hz / 2 + 1, hz - 1, hz, hz })
            {
                foreach (var cue in cursor.Advance(id, (double)tick / hz))
                    delivered.Add(cue.Id);
                if (tick == hz / 2)
                    CollectionAssert.AreEqual(new[] { "start", "left", "right" }, delivered);
            }
            CollectionAssert.AreEqual(new[] { "start", "left", "right", "afterHalf", "windup", "release", "end" },
                delivered);
        }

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

        [Test]
        public void EquivalentActionProgress_WithDifferentTickPartitions_ProducesSamePoseTimeAndMarkers()
        {
            var map = new ActionClipTimeMap(2d, 0.2, 0.8,
                new[] { (0d, 0.8), (0.5, 0.8), (0.8, 1.2), (1d, 1.2) });
            var cursor = new ActionMarkerCursor(new[] { (0d, "start"), (0.25, "trail"), (0.25, "cue"), (0.8, "end-trail"), (1d, "end") });

            long session = cursor.Restart();
            var markers = new List<string>();
            double clipTime = -1d;
            foreach (double progress in new[] { 0d, 0.1, 0.25, 0.25, 0.75, 1d })
            {
                clipTime = map.SampleSeconds(progress);
                foreach (var marker in cursor.Advance(session, progress))
                    markers.Add(marker.Id);
            }

            long singleTick = cursor.Restart();
            Assert.That(markers, Is.EqualTo(new[] { "start", "trail", "cue", "end-trail", "end" }));
            Assert.That(cursor.Advance(singleTick, 1d).ToArray().Select(marker => marker.Id), Is.EqualTo(markers));
            Assert.That(clipTime, Is.EqualTo(map.SampleSeconds(1d)));
        }

        [Test]
        public void Advance_WhenActiveProgressIsInvalid_LeavesUnreachedMarkersAvailable()
        {
            var cursor = new ActionMarkerCursor(new[] { (0.4, "cue"), (0.75, "end-trail") });
            long session = cursor.Restart();
            Assert.That(cursor.Advance(session, 0.4)[0].Id, Is.EqualTo("cue"));
            Assert.Throws<ArgumentOutOfRangeException>(() => { cursor.Advance(session, 0.3); });
            Assert.Throws<ArgumentOutOfRangeException>(() => { cursor.Advance(session, double.NaN); });
            Assert.Throws<ArgumentOutOfRangeException>(() => { cursor.Advance(session, 1.01); });
            Assert.That(cursor.Advance(session, 0.75)[0].Id, Is.EqualTo("end-trail"));
            Assert.That(cursor.Advance(session, 0.75).Length, Is.Zero);
        }

        [Test]
        public void Restart_WhilePreviousRunIsActive_RejectsItsCancelAndCompletion()
        {
            var cursor = new ActionMarkerCursor(new[] { (0.2, "cue"), (1d, "end") });
            long previous = cursor.Restart();
            Assert.That(cursor.Advance(previous, 0.2)[0].Id, Is.EqualTo("cue"));

            long replacement = cursor.Restart();
            Assert.That(cursor.Cancel(previous), Is.False);
            Assert.That(cursor.Advance(previous, 1d).Length, Is.Zero);
            Assert.That(cursor.Advance(replacement, 0.2)[0].Id, Is.EqualTo("cue"));
            Assert.That(cursor.Advance(replacement, 1d)[0].Id, Is.EqualTo("end"));
            Assert.That(cursor.Cancel(replacement), Is.False);
        }
    }
}

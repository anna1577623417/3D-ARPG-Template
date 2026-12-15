using System;
using Arpg.Presentation.Animation;
using NUnit.Framework;

namespace Arpg.Tests.Animation
{
    public class GaitCycleTests
    {
        [Test]
        public void ToClipTime_WhenCyclesDiffer_AlignsStrikesAndWraps()
        {
            var walk = new GaitCycle(0.10, 0.65, 0.7, 0.22);
            var run = new GaitCycle(0.25, 0.70, 0.52, 0.92);

            Assert.That(walk.ToClipTime(0), Is.EqualTo(0.10));
            Assert.That(run.ToClipTime(1), Is.EqualTo(0.25));
            Assert.That(walk.ToClipTime(0.5), Is.EqualTo(0.65).Within(1e-12));
            Assert.That(run.ToClipTime(-0.5), Is.EqualTo(0.70).Within(1e-12));
            Assert.That(walk.ToClipTime(0.25), Is.EqualTo(0.375).Within(1e-12));
            Assert.That(walk.ToClipTime(0.9999), Is.EqualTo(0.10).Within(0.001));
        }

        [Test]
        public void Support_WhenContactWrapsAcrossClipEnd_TracksBothFeet()
        {
            var walk = new GaitCycle(0.10, 0.65, 0.7, 0.22);
            Assert.That(walk.IsLeftSupporting(0.1), Is.True);
            Assert.That(walk.IsLeftSupporting(0.75), Is.False);
            Assert.That(walk.IsRightSupporting(0.55), Is.True);
            Assert.That(walk.IsRightSupporting(0), Is.True);
            Assert.That(walk.IsRightSupporting(0.3), Is.False);
        }

        [Test]
        public void Markers_WhenCoincidentOrNonFinite_AreRejected()
        {
            Assert.Throws<ArgumentException>(() => new GaitCycle(0.1, 0.1, 0.7, 0.22));
            Assert.Throws<ArgumentOutOfRangeException>(() => new GaitCycle(0.1, 0.65, double.NaN, 0.22));
        }

        [Test]
        public void Observe_WhenFootDrifts_AccumulatesOnlyWithinSupport()
        {
            var metric = new FootSlipAccumulator();
            metric.Observe(0, 0, true);
            metric.Observe(0, 0, true);
            Assert.That(metric.DistanceMetres, Is.Zero);
            metric.Observe(0.03, 0.04, true);
            metric.Observe(40, 0, false);
            metric.Observe(90, 0, true);
            metric.Observe(90.02, 0, true);
            Assert.That(metric.DistanceMetres, Is.EqualTo(0.07).Within(1e-10));
        }
    }
}

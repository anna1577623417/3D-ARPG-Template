using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Arpg.Presentation.Animation;
using NUnit.Framework;

namespace Arpg.Tests.Animation
{
    public sealed class CmvpRangeMathTests
    {
        [Test]
        public void TwoLiveClocksCanReadOneMapWhileAReplacementIsAuthored()
        {
            var knots = new[] { (0d, 1d), (1d, 1d) };
            var old = new ActionClipTimeMap(1, .25, .75, knots);
            var a = new Arpg.Gameplay.Action.ActionClock();
            var b = new Arpg.Gameplay.Action.ActionClock();
            long first = a.Start(2).Id, other = b.Start(2).Id;
            Assert.That(a.TryAdvance(first, .5, out var left), Is.True);
            Assert.That(b.TryAdvance(other, 1.5, out var right), Is.True);
            Assert.That(old.SampleSeconds(left.Progress), Is.EqualTo(.375));
            Assert.That(old.SampleSeconds(right.Progress), Is.EqualTo(.625));

            knots[0] = (0d, 0d);
            var edited = new ActionClipTimeMap(1, .25, .75, knots);
            long changed = b.Replace(other, 1, out var retired).Id;
            Assert.That(retired.Progress, Is.EqualTo(.75));
            Assert.That(b.TryAdvance(other, .25, out _), Is.False);
            Assert.That(a.TryAdvance(first, .5, out left), Is.True);
            Assert.That(b.TryAdvance(changed, .5, out right), Is.True);
            Assert.That(old.SampleSeconds(left.Progress), Is.EqualTo(.5));
            Assert.That(edited.SampleSeconds(right.Progress), Is.EqualTo(.375));
            Assert.Throws<ArgumentException>(() => edited = new ActionClipTimeMap(1, .75, .75, knots));
            Assert.That(b.TryAdvance(changed, .25, out right), Is.True);
            Assert.That(edited.SampleSeconds(right.Progress), Is.EqualTo(.53125));
        }

        [Test]
        public void ResolvedTailUsesSourceCoordinatesAcrossRestart()
        {
            var range = new CmvpPlaybackRange(.25, .75).Resolve(.5, 1);
            var map = new ActionClipTimeMap(1, range.From, range.To, new[] { (0d, 1d), (1d, 1d) });
            var clock = new Arpg.Gameplay.Action.ActionClock();
            long first = clock.Start(2).Id;
            Assert.That(clock.TryAdvance(first, 2, out _), Is.True);
            long next = clock.Start(1).Id;
            Assert.That(clock.TryCancel(first, out _), Is.False);
            Assert.That(map.SampleSeconds(clock.Current.Progress), Is.EqualTo(.5));
            for (int i = 1; i <= 64; ++i)
            {
                Assert.That(clock.TryAdvance(next, 1d / 64, out var now), Is.True);
                Assert.That(map.SampleSeconds(now.Progress), Is.EqualTo(.5 + i / 256d));
            }
            Assert.That(clock.TryAdvance(next, 0, out _), Is.False);
        }

        [Test]
        public void ComposeAndInvertWithinSource()
        {
            var s = new CmvpPlaybackRange(.2 / 2.4, 2 / 2.4);
            var local = s.Localize(.4 / 2.4, 1.6 / 2.4);
            Assert.That(local.From, Is.EqualTo(1d / 9).Within(1e-12));
            Assert.That(local.To, Is.EqualTo(7d / 9).Within(1e-12));
            var full = s.Resolve(local.From, local.To);
            Assert.That((full.To - full.From) * 2.4 / .9, Is.EqualTo(4d / 3).Within(1e-12));
            for (int i = 0; i < 1000; ++i)
            {
                var x = s.Resolve(i / 1000d, (i + 1) / 1000d);
                var y = s.Localize(x.From, x.To);
                Assert.That(y.From, Is.EqualTo(i / 1000d).Within(1e-12));
                Assert.That(y.To, Is.EqualTo((i + 1) / 1000d).Within(1e-12));
            }
        }

        [Test]
        public void RejectUnrepresentableIntervals()
        {
            var s = new CmvpPlaybackRange(.1, .9);
            Assert.Throws<ArgumentException>(() => s.Resolve(0, double.Epsilon));
            Assert.Throws<ArgumentException>(() => s.Resolve(-1, 1));
            Assert.Throws<ArgumentException>(() => s.Resolve(.5, .5));
            Assert.Throws<ArgumentException>(() => s.Localize(0, 1));
            Assert.Throws<ArgumentException>(() => s.Resolve(0, double.NaN));
            Assert.Throws<ArgumentException>(() => s.Resolve(.1, double.PositiveInfinity));
        }

        // Pinned two-knot fixtures. No inference of source seconds from missing FBX metadata.
        [TestCase("Punch")]
        [TestCase("QuickJab")]
        public void ReconstructSerializedMapInClipFractions(string name)
        {
            string yaml = File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory,
                "SO_" + name + ".asset"));
            double Read(string field) => float.Parse(Regex.Match(yaml, field + @": ([\d.]+)").Groups[1].Value,
                CultureInfo.InvariantCulture);
            double duration = Read("_duration"), from = Read("_from"), to = Read("_to");
            var knots = Regex.Matches(yaml, @"- Progress: ([\d.]+)\s+Rate: ([\d.]+)").Cast<Match>()
                .Select(m => (double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture),
                              double.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture))).ToArray();
            Assert.That(knots.Length, Is.EqualTo(2));
            var original = new ActionClipTimeMap(1, from, to, knots);
            var shared = new CmvpPlaybackRange(0, 1);
            var local = shared.Localize(from, to);
            var resolved = shared.Resolve(local.From, local.To);
            var migrated = new ActionClipTimeMap(1, resolved.From, resolved.To, knots);
            for (int i = 0; i <= 256; i++)
            {
                double p = i / 256d;
                double q = name == "Punch" ? p : (2 * p + p * p) / 3;
                Assert.That(migrated.SampleSeconds(p), Is.EqualTo(original.SampleSeconds(p)).Within(1e-12));
                Assert.That(migrated.SampleSeconds(p), Is.EqualTo(from + (to - from) * q).Within(1e-12));
            }
            double cue = float.Parse(yaml.Split("_markers:")[1].Split("Progress:")[1].Trim().Split('\n')[0],
                CultureInfo.InvariantCulture);
            TestContext.WriteLine(FormattableString.Invariant(
                $"{name} cue action_s={duration * cue:R} clip_fraction={original.SampleSeconds(cue):R}"));
        }
    }
}

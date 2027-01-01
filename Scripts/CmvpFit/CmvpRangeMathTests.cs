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

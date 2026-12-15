#if UNITY_EDITOR && KV_HUMANOID_PREVIEW && KV_KNIGHT_PREVIEW && KV_MOVE_PREVIEW
using System;
using System.IO;
using System.Linq;
using Arpg.Gameplay.Action;
using Arpg.Integration.ActionAnimation;
using Arpg.Presentation.Animation;
using Arpg.Sandbox.Animation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using Object = UnityEngine.Object;

namespace Arpg.Tests.Animation
{
    public partial class ClipPlaybackTests
    {
        private const string Local = "Assets/KvLocalHumanoid/";
        private static string Capture => Environment.GetEnvironmentVariable("KV_MOVE_CAPTURE");
        private static AnimationClip LoadMotion(string name) =>
            AssetDatabase.LoadAllAssetsAtPath(Local + name + ".fbx").OfType<AnimationClip>()
                .Single(c => !c.name.StartsWith("__preview__"));

        private static Animator NewActor()
        {
            var actor = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(SuperheroRigTests.Player))
                .GetComponent<Animator>();
            actor.applyRootMotion = false;
            actor.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            Assert.That(actor.avatar.isValid && actor.isHuman);
            return actor;
        }

        private static StreamWriter Table(string name, string header)
        {
            if (string.IsNullOrEmpty(Capture)) return null;
            var file = File.CreateText(Path.Combine(Capture, name + ".csv"));
            file.WriteLine(header);
            return file;
        }

        // Near-minimum ankle height is a proxy for support, not a ground contact sensor.
        private static (int enter, int exit) Window(float[] height)
        {
            int n = height.Length, low = Array.IndexOf(height, height.Min());
            float threshold = height[low] + .02f;
            Assert.That(height.Max(), Is.GreaterThan(threshold));
            int start = low, end = low;
            while (height[(start + n - 1) % n] <= threshold) start = (start + n - 1) % n;
            while (height[end] <= threshold) end = (end + 1) % n;
            return (start, end);
        }

        private static Vector3 Foot(Animator a, bool left) =>
            a.GetBoneTransform(left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot).position -
            a.GetBoneTransform(HumanBodyBones.Hips).position;

        private static (AnimationClip[] clips, GaitCycle[] cycles) Measure(Animator actor, bool report)
        {
            var names = new[] { "Idle", "F", "B", "L", "R", "FR", "BR", "BL", "FL" };
            var clips = new AnimationClip[9];
            var cycles = new GaitCycle[9];
            using var log = report ? Table("Contacts", "name,guid,seconds,leftIn,leftOut,rightIn,rightOut") : null;
            using var player = new ClipPlayback(actor);
            for (int j = 0; j < names.Length; j++)
            {
                string name = names[j];
                var clip = clips[j] = LoadMotion(j == 0 ? "core_main_idle_01" : $"core_main_run_{name}_01");
                string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(clip));
                Assert.That(clip.humanMotion && clip.isLooping, Is.True, name);
                if (j == 0)
                {
                    cycles[j] = new GaitCycle(0, .5, .25, .75);
                    log?.WriteLine(FormattableString.Invariant($"{name},{guid},{clip.length:R},,,,"));
                    continue;
                }
                Assert.That(clip.length, Is.EqualTo(.8).Within(.001));
                player.SetSpeedBlend(clip, clips[0], 0, 1, 0);
                var left = new float[24];
                var right = new float[24];
                for (int i = 0; i < 24; i++)
                {
                    player.SampleSpeedBlendPhase(cycles[0], cycles[0], i / 24d);
                    left[i] = actor.GetBoneTransform(HumanBodyBones.LeftFoot).position.y;
                    right[i] = actor.GetBoneTransform(HumanBodyBones.RightFoot).position.y;
                }
                var l = Window(left);
                var r = Window(right);
                cycles[j] = new GaitCycle(l.enter / 24d, r.enter / 24d, l.exit / 24d, r.exit / 24d);
                log?.WriteLine(FormattableString.Invariant($"{name},{guid},{clip.length:R},{l.enter},{l.exit},{r.enter},{r.exit}"));
            }
            return (clips, cycles);
        }

        private static void Drive(ClipPlayback p, AnimationClip[] clips, GaitCycle[] cycles, Vector2 velocity, double phase)
        {
            p.SetDirectionalBlend(clips[0], clips[1], clips[2], clips[3], clips[4], 1, velocity);
            p.SampleSpeedBlendPhase(cycles.AsSpan(0, 5), phase);
            float sum = 0;
            for (int k = 0; k < 5; k++)
            {
                float weight = p.GetInputWeight(k);
                Assert.That(weight, Is.GreaterThanOrEqualTo(0));
                sum += weight;
            }
            Assert.That(sum, Is.EqualTo(1).Within(.00001));
            if (velocity == Vector2.zero) Assert.That(p.GetInputWeight(0), Is.EqualTo(1));
        }

        private static Vector2 Heading(double degrees) =>
            new Vector2((float)Math.Sin(degrees * Math.PI / 180), (float)Math.Cos(degrees * Math.PI / 180));

        [Test]
        public void Move_ClockAndDirectionSweep()
        {
            var actor = NewActor();
            var reference = NewActor();
            try
            {
                var (clips, cycles) = Measure(actor, true);
                using var playback = new ClipPlayback(actor);
                using var diagonal = new ClipPlayback(reference);
                using var rows = Table("Sweep", "hz,frame,angle,speed,idle,F,B,L,R,phase,rightClipPhase");
                using var differences = Table("Diagonal", "clip,frame,phase,leftDeltaM,rightDeltaM");
                var times = new double[193];
                var poses = new Vector3[193];
                foreach (int hz in new[] { 30, 60, 120 })
                {
                    double phase = 0;
                    int step = hz / 30;
                    for (int i = 0; i <= 192 * step; i++)
                    {
                        double angle = 45 + (96 - Math.Abs(96 - i / (double)step)) * 3.75;
                        float speed = i == 192 * step ? 0 : i < 96 * step ? 1 : .5f;
                        Drive(playback, clips, cycles, Heading(angle) * speed, phase);
                        double observed = playback.TimeSeconds / playback.DurationSeconds;
                        double Error(double other) => Math.Abs(Math.IEEERemainder(observed - other, 1));
                        Assert.That(Error(cycles[4].ToClipTime(phase)), Is.LessThan(.0001));
                        if (i % step == 0)
                        {
                            int frame = i / step;
                            if (hz == 30) { times[frame] = observed; poses[frame] = Foot(actor, true); }
                            Assert.That(Error(times[frame]), Is.LessThan(.0001));
                            Assert.That(Vector3.Distance(poses[frame], Foot(actor, true)), Is.LessThan(.001f));
                        }
                        rows?.WriteLine(FormattableString.Invariant($"{hz},{i},{angle},{speed},{playback.GetInputWeight(0)},{playback.GetInputWeight(1)},{playback.GetInputWeight(2)},{playback.GetInputWeight(3)},{playback.GetInputWeight(4)},{phase:R},{observed:R}"));
                        phase += speed / (.8 * hz);
                    }
                }
                for (int j = 5; j <= 8; j++)
                {
                    diagonal.SetSpeedBlend(clips[j], clips[0], 0, 1, 0);
                    for (int i = 0; i < 24; i++)
                    {
                        double phase = i / 24d;
                        Drive(playback, clips, cycles, Heading(45 + 90 * (j - 5)), phase);
                        diagonal.SampleSpeedBlendPhase(cycles[j], cycles[0], phase);
                        float Delta(bool left) => Vector3.Distance(Foot(actor, left), Foot(reference, left));
                        differences?.WriteLine(FormattableString.Invariant($"{clips[j].name},{i},{phase},{Delta(true)},{Delta(false)}"));
                    }
                }
            }
            finally { Object.DestroyImmediate(actor.gameObject); Object.DestroyImmediate(reference.gameObject); }
        }

        [TestCase("Circle")]
        [TestCase("Reverse")]
        [TestCase("Restart")]
        public void Move_TurnWithMaskedActions(string path) => RunMotion(path, 30, -1);

        [TestCase("Switch")]
        [TestCase("Interrupt")]
        public void Move_ReversalResponse(string path)
        {
            foreach (int ms in new[] { 0, 80, 120, 160 })
                foreach (int hz in new[] { 30, 60, 120 })
                    RunMotion(path, hz, ms);
        }

        [Test]
        public void Move_HalfSpeedCardinalAndDiagonal()
        {
            // 0 = current diamond, 1 = radial magnitude, 2 = direct authored sample.
            for (int mode = 0; mode < 3; mode++) RunMotion("Half", 30, mode);
        }

        private static float SampleHalf(ClipPlayback p, AnimationClip[] clips, GaitCycle[] cycles,
            double angle, int mode, double phase)
        {
            var heading = Heading(angle);
            if (mode == 2)
            {
                int octant = (int)(angle / 45);
                int index = Compass[octant];
                p.SetSpeedBlend(clips[0], clips[index], 0, 1, .5f);
                p.SampleSpeedBlendPhase(cycles[0], cycles[index], phase);
            }
            else
            {
                float norm = Mathf.Abs(heading.x) + Mathf.Abs(heading.y);
                Drive(p, clips, cycles, heading * (mode == 0 ? .5f : .5f / norm), phase);
            }
            float idle = p.GetInputWeight(0);
            if (mode != 0) Assert.That(idle, Is.EqualTo(.5f).Within(.00001));
            return idle;
        }

        private static readonly int[] Compass = { 1, 5, 4, 6, 2, 7, 3, 8 };

        // Full speed only. Compare nearest clip and adjacent octants without adding graph ports.
        private static void SampleOctants(ClipPlayback p, AnimationClip[] clips, GaitCycle[] cycles,
            double degrees, double phase, bool nearest)
        {
            double sector = degrees / 45;
            int k = (int)Math.Floor(sector);
            int a = Compass[k % 8], b = Compass[(k + 1) % 8];
            float t = (float)(sector - k);
            if (nearest) t = t < .5f ? 0 : 1;
            p.SetSpeedBlend(clips[a], clips[b], 0, 1, t);
            p.SampleSpeedBlendPhase(cycles[a], cycles[b], phase);
            Assert.That(p.GetInputWeight(1), Is.EqualTo(t).Within(.00001));
        }

        [Test]
        public void Move_EachOctantMatchesAuthoredCycle()
        {
            var actor = NewActor();
            var reference = NewActor();
            try
            {
                var (clips, cycles) = Measure(actor, false);
                using var p = new ClipPlayback(actor);
                using var direct = new ClipPlayback(reference);
                using var log = Table("Octants", "degrees,frame,foot,referenceHeight,fourHeight,eightHeight,fourErrorM,eightErrorM");
                for (int k = 0; k < 8; k++)
                {
                    int j = Compass[k];
                    direct.SetSpeedBlend(clips[j], clips[0], 0, 1, 0);
                    for (int i = 0; i < 24; i++)
                    {
                        double phase = i / 24d;
                        direct.SampleSpeedBlendPhase(cycles[j], cycles[0], phase);
                        Drive(p, clips, cycles, Heading(45 * k), phase);
                        var left = actor.GetBoneTransform(HumanBodyBones.LeftFoot).position;
                        var right = actor.GetBoneTransform(HumanBodyBones.RightFoot).position;
                        SampleOctants(p, clips, cycles, 45 * k, phase, false);
                        foreach (var bone in new[] { HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot })
                        {
                            var expected = reference.GetBoneTransform(bone).position;
                            var four = bone == HumanBodyBones.LeftFoot ? left : right;
                            var eight = actor.GetBoneTransform(bone).position;
                            float err = Vector3.Distance(eight, expected);
                            Assert.That(err, Is.LessThan(.001f));
                            if (k % 2 == 0) Assert.That(Vector3.Distance(four, expected), Is.LessThan(.001f));
                            log?.WriteLine(FormattableString.Invariant($"{45*k},{i},{bone},{expected.y},{four.y},{eight.y},{Vector3.Distance(four,expected)},{err}"));
                        }
                    }
                }
            }
            finally { Object.DestroyImmediate(actor.gameObject); Object.DestroyImmediate(reference.gameObject); }
        }

        [TestCase("Brake")]
        [TestCase("Taps")]
        [TestCase("Orbit")]
        public void Move_IntegratedDirection(string path)
        {
            if (path == "Orbit")
            {
                for (int m = 0; m < 3; m++) RunMotion(path, 30, m);
                return;
            }
            foreach (int ms in new[] { 0, 80, 120 })
                foreach (int hz in new[] { 30, 60, 120 })
                    RunMotion(path, hz, ms);
        }

        private static float BrakeInput(int frame) =>
            frame < 5 || frame >= 80 || (frame >= 36 && frame < 46) ? 0 :
            frame < 18 || frame >= 58 ? 1 : .5f;

        // Probe the existing graph in the opt-in fixture only. No public graph access in Runtime.
        private static AnimationMixerPlayable InspectMixer(ClipPlayback p) =>
            (AnimationMixerPlayable)typeof(ClipPlayback).GetField("_mixer",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(p);

        private sealed class ResidentGait
        {
            private readonly AnimationMixerPlayable _mixer;
            private readonly Playable[] _inputs;
            private readonly GaitCycle[] _cycles;

            internal ResidentGait(ClipPlayback p, AnimationClip[] clips, GaitCycle[] cycles)
            {
                p.SetSpeedBlend(clips.Select((clip, index) => ((float)index, clip)).ToArray(), 0);
                _mixer = InspectMixer(p);
                _inputs = Enumerable.Range(0, 9).Select(i => _mixer.GetInput(i)).ToArray();
                _cycles = cycles;
            }

            internal void Sample(double angle, float magnitude, double phase, double idleSeconds, bool nearest, bool cardinal = false, float reverse = -1)
            {
                double sector = ((angle % 360 + 360) % 360) / 45;
                int k = (int)sector;
                float t = (float)(sector - k);
                if (nearest) t = t < .5f ? 0 : 1;
                int next = (k + 1) % 8;
                if (cardinal)
                {
                    k -= k % 2;
                    next = (k + 2) % 8;
                    var h = Heading((sector - k) * 45);
                    t = h.x / (h.x + h.y);
                }
                if (reverse >= 0) { k = 1; next = 5; t = reverse; }
                float total = 0;
                for (int j = 0; j < _inputs.Length; j++)
                {
                    Assert.That(_mixer.GetInput(j).Equals(_inputs[j]), Is.True);
                    float w = j == 0 ? 1 - magnitude : j == Compass[k] ? magnitude * (1 - t) :
                        j == Compass[next] ? magnitude * t : 0;
                    Assert.That(w, Is.InRange(0f, 1f));
                    total += w;
                    _mixer.SetInputWeight(j, w);
                    double length = ((AnimationClipPlayable)_inputs[j]).GetAnimationClip().length;
                    _inputs[j].SetTime(j == 0 ? idleSeconds % length : _cycles[j].ToClipTime(phase) * length);
                }
                Assert.That(total, Is.EqualTo(1).Within(.00001));
                _mixer.GetGraph().Evaluate(0);
            }
        }

        [Test]
        public void Move_BoundaryChatterKeepsResidentInputs()
        {
            var actor = NewActor();
            var other = NewActor();
            try
            {
                var (clips, cycles) = Measure(actor, false);
                using var fixedPlayer = new ClipPlayback(actor);
                using var pair = new ClipPlayback(other);
                var bank = new ResidentGait(fixedPlayer, clips, cycles);
                int changes = 0;
                Playable prior = Playable.Null;
                for (int i = 0; i < 96; i++)
                {
                    double angle = (i / 12 * 45 + (i % 2 == 0 ? 359 : 1)) % 360;
                    double phase = i / 24d;
                    bank.Sample(angle, 1, phase, 0, false);
                    SampleOctants(pair, clips, cycles, angle, phase, false);
                    var current = InspectMixer(pair).GetInput(0);
                    if (i > 0 && !current.Equals(prior)) changes++;
                    prior = current;
                    foreach (bool left in new[] { true, false })
                        Assert.That(Vector3.Distance(Foot(actor, left), Foot(other, left)), Is.LessThan(.001f));
                }
                Debug.Log($"MOVE boundary pair replacements={changes} resident=0");
                Assert.That(changes, Is.EqualTo(88));
            }
            finally { Object.DestroyImmediate(actor.gameObject); Object.DestroyImmediate(other.gameObject); }
        }

        [TestCase("Edge")]
        [TestCase("Rest")]
        [TestCase("Pulse")]
        public void Move_ResidentStudy(string path)
        {
            foreach (int hz in new[] { 30, 60, 120 })
                foreach (int mode in new[] { 0, 1, 2 })
                    RunMotion(path, hz, mode);
        }

        [Test]
        public void Move_CompareInputCosts()
        {
            var actor = NewActor();
            try
            {
                var (clips, cycles) = Measure(actor, false);
                using var log = Table("Cost", "round,ports,stage,us,managedBytes");
                for (int round = -1; round < 7; round++)
                    for (int order = 0; order < 2; order++)
                    {
                        int ports = (round + order) % 2 == 0 ? 2 : 9;
                        var graph = PlayableGraph.Create("GaitProbe");
                        try
                        {
                            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                            var mixer = AnimationMixerPlayable.Create(graph, ports);
                            AnimationPlayableOutput.Create(graph, "Body", actor).SetSourcePlayable(mixer);
                            graph.Play();
                            var nodes = new AnimationClipPlayable[ports];
                            var lengths = clips.Select(c => (double)c.length).ToArray();
                            int last = -1;
                            void Bind(int j, int clip)
                            {
                                if (nodes[j].IsValid()) nodes[j].Destroy();
                                nodes[j] = AnimationClipPlayable.Create(graph, clips[clip]);
                                nodes[j].SetSpeed(0);
                                graph.Connect(nodes[j], 0, mixer, j);
                            }
                            void Run(string stage, int frames, bool alternate)
                            {
                                long bytes = GC.GetAllocatedBytesForCurrentThread();
                                long start = System.Diagnostics.Stopwatch.GetTimestamp();
                                for (int i = 0; i < frames; i++)
                                {
                                    int sector = alternate ? i % 2 : 0;
                                    int a = Compass[sector], b = Compass[sector + 1];
                                    if (ports == 9 && last < 0)
                                        for (int j = 0; j < ports; j++) Bind(j, j);
                                    if (ports == 2 && sector != last)
                                    {
                                        Bind(0, a);
                                        Bind(1, b);
                                    }
                                    last = sector;
                                    float t = sector == 0 ? 44f / 45 : 1f / 45;
                                    for (int j = 0; j < ports; j++)
                                    {
                                        int c = ports == 9 ? j : j == 0 ? a : b;
                                        mixer.SetInputWeight(j, c == a ? 1 - t : c == b ? t : 0);
                                        nodes[j].SetTime(c == 0 ? i / 30d : cycles[c].ToClipTime(i / 24d) * lengths[c]);
                                    }
                                    graph.Evaluate(0);
                                }
                                long elapsed = System.Diagnostics.Stopwatch.GetTimestamp() - start;
                                bytes = GC.GetAllocatedBytesForCurrentThread() - bytes;
                                double us = elapsed * 1e6 / System.Diagnostics.Stopwatch.Frequency / frames;
                                Assert.That(mixer.GetInputCount(), Is.EqualTo(ports));
                                Assert.That(nodes.All(n => n.IsValid()));
                                if (round >= 0) log?.WriteLine(FormattableString.Invariant($"{round},{ports},{stage},{us},{bytes}"));
                            }
                            Run("bind", 1, false);
                            Run("steady", 96, false);
                            Run("boundary", 96, true);
                        }
                        finally { graph.Destroy(); }
                    }
            }
            finally { Object.DestroyImmediate(actor.gameObject); }
        }

        [TestCase("Aligned")]
        [TestCase("DiagonalTap")]
        [TestCase("Launch")]
        public void Move_CombinedGait(string path)
        {
            foreach (int hz in new[] { 30, 60, 120 })
                for (int mode = 0; mode < 3; mode++)
                    RunMotion(path, hz, mode);
        }

        // Nine values ordered as in Measure. Inputs use a normalized speed, not m/s.
        private static void ResolveGait(double angle, float speed, float[] output)
        {
            if (double.IsNaN(angle) || double.IsInfinity(angle) || !(speed >= 0 && speed <= 1))
                throw new ArgumentOutOfRangeException();
            Array.Clear(output, 0, 9);
            double sector = ((angle % 360 + 360) % 360) / 45;
            int k = (int)sector;
            float fraction = (float)(sector - k);
            output[0] = 1 - speed;
            output[Compass[k]] = speed * (1 - fraction);
            output[Compass[(k + 1) % 8]] = speed * fraction;
        }

        private static void RampGait(float[] from, float[] target, double elapsed, double duration, float[] result)
        {
            if (!(elapsed >= 0 && duration >= 0) || double.IsInfinity(elapsed) || double.IsInfinity(duration))
                throw new ArgumentOutOfRangeException();
            float t = duration == 0 ? 1 : (float)Math.Min(1, elapsed / duration);
            for (int j = 0; j < 9; j++) result[j] = (1 - t) * from[j] + t * target[j];
        }

        [Test]
        public void Move_NormalizedWeightsRejectInvalidInputsAndWrap()
        {
            var a = new float[9];
            var b = new float[9];
            var c = new float[9];
            foreach (double bad in new[] { double.NaN, double.NegativeInfinity, double.PositiveInfinity })
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => ResolveGait(bad, 1, c));
                Assert.Throws<ArgumentOutOfRangeException>(() => ResolveGait(0, (float)bad, c));
                Assert.Throws<ArgumentOutOfRangeException>(() => RampGait(a, b, 0, bad, c));
            }
            Assert.Throws<ArgumentOutOfRangeException>(() => ResolveGait(0, -.1f, c));
            Assert.Throws<ArgumentOutOfRangeException>(() => ResolveGait(0, 1.1f, c));
            Assert.Throws<ArgumentOutOfRangeException>(() => RampGait(a, b, -.1, 1, c));
            ResolveGait(13, 0, a);
            Assert.That(a[0], Is.EqualTo(1));
            for (int i = -720; i <= 720; i++)
            {
                ResolveGait(i, .75f, a);
                ResolveGait(i + 360, .75f, b);
                CollectionAssert.AreEqual(a, b);
                Assert.That(a.Min(), Is.GreaterThanOrEqualTo(0));
                Assert.That(a.Sum(), Is.EqualTo(1).Within(.00001));
            }
            ResolveGait(-1, 1, a);
            ResolveGait(1, 1, b);
            RampGait(a, b, .04, .08, c);
            Assert.That(c[1], Is.EqualTo(44f / 45).Within(.00001));
            Assert.That(c[5], Is.EqualTo(c[8]).Within(.00001));
        }

        private sealed class GaitProbe : IDisposable
        {
            private PlayableGraph _graph;
            private AnimationMixerPlayable _base;
            private AnimationPlayableOutput _output;
            private AnimationLayerMixerPlayable _layers;
            private AnimationClipPlayable _upper;
            private readonly AnimationClipPlayable[] _nodes = new AnimationClipPlayable[9];
            private readonly double[] _lengths = new double[9];
            private readonly GaitCycle[] _cycles;

            internal GaitProbe(Animator actor, AnimationClip[] clips, GaitCycle[] cycles,
                AnimationClip attack = null, AvatarMask mask = null)
            {
                if (actor.hasBoundPlayables) throw new InvalidOperationException("Animator already bound.");
                _cycles = cycles;
                _graph = PlayableGraph.Create("IndependentGait");
                try
                {
                    _graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                    _base = AnimationMixerPlayable.Create(_graph, 9);
                    _output = AnimationPlayableOutput.Create(_graph, "Body", actor);
                    for (int j = 0; j < 9; j++)
                    {
                        _lengths[j] = clips[j].length;
                        _nodes[j] = AnimationClipPlayable.Create(_graph, clips[j]);
                        _nodes[j].SetSpeed(0);
                        _graph.Connect(_nodes[j], 0, _base, j);
                    }
                    if (attack)
                    {
                        _layers = AnimationLayerMixerPlayable.Create(_graph, 2);
                        _upper = AnimationClipPlayable.Create(_graph, attack);
                        _upper.SetSpeed(0);
                        _graph.Connect(_base, 0, _layers, 0);
                        _graph.Connect(_upper, 0, _layers, 1);
                        _layers.SetInputWeight(0, 1);
                        _layers.SetLayerMaskFromAvatarMask(1, mask);
                        _output.SetSourcePlayable(_layers);
                    }
                    else _output.SetSourcePlayable(_base);
                    _graph.Play();
                }
                catch { Dispose(); throw; }
            }

            internal int Nodes => _graph.IsValid() ? _graph.GetPlayableCount() : 0;
            internal int Outputs => _graph.IsValid() ? _graph.GetOutputCount() : 0;

            internal void Sample(float[] weights, double phase, double seconds, float layer = 0, double time = 0, bool split = false)
            {
                if (!_graph.IsValid()) throw new ObjectDisposedException(nameof(GaitProbe));
                for (int j = 0; j < 9; j++)
                {
                    _base.SetInputWeight(j, weights[j]);
                }
                if (split) _graph.Evaluate(0);
                for (int j = 0; j < 9; j++)
                {
                    _nodes[j].SetTime(j == 0 ? seconds % _lengths[0] : _cycles[j].ToClipTime(phase) * _lengths[j]);
                }
                if (_layers.IsValid())
                {
                    _upper.SetTime(time);
                    _layers.SetInputWeight(1, layer);
                }
                _graph.Evaluate(0);
            }

            public void Dispose()
            {
                if (!_graph.IsValid()) return;
                // Detach immediately so another owner can bind in this frame.
                if (_output.IsOutputValid()) _output.SetTarget(null);
                _graph.Destroy();
                _graph = default;
            }
        }

        [Test]
        public void Move_IndependentGraphMatchesResidentAtThreeSpeeds()
        {
            var actor = NewActor();
            var other = NewActor();
            try
            {
                var (clips, cycles) = Measure(actor, false);
                using var baseline = new ClipPlayback(other);
                var resident = new ResidentGait(baseline, clips, cycles);
                using var probe = new GaitProbe(actor, clips, cycles);
                var weights = new float[9];
                foreach (float speed in new[] { 0f, .5f, 1f })
                    for (int i = 0; i < 96; i++)
                    {
                        double angle = i * 3.75 - 1, phase = i * speed / 24d;
                        ResolveGait(angle, speed, weights);
                        probe.Sample(weights, phase, i / 30d);
                        resident.Sample(angle, speed, phase, i / 30d, false);
                        foreach (bool left in new[] { true, false })
                            Assert.That(Vector3.Distance(Foot(actor, left), Foot(other, left)), Is.LessThan(.001f));
                        foreach (var b in new[] { HumanBodyBones.Spine, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg })
                            Assert.That(Quaternion.Angle(actor.GetBoneTransform(b).localRotation,
                                other.GetBoneTransform(b).localRotation), Is.LessThan(.1f));
                    }
            }
            finally { Object.DestroyImmediate(actor.gameObject); Object.DestroyImmediate(other.gameObject); }
        }

        [Test]
        public void Move_MultipleGraphsReleaseOutputs()
        {
            var actors = new Animator[4];
            var probes = new GaitProbe[4];
            try
            {
                for (int j = 0; j < 4; j++) actors[j] = NewActor();
                var (clips, cycles) = Measure(actors[0], false);
                var weights = new float[9];
                using var log = Table("Crowd", "round,count,stage,us,bytes");
                for (int round = -1; round < 5; round++)
                    for (int order = 0; order < 2; order++)
                    {
                        int count = (round + order) % 2 == 0 ? 1 : 4;
                        foreach (string stage in new[] { "bind", "idle", "moving", "dispose" })
                        {
                            int frames = stage == "idle" || stage == "moving" ? 48 : 1;
                            long bytes = GC.GetAllocatedBytesForCurrentThread();
                            long begin = System.Diagnostics.Stopwatch.GetTimestamp();
                            for (int i = 0; i < frames; i++)
                                for (int j = 0; j < count; j++)
                                {
                                    if (stage == "bind") probes[j] = new GaitProbe(actors[j], clips, cycles);
                                    if (stage == "dispose") { probes[j].Dispose(); continue; }
                                    ResolveGait(i * 7.5 + j * 45, stage == "moving" ? 1 : 0, weights);
                                    probes[j].Sample(weights, i / 24d + j * .25, i / 30d);
                                }
                            long ticks = System.Diagnostics.Stopwatch.GetTimestamp() - begin;
                            bytes = GC.GetAllocatedBytesForCurrentThread() - bytes;
                            double us = ticks * 1e6 / System.Diagnostics.Stopwatch.Frequency / frames;
                            if (round >= 0) log?.WriteLine(FormattableString.Invariant($"{round},{count},{stage},{us},{bytes}"));
                            for (int j = 0; j < 4; j++)
                                Assert.That(actors[j].hasBoundPlayables, Is.EqualTo(j < count && stage != "dispose"), $"{stage}, actor {j}, count {count}");
                        }
                    }
            }
            finally
            {
                foreach (var p in probes) p?.Dispose();
                foreach (var a in actors) if (a) Object.DestroyImmediate(a.gameObject);
            }
        }

        [TestCase("Turns")]
        [TestCase("Flick")]
        [TestCase("Coast")]
        public void Move_IndependentRetargets(string path)
        {
            var actor = NewActor();
            var reference = NewActor();
            var mask = HumanoidMaskPreview.Create();
            try
            {
                var (clips, cycles) = Measure(actor, false);
                var attack = LoadMotion(PreviewPropBuilder.DefaultAttack);
                PreviewPropBuilder.MountRelease(actor, LoadMotion(PreviewPropBuilder.Release));
                using var graph = new GaitProbe(actor, clips, cycles, attack, mask);
                using var control = new GaitProbe(reference, clips, cycles);
                var headings = path == "Turns" ? new[] { 359, 1, 68, 203, 297, 114, 12 } :
                    path == "Flick" ? new[] { 12, 157, 284, 42, 224, 76, 310 } :
                    new[] { 55, 55, 178, 178, 313, 92, 92 };
                var starts = path == "Flick" ? new[] { 0, 8, 9, 11, 14, 35, 58 } :
                    new[] { 0, 8, 20, 34, 48, 62, 78 };
                var speeds = path == "Coast" ? new[] { 1f, 0, .5f, 0, 1, .5f, 0 } :
                    Enumerable.Repeat(1f, 7).ToArray();
                foreach (int hz in new[] { 30, 60, 120 })
                    foreach (int ms in new[] { 0, 80, 120 })
                    {
                        string name = $"{path}-{ms}-{hz}";
                        using var log = Table(name, "frame,angle,phase,idle,weight,action,id,stepM,stepDegrees,remaining");
                        using var file = log != null && hz == 30 ?
                            new BinaryWriter(File.Create(Path.Combine(Capture, name + ".bin"))) : null;
                        int ratio = hz / 30, n = 0;
                        var from = new float[9];
                        var target = new float[9];
                        var w = new float[9];
                        ResolveGait(headings[0], speeds[0], from);
                        Array.Copy(from, target, 9);
                        Vector3 left = default, right = default;
                        Quaternion previous = default;
                        double phase = 0;
                        float last = 1;
                        for (int i = 0; i < 96 * ratio; i++)
                        {
                            double elapsed = (i - starts[n] * ratio) / (double)hz;
                            RampGait(from, target, elapsed, ms / 1000d, w);
                            if (n + 1 < starts.Length && i == starts[n + 1] * ratio)
                            {
                                Array.Copy(w, from, 9);
                                n++;
                                ResolveGait(headings[n], speeds[n], target);
                                elapsed = 0;
                                RampGait(from, target, 0, ms / 1000d, w);
                                if (ms != 0) CollectionAssert.AreEqual(from, w);
                            }
                            float remaining = 0;
                            for (int j = 0; j < 9; j++) remaining += Math.Abs(target[j] - w[j]) * .5f;
                            Assert.That(w.Sum(), Is.EqualTo(1).Within(.00001));
                            Assert.That(w.Min(), Is.GreaterThanOrEqualTo(0));
                            if (elapsed >= ms / 1000d) Assert.That(remaining, Is.LessThan(.00001));
                            if (path != "Coast") Assert.That(w[0], Is.Zero);
                            // Exact area of the previous linear segment, including a partial final tick.
                            if (i > 0)
                            {
                                double dt = 1d / hz;
                                double tail = ms == 0 ? 0 : Math.Min(dt, Math.Max(0, elapsed - ms / 1000d));
                                double next = ms == 0 ? last : 1 - w[0];
                                phase += ((last + next) * .5 * (dt - tail) + next * tail) / .8;
                            }
                            last = 1 - w[0];
                            double seconds = i / (double)hz;
                            double time = Math.Max(0, seconds - .2);
                            float layer = Mathf.Clamp01((float)(Math.Min(time, attack.length - time) / .12));
                            graph.Sample(w, phase, seconds, layer, Math.Min(time, attack.length));
                            control.Sample(w, phase, seconds);
                            float Error(HumanBodyBones bone) => Quaternion.Angle(actor.GetBoneTransform(bone).localRotation,
                                reference.GetBoneTransform(bone).localRotation);
                            foreach (var b in new[] { HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg,
                                HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot, HumanBodyBones.Head })
                                Assert.That(Error(b), Is.LessThan(.1f));
                            if (i == 18 * ratio) Assert.That(Error(HumanBodyBones.RightUpperArm), Is.GreaterThan(1));
                            if (i == 95 * ratio) Assert.That(Error(HumanBodyBones.RightUpperArm), Is.LessThan(.1f));
                            var l = Foot(actor, true);
                            var r = Foot(actor, false);
                            var knee = actor.GetBoneTransform(HumanBodyBones.LeftLowerLeg).localRotation;
                            float step = i == 0 ? 0 : Mathf.Max(Vector3.Distance(l, left), Vector3.Distance(r, right));
                            float turn = i == 0 ? 0 : Quaternion.Angle(previous, knee);
                            previous = knee;
                            left = l;
                            right = r;
                            log?.WriteLine(FormattableString.Invariant($"{i},{headings[n]},{phase % 1},{w[0]},{layer},K125,1,{step},{turn},{remaining}"));
                            if (file != null && !RecoveryOnly) CaptureGeometry(actor.transform, 72 + i, file);
                        }
                    }
            }
            finally
            {
                Object.DestroyImmediate(mask);
                Object.DestroyImmediate(actor.gameObject);
                Object.DestroyImmediate(reference.gameObject);
            }
        }

        [Test]
        public void Move_GraphLeaseSurvivesLateDisposal()
        {
            var actor = NewActor();
            try
            {
                var (clips, cycles) = Measure(actor, false);
                var weights = new float[9];
                long start = GC.GetAllocatedBytesForCurrentThread();
                long used = UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong();
                var calibration = new byte[1024 * 1024];
                calibration[0] = 1;
                long threadDelta = GC.GetAllocatedBytesForCurrentThread() - start;
                long heapDelta = UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong() - used;
                GC.KeepAlive(calibration);
                using var log = Table("Lease", "iteration,nodes,outputs,threadCalibration,heapCalibration,heapUsed");
                GaitProbe prior = null;
                for (int i = 0; i < 64; i++)
                {
                    Assert.That(actor.hasBoundPlayables, Is.False);
                    using (var owner = new GaitProbe(actor, clips, cycles))
                    {
                        ResolveGait(i * 47, 1, weights);
                        owner.Sample(weights, i / 24d, i / 30d);
                        Assert.That(owner.Nodes, Is.EqualTo(10));
                        Assert.That(owner.Outputs, Is.EqualTo(1));
                        if (i == 0) Assert.Throws<InvalidOperationException>(() => new GaitProbe(actor, clips, cycles));
                        prior?.Dispose();
                        if (prior != null)
                            Assert.Throws<ObjectDisposedException>(() => prior.Sample(weights, 0, 0));
                        Assert.That(actor.hasBoundPlayables);
                        owner.Sample(weights, (i + 1) / 24d, (i + 1) / 30d);
                        log?.WriteLine($"{i},{owner.Nodes},{owner.Outputs},{threadDelta},{heapDelta},{UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong()}");
                        prior = owner;
                    }
                    Assert.That(actor.hasBoundPlayables, Is.False);
                    Assert.That(prior.Nodes, Is.Zero);
                    Assert.That(prior.Outputs, Is.Zero);
                }
                Debug.Log($"MOVE calibration thread={threadDelta} heap={heapDelta}");
            }
            finally { Object.DestroyImmediate(actor.gameObject); }
        }

        [TestCase("Breathe")]
        [TestCase("Stride")]
        [TestCase("Rebind")]
        public void Move_SuspendedSamplingAndClockRecovery(string scenario)
        {
            var actor = NewActor();
            var baseline = NewActor();
            var mask = HumanoidMaskPreview.Create();
            try
            {
                var (clips, cycles) = Measure(actor, false);
                var attack = LoadMotion(PreviewPropBuilder.DefaultAttack);
                PreviewPropBuilder.MountRelease(actor, LoadMotion(PreviewPropBuilder.Release));
                var bones = new[] { HumanBodyBones.Spine, HumanBodyBones.Head, HumanBodyBones.RightUpperArm,
                    HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot };
                var weights = new float[9];
                var frozen = new Quaternion[bones.Length];
                foreach (int hz in new[] { 30, 60, 120 })
                    for (int mode = 0; mode < 3; mode++)
                    {
                        int scale = hz / 30, begin = 15 * scale, end = 34 * scale;
                        string name = $"{scenario}-{mode}-{hz}";
                        using var log = Table(name, "frame,angle,phase,weight,action,id,sampled,tick,error,stepM");
                        using var file = log != null && hz == 30 ?
                            new BinaryWriter(File.Create(Path.Combine(Capture, name + ".bin"))) : null;
                        GaitProbe Make(Animator target) => new GaitProbe(target, clips, cycles, attack, mask);
                        using var live = Make(baseline);
                        var probe = Make(actor);
                        try
                        {
                            int count = 0;
                            float peak = 0;
                            Vector3 last = default;
                            (double angle, double phase, float layer) Evaluate(GaitProbe graph, int tick)
                            {
                                double time = tick / (double)hz;
                                double angle = scenario == "Rebind" ? (315 + 110 * time) % 360 : 45;
                                double phase = scenario == "Breathe" ? 0 : time / .8;
                                ResolveGait(angle, scenario == "Breathe" ? 0 : 1, weights);
                                double clipTime = Math.Max(0, time - (scenario == "Breathe" ? 1.45 : .2));
                                float layer = Mathf.Clamp01((float)(Math.Min(clipTime, attack.length - clipTime) / .12));
                                graph.Sample(weights, phase, time, layer, Math.Min(attack.length, clipTime));
                                return (angle, phase % 1, layer);
                            }

                            (double angle, double phase, float layer) state = default;
                            int tick = 0;
                            for (int i = 0; i < 96 * scale; i++)
                            {
                                Evaluate(live, i);
                                bool skip = mode != 0 && i >= begin && i < end;
                                if (scenario == "Rebind" && mode != 0 && i == end)
                                {
                                    var stale = probe;
                                    stale.Dispose();
                                    probe = Make(actor);
                                    stale.Dispose();
                                    Assert.That(actor.hasBoundPlayables);
                                }
                                if (!skip)
                                {
                                    tick = mode == 1 && i >= end ? i - (end - begin) : i;
                                    state = Evaluate(probe, tick);
                                    count++;
                                }
                                float error = 0;
                                for (int j = 0; j < bones.Length; j++)
                                {
                                    var q = actor.GetBoneTransform(bones[j]).localRotation;
                                    if (i == begin - 1) frozen[j] = q;
                                    if (skip) Assert.That(Quaternion.Angle(q, frozen[j]), Is.LessThan(.1f));
                                    error = Mathf.Max(error, Quaternion.Angle(q, baseline.GetBoneTransform(bones[j]).localRotation));
                                }
                                if (!skip && tick == i) Assert.That(error, Is.LessThan(.1f), $"{name} at {i}");
                                if (i >= end) peak = Mathf.Max(peak, error);
                                var foot = Foot(actor, true);
                                float step = i == 0 ? 0 : Vector3.Distance(foot, last);
                                last = foot;
                                log?.WriteLine(FormattableString.Invariant($"{i},{state.angle},{state.phase},{state.layer},K125,1,{(skip ? 0 : 1)},{tick},{error},{step}"));
                                if (file != null && !RecoveryOnly) CaptureGeometry(actor.transform, 72 + i, file);
                            }
                            Assert.That(count, Is.EqualTo(96 * scale - (mode == 0 ? 0 : end - begin)));
                            if (mode == 1) Assert.That(peak, Is.GreaterThan(1));
                        }
                        finally { probe.Dispose(); }
                        Assert.That(actor.hasBoundPlayables, Is.False);
                    }
            }
            finally
            {
                Object.DestroyImmediate(mask);
                Object.DestroyImmediate(actor.gameObject);
                Object.DestroyImmediate(baseline.gameObject);
            }
        }

        // Keep the gameplay clock and marker cursor independent of visual evaluation.
        private sealed class HiddenRun
        {
            internal readonly ActionClock Clock = new ActionClock();
            private readonly ActionMarkerCursor _cursor = new ActionMarkerCursor(
                new[] { (.24, "early"), (.61, "late"), (1d, "end") });
            private long _session;
            internal readonly System.Collections.Generic.List<string> Events =
                new System.Collections.Generic.List<string>();
            internal double Time { get; private set; }

            internal HiddenRun(bool shortClip)
            {
                Clock.Start(shortClip ? .85 : 1.3);
                _session = _cursor.Restart();
            }

            internal void Restart()
            {
                Clock.Start(1.3);
                _session = _cursor.Restart();
            }

            internal void Cancel(bool restart, System.Action onCancelled = null)
            {
                long old = Clock.Current.Id, prior = _session;
                Assert.That(Clock.TryCancel(old, out var cancelled));
                Assert.That(cancelled.Status, Is.EqualTo(ActionClock.State.Cancelled));
                Assert.That(_cursor.Cancel(prior));
                Events.Add($"{old}:cancel");
                onCancelled?.Invoke();
                if (restart)
                {
                    Assert.That(Clock.Start(1.3).Id, Is.GreaterThan(old));
                    _session = _cursor.Restart();
                }
                Assert.That(Clock.TryAdvance(old, 1, out _), Is.False);
                Assert.That(_cursor.Advance(prior, 1).Length, Is.Zero);
            }

            internal void Tick(double delta, bool paused)
            {
                if (!paused) Time += delta;
                var before = Clock.Current;
                if (before.Status == ActionClock.State.Completed || before.Status == ActionClock.State.Cancelled)
                {
                    Assert.That(Clock.TryAdvance(before.Id, delta, out _), Is.False);
                    return;
                }
                Assert.That(Clock.TrySetPaused(before.Id, paused, out _));
                Assert.That(Clock.TryAdvance(before.Id, delta, out var current));
                if (paused || delta == 0) Assert.That(current.ElapsedSeconds, Is.EqualTo(before.ElapsedSeconds));
                foreach (var marker in _cursor.Advance(_session, current.Progress))
                    Events.Add($"{current.Id}:{marker.Id}");
                Assert.That(_cursor.Advance(_session, current.Progress).Length, Is.Zero);
                if (current.Status == ActionClock.State.Completed) Events.Add($"{current.Id}:complete");
            }
        }

        private static bool RecoveryOnly => Environment.GetEnvironmentVariable("KV_CAPTURE_CURRENT_ONLY") == "1";
        private static readonly (double, double)[] RecoveryRates = { (0, .4), (.45, 2), (1, .6) };

        [Test]
        public void Move_RecoveryBindingParityAndRejection()
        {
            var actor = NewActor();
            var other = NewActor();
            try
            {
                var clip = LoadMotion(PreviewPropBuilder.DefaultAttack);
                var binding = actor.gameObject.AddComponent<Arpg.Integration.ActionAnimation.ActionKineVanceBinding>();
                var markers = new[] { (.5, "half") };
                var map = new ActionClipTimeMap(clip.length, .1, .9, RecoveryRates);
                using var probe = new ClipPlayback(other);
                probe.Play(clip);
                binding.StartOrReplace(clip, 1, .1, .9, RecoveryRates, markers);
                var id = binding.Current.Id;
                int delivered = 0;
                for (int i = 0; i < 60; i++)
                {
                    if (i == 15)
                    {
                        var prior = binding.Current;
                        Assert.Throws<ArgumentNullException>(() => { binding.StartOrReplace(null, 1, .1, .9, RecoveryRates, markers); });
                        Assert.Throws<ArgumentException>(() => { binding.StartOrReplace(clip, 1, .1, .9,
                            new[] { (0d, 0d), (1d, 0d) }, markers); });
                        Assert.That(binding.Current, Is.EqualTo(prior));
                    }
                    if (i > 0)
                    {
                        Assert.That(binding.TryAdvance(id, 1d / 60, out var result));
                        delivered += result.Markers.Length;
                    }
                    probe.Seek((float)map.SampleSeconds(i / 60d));
                    foreach (var bone in new[] { HumanBodyBones.RightUpperArm, HumanBodyBones.LeftFoot })
                        Assert.That(Quaternion.Angle(actor.GetBoneTransform(bone).localRotation,
                            other.GetBoneTransform(bone).localRotation), Is.LessThan(.1f), $"frame {i}");
                }
                Assert.That(delivered, Is.EqualTo(1));
            }
            finally { Object.DestroyImmediate(actor.gameObject); Object.DestroyImmediate(other.gameObject); }
        }

        [Test]
        public void Move_RecoveryOwnerConflictCancelsPending()
        {
            var actor = NewActor();
            try
            {
                var (clips, cycles) = Measure(actor, false);
                var run = new HiddenRun(false);
                run.Tick(.4, false);
                using var owner = new GaitProbe(actor, clips, cycles);
                try
                {
                    using var pending = new GaitProbe(actor, clips, cycles);
                    Assert.Fail("Acquired foreign Animator");
                }
                catch (InvalidOperationException ex)
                {
                    Assert.That(ex.Message, Is.EqualTo("Animator already bound."));
                    run.Cancel(false);
                }
                run.Tick(2, false);
                Assert.That(string.Join(",", run.Events), Is.EqualTo("1:early,1:cancel"));
                var weights = new float[9];
                ResolveGait(0, 1, weights);
                owner.Sample(weights, .3, .4, 0, 0);
                Assert.That(actor.hasBoundPlayables);
            }
            finally { Object.DestroyImmediate(actor.gameObject); }
        }

        [TestCase("Multi")]
        [TestCase("LateCancel")]
        [TestCase("Prewarm")]
        [TestCase("Finish")]
        [TestCase("Cancel")]
        [TestCase("SwitchHidden")]
        [TestCase("Pause")]
        public void Move_VisibilityDoesNotOwnActions(string scenario)
        {
            var actor = NewActor();
            var baseline = NewActor();
            var mask = HumanoidMaskPreview.Create();
            try
            {
                var (clips, cycles) = Measure(actor, false);
                var light = LoadMotion(PreviewPropBuilder.DefaultAttack);
                var release = LoadMotion(PreviewPropBuilder.Release);
                PreviewPropBuilder.MountRelease(actor, release);
                bool recovery = scenario == "Multi" || scenario == "LateCancel" || scenario == "Prewarm";
                var first = new ActionClipTimeMap(light.length, .1, .9, RecoveryRates);
                var second = new ActionClipTimeMap(release.length, .1, .9, RecoveryRates);
                var bones = Enumerable.Range(0, (int)HumanBodyBones.LastBone)
                    .Select(i => actor.GetBoneTransform((HumanBodyBones)i)).Where(t => t != null).Distinct().ToArray();
                var source = new Quaternion[bones.Length];
                var offsets = new Vector3[bones.Length];
                var checkedBones = new[] { HumanBodyBones.Head, HumanBodyBones.Spine, HumanBodyBones.LeftFoot,
                    HumanBodyBones.RightFoot, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm };
                foreach (int hz in new[] { 30, 60, 120 })
                    for (int mode = 0; mode < 3; mode++)
                    {
                        int scale = hz / 30, begin = 12 * scale, resume = 36 * scale;
                        string name = $"{scenario}-{mode}-{hz}";
                        using var log = Table(name, "frame,angle,phase,weight,action,id,sampled,paused,events,gameTime,error,stepM,blend,status");
                        using var file = log != null && hz == 30 && Environment.GetEnvironmentVariable("KV_FRUSTUM_ONLY") != "1" && scenario != "Cancel" && (recovery || !RecoveryOnly) ?
                            new BinaryWriter(File.Create(Path.Combine(Capture, name + ".bin"))) : null;
                        var run = new HiddenRun(scenario == "Finish");
                        var weights = new float[9];
                        var player = new GaitProbe(actor, clips, cycles, light, mask);
                        var control = new GaitProbe(baseline, clips, cycles, light, mask);
                        long bound = 1;
                        int evaluations = 0;
                        double recoveredAt = 0;
                        Vector3 foot = default;
                        try
                        {
                            for (int i = 0; i < 96 * scale; i++)
                            {
                                bool hidden = i >= begin && i < resume;
                                bool paused = (scenario == "Prewarm" && i >= 32 * scale && i < 41 * scale) || scenario == "Pause" && ((i >= 16 * scale && i < 25 * scale) ||
                                    (i >= 32 * scale && i < 41 * scale));
                                bool warm = recovery && mode == 1 && i == resume - 1;
                                bool skip = hidden && mode != 0 && !warm;
                                if (recovery && scenario != "Prewarm")
                                {
                                    if (i == 16 * scale || i == 22 * scale || i == 29 * scale)
                                    {
                                        long previous = run.Clock.Current.Id;
                                        run.Cancel(false, run.Restart);
                                        Assert.That(run.Clock.Current.Id, Is.EqualTo(previous + 1));
                                        control.Dispose();
                                        control = new GaitProbe(baseline, clips, cycles,
                                            run.Clock.Current.Id % 2 == 1 ? light : release, mask);
                                    }
                                    if (scenario == "LateCancel" && i == resume - 1) run.Cancel(false);
                                }
                                if (i == 20 * scale && (scenario == "Cancel" || scenario == "SwitchHidden"))
                                {
                                    run.Cancel(scenario == "SwitchHidden");
                                    if (scenario == "SwitchHidden")
                                    {
                                        control.Dispose();
                                        control = new GaitProbe(baseline, clips, cycles, release, mask);
                                    }
                                }
                                int count = run.Events.Count;
                                run.Tick(i == 0 ? 0 : 1d / hz, paused);
                                if (paused) Assert.That(run.Events.Count, Is.EqualTo(count));
                                if (i == resume)
                                {
                                    recoveredAt = run.Time;
                                    var checkpoint = run.Clock.Current;
                                    count = run.Events.Count;
                                    run.Tick(0, paused);
                                    Assert.That(run.Clock.Current, Is.EqualTo(checkpoint));
                                    Assert.That(run.Events.Count, Is.EqualTo(count));
                                    if (scenario == "Multi" || scenario == "LateCancel") Assert.That(checkpoint.Id, Is.EqualTo(4));
                                    if (scenario == "LateCancel") Assert.That(checkpoint.Status, Is.EqualTo(ActionClock.State.Cancelled));
                                    if (scenario == "Pause" || scenario == "Prewarm") Assert.That(checkpoint.Status, Is.EqualTo(ActionClock.State.Paused));
                                    if (scenario == "Finish") Assert.That(checkpoint.Status, Is.EqualTo(ActionClock.State.Completed));
                                    if (scenario == "Cancel") Assert.That(checkpoint.Status, Is.EqualTo(ActionClock.State.Cancelled));
                                    if (scenario == "SwitchHidden") Assert.That(checkpoint.Id, Is.EqualTo(2));
                                }
                                var snap = run.Clock.Current;
                                bool active = snap.Status == ActionClock.State.Paused || snap.Status == ActionClock.State.Running;
                                float layer = active ? Mathf.Clamp01((float)(Math.Min(snap.ElapsedSeconds,
                                    snap.DurationSeconds - snap.ElapsedSeconds) / .12)) : 0;
                                double clipTime = active ? snap.Progress * (snap.Id == 1 ? light.length : release.length) : 0;
                                if (recovery && active) clipTime = (snap.Id % 2 == 1 ? first : second).SampleSeconds(snap.Progress);
                                double angle = (315 + 105 * run.Time) % 360;
                                double phase = run.Time / .8;
                                ResolveGait(angle, 1, weights);
                                control.Sample(weights, phase, run.Time, layer, clipTime);
                                float blend = 1;
                                if (!skip)
                                {
                                    if (bound != snap.Id && active)
                                    {
                                        player.Dispose();
                                        player = new GaitProbe(actor, clips, cycles, snap.Id % 2 == 1 ? light : release, mask);
                                        bound = snap.Id;
                                    }
                                    if (recovery && !active && scenario == "LateCancel" && mode != 0)
                                        Assert.That(bound, Is.EqualTo(1));
                                    else Assert.That(bound, Is.EqualTo(snap.Id));
                                    player.Sample(weights, phase, run.Time, layer, clipTime);
                                    evaluations++;
                                    if (mode == 2 && i == begin - 1)
                                        for (int j = 0; j < bones.Length; j++)
                                        {
                                            source[j] = bones[j].localRotation;
                                            offsets[j] = bones[j].localPosition;
                                        }
                                    if (mode == 2 && i >= resume && (!recovery || (active && scenario != "Prewarm")))
                                    {
                                        // Presentation-only pose fade, with one initial quarter step.
                                        blend = Mathf.Clamp01(.25f + (float)((run.Time - recoveredAt) * 7.5));
                                        if (blend < 1)
                                            for (int j = 0; j < bones.Length; j++)
                                            {
                                                bones[j].localRotation = Quaternion.Slerp(source[j], bones[j].localRotation, blend);
                                                bones[j].localPosition = Vector3.Lerp(offsets[j], bones[j].localPosition, blend);
                                            }
                                    }
                                }
                                else blend = 0;
                                float error = checkedBones.Max(b => Quaternion.Angle(actor.GetBoneTransform(b).localRotation,
                                    baseline.GetBoneTransform(b).localRotation));
                                if (blend == 1) Assert.That(error, Is.LessThan(.1f), $"{name} at {i}");
                                var next = Foot(actor, true);
                                float step = i == 0 ? 0 : Vector3.Distance(next, foot);
                                if (skip) Assert.That(step, Is.LessThan(.00001f));
                                foot = next;
                                string key = active ? (snap.Id % 2 == 1 ? "K125" : "K103") : "BASE";
                                log?.WriteLine(FormattableString.Invariant($"{i},{angle},{phase % 1},{layer},{key},{snap.Id},{(skip ? 0 : 1)},{(paused ? 1 : 0)},{run.Events.Count},{run.Time},{error},{step},{blend},{snap.Status}"));
                                if (file != null) CaptureGeometry(actor.transform, 72 + i, file);
                            }
                            Assert.That(evaluations, Is.EqualTo(96 * scale - (mode == 0 ? 0 : resume - begin) + (recovery && mode == 1 ? 1 : 0)));
                            string expected = scenario == "SwitchHidden" ? "1:early,1:cancel,2:early,2:late,2:end,2:complete" :
                                scenario == "Cancel" ? "1:early,1:cancel" : "1:early,1:late,1:end,1:complete";
                            if (scenario == "Multi" || scenario == "LateCancel")
                                expected = "1:early,1:cancel,2:cancel,3:cancel," +
                                    (scenario == "Multi" ? "4:early,4:late,4:end,4:complete" : "4:cancel");
                            Assert.That(string.Join(",", run.Events), Is.EqualTo(expected));
                        }
                        finally { player.Dispose(); control.Dispose(); }
                    }
            }
            finally
            {
                Object.DestroyImmediate(mask);
                Object.DestroyImmediate(actor.gameObject);
                Object.DestroyImmediate(baseline.gameObject);
            }
        }

        // Orthographic half width 2, actor half width .5. A reversal at 51
        // defeats constant-velocity prediction; a cut at 56 defeats prewarming.
        private static float CameraX(int i)
        {
            if (i >= 12 && i < 36) return Mathf.Min(4, 2.4f + (36 - i) * .2f);
            if (i >= 48 && i < 56) return i == 49 ? 2.8f : i == 50 ? 2.6f : 4;
            return i == 72 || i == 74 ? 2.6f : 2.4f;
        }

        private static bool InView(Camera camera, float x)
        {
            camera.transform.position = new Vector3(x, 1, -5);
            return GeometryUtility.TestPlanesAABB(GeometryUtility.CalculateFrustumPlanes(camera),
                new Bounds(Vector3.up, new Vector3(1, 2, 1)));
        }

        private static float ViewInput(string scenario, int i)
        {
            bool outside = i == 12 || (i >= 24 && i <= 25) || (i >= 34 && i <= 37) ||
                (i >= 48 && i <= 59) || i == 72 || i == 74;
            if (scenario == "Yaw") return outside ? 60 : 0;
            if (scenario == "Zoom") return outside ? 30 : 80;
            if (i >= 48 && i <= 59) return Mathf.Min(5, 3.5f + (60 - i) * .5f);
            return outside ? 5 : 3.5f;
        }

        private static bool PerspectiveView(Camera camera, string scenario, float value)
        {
            camera.transform.rotation = Quaternion.Euler(0, scenario == "Yaw" ? value : 0, 0);
            camera.fieldOfView = scenario == "Zoom" ? Mathf.Clamp(value, 5, 120) : 60;
            return InView(camera, scenario == "Zoom" ? 3 : scenario == "Yaw" ? 0 : value);
        }

        [Test]
        public void Move_VisibilityCost()
        {
            var camera = new GameObject("Timing").AddComponent<Camera>();
            camera.enabled = false;
            var actor = NewActor();
            var mask = HumanoidMaskPreview.Create();
            try
            {
                var (clips, cycles) = Measure(actor, false);
                using var graph = new GaitProbe(actor, clips, cycles, LoadMotion(PreviewPropBuilder.DefaultAttack), mask);
                var weights = new float[9];
                ResolveGait(45, 1, weights);
                var bones = Enumerable.Range(0, (int)HumanBodyBones.LastBone)
                    .Select(i => actor.GetBoneTransform((HumanBodyBones)i)).Where(t => t).Distinct().ToArray();
                var rot = bones.Select(t => t.localRotation).ToArray();
                var pos = bones.Select(t => t.localPosition).ToArray();
                using var log = Table("ViewCost", "round,stage,us");
                for (int round = -2; round < 9; round++)
                {
                    int visible = 0;
                    for (int j = 0; j < 3; j++)
                    {
                        int stage = (j + round + 3) % 3;
                        long start = System.Diagnostics.Stopwatch.GetTimestamp();
                        for (int i = 0; i < 64; i++)
                        {
                            if (stage == 0)
                            {
                                if (InView(camera, i % 2 == 0 ? 0 : 20)) visible++;
                            }
                            else if (stage == 1) graph.Sample(weights, i / 64d, i / 60d, 1, i / 90d);
                            else
                                for (int b = 0; b < bones.Length; b++)
                                {
                                    bones[b].localRotation = Quaternion.Slerp(rot[b], bones[b].localRotation, .75f);
                                    bones[b].localPosition = Vector3.Lerp(pos[b], bones[b].localPosition, .75f);
                                }
                        }
                        double elapsed = (System.Diagnostics.Stopwatch.GetTimestamp() - start) * 1e6 /
                            System.Diagnostics.Stopwatch.Frequency / 64;
                        if (round >= 0) log?.WriteLine(FormattableString.Invariant($"{round},{stage},{elapsed}"));
                    }
                    Assert.That(visible, Is.EqualTo(32));
                }
            }
            finally
            {
                Object.DestroyImmediate(camera.gameObject);
                Object.DestroyImmediate(actor.gameObject);
                Object.DestroyImmediate(mask);
            }
        }

        [TestCase("Pan")]
        [TestCase("Yaw")]
        [TestCase("Zoom")]
        [TestCase("Swap")]
        [TestCase("Abort")]
        [TestCase("Freeze")]
        public void Move_FrustumRecovery(string scenario)
        {
            var camera = new GameObject("ViewProbe").AddComponent<Camera>();
            camera.enabled = false;
            bool grace = scenario == "Pan" || scenario == "Yaw" || scenario == "Zoom";
            camera.orthographic = !grace;
            camera.orthographicSize = 2;
            camera.aspect = 1;
            var actor = NewActor();
            var mask = HumanoidMaskPreview.Create();
            try
            {
                var (clips, cycles) = Measure(actor, false);
                var light = LoadMotion(PreviewPropBuilder.DefaultAttack);
                var release = LoadMotion(PreviewPropBuilder.Release);
                PreviewPropBuilder.MountRelease(actor, release);
                var bones = Enumerable.Range(0, (int)HumanBodyBones.LastBone)
                    .Select(i => actor.GetBoneTransform((HumanBodyBones)i)).Where(t => t).Distinct().ToArray();
                var reference = new Quaternion[96, bones.Length];
                var events = new string[96];
                var weights = new float[9];
                for (int mode = 0; mode < (grace ? 5 : 3); mode++)
                {
                    int delay = mode < 2 ? 0 : 1 << (mode - 2);
                    int hidden = 0;
                    bool skipped = false;
                    string name = $"{scenario}-{mode}-30";
                    using var log = Table(name, "frame,angle,action,id,sampled,paused,events,gameTime,error,stepM,blend,status,visible,predict");
                    bool record = grace ? Environment.GetEnvironmentVariable("KV_RETURN_ONLY") != "1" && (mode == 1 || mode == 3 || mode == 4) :
                        Environment.GetEnvironmentVariable("KV_GRACE_ONLY") != "1";
                    using var file = log == null || !record ? null : new BinaryWriter(File.Create(Path.Combine(Capture, name + ".bin")));
                    var run = new HiddenRun(false);
                    var graph = new GaitProbe(actor, clips, cycles, light, mask);
                    var map = new ActionClipTimeMap(light.length, .1, .9, RecoveryRates);
                    long bound = 1;
                    bool previous = true, predicted = false;
                    int hits = 0, misses = 0, wasted = 0, fade = 0;
                    var rotations = new Quaternion[bones.Length];
                    var positions = new Vector3[bones.Length];
                    Vector3 foot = default;
                    try
                    {
                        for (int i = 0; i < 96; i++)
                        {
                            float x = grace ? ViewInput(scenario, i) : CameraX(i);
                            bool visible = grace ? PerspectiveView(camera, scenario, x) : InView(camera, x);
                            bool entering = !previous && visible;
                            if (entering && !predicted) misses++;
                            if (predicted)
                            {
                                if (visible) hits++;
                                else wasted++;
                            }
                            bool warm, sample, paused;
                            if (grace)
                            {
                                warm = !visible && PerspectiveView(camera, scenario, 2 * x - ViewInput(scenario, i - 1));
                                hidden = visible ? 0 : hidden + 1;
                                sample = mode == 0 || hidden <= delay;
                                if (i == 12) run.Cancel(true);
                                if (i == 35) run.Cancel(false);
                                if (i == 36) run.Restart();
                                paused = i >= 24 && i <= 26;
                            }
                            else
                            {
                                warm = !visible && InView(camera, x + (x - CameraX(i - 1)));
                                // Rapid approach at 49 and slower approach at 50 both predict entry.
                                Assert.That(warm, Is.EqualTo(i == 35 || i == 49 || i == 50));
                                Assert.That(entering, Is.EqualTo(i == 36 || i == 56 || i == 73 || i == 75));
                                sample = mode == 0 || visible || (mode == 1 && warm);
                                if (i == 36 && scenario != "Freeze") run.Cancel(scenario == "Swap");
                                paused = scenario == "Freeze" && i >= 36 && i < 42;
                                if (scenario == "Freeze" && i == 50) run.Restart();
                                if (scenario == "Freeze" && i == 55) run.Cancel(true);
                            }
                            run.Tick(i == 0 ? 0 : 1d / 30, paused);
                            var snap = run.Clock.Current;
                            bool active = snap.Status == ActionClock.State.Running || paused;
                            string key = active ? (snap.Id % 2 == 1 ? "K125" : "K103") : "BASE";
                            double angle = (315 + 105 * run.Time) % 360;
                            float blend = sample ? 1 : 0;
                            if (sample)
                            {
                                if ((grace ? skipped : mode == 2) && entering && active && !paused && bound == snap.Id)
                                {
                                    fade = 3;
                                    for (int j = 0; j < bones.Length; j++)
                                    {
                                        rotations[j] = bones[j].localRotation;
                                        positions[j] = bones[j].localPosition;
                                    }
                                }
                                if (!active || paused || bound != snap.Id) fade = 0;
                                if (active && bound != snap.Id)
                                {
                                    graph.Dispose();
                                    var clip = snap.Id % 2 == 1 ? light : release;
                                    graph = new GaitProbe(actor, clips, cycles, clip, mask);
                                    map = new ActionClipTimeMap(clip.length, .1, .9, RecoveryRates);
                                    bound = snap.Id;
                                }
                                ResolveGait(angle, 1, weights);
                                graph.Sample(weights, run.Time / .8, run.Time, active ? 1 : 0,
                                    active ? map.SampleSeconds(snap.Progress) : 0);
                                if (fade > 0)
                                {
                                    blend = 1 - .25f * fade--;
                                    for (int j = 0; j < bones.Length; j++)
                                    {
                                        bones[j].localRotation = Quaternion.Slerp(rotations[j], bones[j].localRotation, blend);
                                        bones[j].localPosition = Vector3.Lerp(positions[j], bones[j].localPosition, blend);
                                    }
                                }
                            }
                            float error = 0;
                            for (int j = 0; j < bones.Length; j++)
                            {
                                var rotation = bones[j].localRotation;
                                if (mode == 0) reference[i, j] = rotation;
                                error = Mathf.Max(error, Quaternion.Angle(rotation, reference[i, j]));
                            }
                            if (blend == 1) Assert.That(error, Is.LessThan(.1f), $"{name} frame {i}");
                            if (!grace && (i == 36 || i == 56 && scenario != "Swap")) Assert.That(blend, Is.EqualTo(1));
                            if (i == 56 && mode == 2 && scenario == "Swap") Assert.That(blend, Is.EqualTo(.25f));
                            if (grace && entering && (i <= 38 || i >= 72 && delay > 0))
                                Assert.That(blend, Is.EqualTo(1));
                            string sequence = string.Join(",", run.Events);
                            if (mode == 0) events[i] = sequence;
                            Assert.That(sequence, Is.EqualTo(events[i]));
                            var next = Foot(actor, true);
                            float step = i == 0 ? 0 : Vector3.Distance(next, foot);
                            if (!sample) Assert.That(step, Is.LessThan(.00001f));
                            foot = next;
                            log?.WriteLine(FormattableString.Invariant($"{i},{angle},{key},{snap.Id},{(sample ? 1 : 0)},{(paused ? 1 : 0)},{run.Events.Count},{run.Time},{error},{step},{blend},{snap.Status},{(visible ? 1 : 0)},{(warm ? 1 : 0)}"));
                            if (file != null) CaptureGeometry(actor.transform, 72 + i, file);
                            skipped = !sample;
                            previous = visible;
                            predicted = warm;
                        }
                        if (grace)
                        {
                            Assert.That(hits + misses, Is.EqualTo(6));
                            Assert.That(events[95], Is.EqualTo("1:early,1:cancel,2:early,2:cancel,3:early,3:late,3:end,3:complete"));
                        }
                        else
                        {
                            Assert.That((hits, misses, wasted), Is.EqualTo((1, 3, 2)));
                            string expected = scenario == "Freeze" ? "1:early,1:late,1:end,1:complete,2:cancel,3:early,3:late,3:end,3:complete" :
                            "1:early,1:late,1:cancel" + (scenario == "Swap" ? ",2:early,2:late,2:end,2:complete" : "");
                            Assert.That(events[95], Is.EqualTo(expected));
                        }
                    }
                    finally { graph.Dispose(); }
                    Assert.That(actor.hasBoundPlayables, Is.False);
                }
            }
            finally
            {
                Object.DestroyImmediate(actor.gameObject);
                Object.DestroyImmediate(camera.gameObject);
                Object.DestroyImmediate(mask);
            }
        }

        [TestCase(1)]
        [TestCase(8)]
        [TestCase(12)]
        public void Move_ReturnPose(int gap) => ProbeReturn(gap, false);

        [TestCase(2)]
        [TestCase(6)]
        [TestCase(10)]
        public void Move_IrregularReturn(int gap) => ProbeReturn(gap, true);

        private static void ProbeReturn(int gap, bool irregular)
        {
            var actor = NewActor();
            var target = NewActor();
            var mask = HumanoidMaskPreview.Create();
            try
            {
                var (clips, cycles) = Measure(actor, false);
                var clip = LoadMotion(PreviewPropBuilder.DefaultAttack);
                PreviewPropBuilder.MountRelease(actor, LoadMotion(PreviewPropBuilder.Release));
                var map = new ActionClipTimeMap(clip.length, .1, .9, RecoveryRates);
                var ids = Enumerable.Range(0, (int)HumanBodyBones.LastBone).Select(i => (HumanBodyBones)i)
                    .Where(id => actor.GetBoneTransform(id) != null).ToArray();
                var bones = ids.Select(actor.GetBoneTransform).ToArray();
                var goal = ids.Select(target.GetBoneTransform).ToArray();
                var legs = bones.Select(b => b.IsChildOf(actor.GetBoneTransform(HumanBodyBones.LeftUpperLeg)) ||
                    b.IsChildOf(actor.GetBoneTransform(HumanBodyBones.RightUpperLeg))).ToArray();
                Assert.That(legs.Count(x => x), Is.GreaterThanOrEqualTo(6));
                var rotations = new Quaternion[bones.Length];
                var positions = new Vector3[bones.Length];
                var weights = new float[9];
                using var control = new GaitProbe(target, clips, cycles, clip, mask);
                foreach (int hz in new[] { 30, 60, 120 })
                for (int fixedTime = 0; fixedTime <= 1; fixedTime++)
                for (int mode = 0; mode < 3; mode++)
                {
                    int scale = hz / 30, delay = fixedTime == 1 ? scale : 1;
                    string name = (irregular ? "Jitter" : "Gap") + $"{gap}-{mode}-{hz}-{fixedTime}";
                    using var log = Table(name, "frame,angle,action,id,sampled,paused,events,gameTime,error,stepM,blend,status,visible,bone,upper,progress,handM,ankleM,toeY,refToeY,toeX,toeZ,refX,refZ");
                    using var file = log != null && Environment.GetEnvironmentVariable("KV_SUPPORT_ONLY") != "1" && (irregular || Environment.GetEnvironmentVariable("KV_ENTRY_ONLY") != "1") && hz == 30 && fixedTime == 1 ?
                        new BinaryWriter(File.Create(Path.Combine(Capture, name + ".bin"))) : null;
                    using var player = new GaitProbe(actor, clips, cycles, clip, mask);
                    var run = new HiddenRun(false);
                    Vector3 foot = default;
                    double last = 0;
                    double At(int frame)
                    {
                        int local = frame % (32 * scale);
                        int window = (frame / (32 * scale) == 0 ? 14 : frame / (32 * scale) == 1 ? 20 : 27) * scale;
                        bool anchor = local == 0 || local == window || local == window - gap * scale;
                        return (frame + (!irregular || anchor ? 0 : frame % 2 == 0 ? .32 : -.32)) / hz;
                    }
                    for (int i = 0; i < 96 * scale; i++)
                    {
                        int cycle = i / (32 * scale);
                        int resume = (cycle * 32 + (cycle == 0 ? 14 : cycle == 1 ? 20 : 27)) * scale;
                        int begin = resume - gap * scale;
                        int stop = begin + delay;
                        if (irregular && fixedTime == 1)
                        {
                            stop = begin;
                            while (stop < resume && At(stop) - At(begin) < 1d / 30 - 1e-9) stop++;
                        }
                        bool visible = i < resume - gap * scale || i >= resume;
                        bool sample = i < stop || i >= resume;
                        bool restart = i > 0 && i % (32 * scale) == 0;
                        if (restart && !irregular) run.Cancel(true);
                        run.Tick(irregular ? At(i) - last : i == 0 ? 0 : 1d / hz, false);
                        last = At(i);
                        if (restart && irregular) run.Cancel(true);
                        var snap = run.Clock.Current;
                        double angle = (315 + run.Time * 105) % 360;
                        ResolveGait(angle, 1, weights);
                        double t = map.SampleSeconds(snap.Progress);
                        control.Sample(weights, run.Time / .8, run.Time, 1, t);
                        float blend = sample ? 1 : 0;
                        if (sample)
                        {
                            player.Sample(weights, run.Time / .8, run.Time, 1, t);
                            if (i == stop - 1)
                                for (int j = 0; j < bones.Length; j++)
                                {
                                    rotations[j] = bones[j].localRotation;
                                    positions[j] = bones[j].localPosition;
                                }
                            if (mode != 0 && resume > stop && i >= resume && (irregular ? last - At(resume) < .1 - 1e-9 : i < resume + 3 * scale))
                            {
                                blend = .25f + (irregular ? (float)((last - At(resume)) * 7.5) : .75f * (i - resume) / (3 * scale));
                                for (int j = 0; j < bones.Length; j++)
                                {
                                    if (mode == 2 && !legs[j]) continue;
                                    bones[j].localRotation = Quaternion.Slerp(rotations[j], bones[j].localRotation, blend);
                                    bones[j].localPosition = Vector3.Lerp(positions[j], bones[j].localPosition, blend);
                                }
                            }
                        }
                        float error = 0, upper = 0;
                        int worst = 0;
                        for (int j = 0; j < bones.Length; j++)
                        {
                            float delta = Quaternion.Angle(bones[j].localRotation, goal[j].localRotation);
                            if (delta > error) { error = delta; worst = j; }
                            if (!legs[j]) upper = Mathf.Max(upper, delta);
                        }
                        if (blend == 1) Assert.That(error, Is.LessThan(.1f));
                        if (sample && mode == 2) Assert.That(upper, Is.LessThan(.1f));
                        var next = Foot(actor, true);
                        float step = i == 0 ? 0 : Vector3.Distance(next, foot);
                        if (!sample) Assert.That(step, Is.LessThan(.00001f));
                        foot = next;
                        float Distance(HumanBodyBones id) => Vector3.Distance(actor.GetBoneTransform(id).position,
                            target.GetBoneTransform(id).position);
                        var toe = actor.GetBoneTransform(HumanBodyBones.LeftToes).position;
                        var referenceToe = target.GetBoneTransform(HumanBodyBones.LeftToes).position;
                        float hand = Distance(HumanBodyBones.RightHand);
                        if (sample && mode == 2) Assert.That(hand, Is.LessThan(.001f));
                        log?.WriteLine(FormattableString.Invariant($"{i},{angle},K125,{snap.Id},{(sample ? 1 : 0)},0,{run.Events.Count},{run.Time},{error},{step},{blend},Running,{(visible ? 1 : 0)},{ids[worst]},{upper},{snap.Progress},{hand},{Distance(HumanBodyBones.LeftFoot)},{toe.y},{referenceToe.y},{toe.x},{toe.z},{referenceToe.x},{referenceToe.z}"));
                        if (file != null) CaptureGeometry(actor.transform, 72 + i, file);
                    }
                    Assert.That(string.Join(",", run.Events), Is.EqualTo("1:early,1:late,1:cancel,2:early,2:late,2:cancel,3:early,3:late"));
                }
            }
            finally
            {
                Object.DestroyImmediate(mask);
                Object.DestroyImmediate(actor.gameObject);
                Object.DestroyImmediate(target.gameObject);
            }
        }

        private sealed class EvaluationCounter : PlayableBehaviour
        {
            public int Calls;
            public override void PrepareFrame(Playable playable, FrameData info) => Calls++;

            internal static EvaluationCounter Attach(PlayableGraph graph)
            {
                var node = ScriptPlayable<EvaluationCounter>.Create(graph);
                ScriptPlayableOutput.Create(graph, "Evaluation probe").SetSourcePlayable(node);
                return node.GetBehaviour();
            }
        }

        [TestCase("Finish")]
        [TestCase("Cancel")]
        [TestCase("Chain")]
        public void Move_CountReturnEvaluations(string route)
        {
            const string path = "Assets/Arpg/Content/Characters/RobotExpressive/";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path + "PF_RobotExpressive.prefab");
            var punch = AssetDatabase.LoadAssetAtPath<ActionClipDefinition>(path + "SO_Punch.asset");
            var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(path + "MASK_UpperBody.mask");
            using var log = Table("Counts" + route, "phaseOnly,terminal,restore,repeat,changed,speedChange,markers,finished");
            var actors = new GameObject[2];
            Transform[] reference = null;
            var checkpoints = new (Vector3, Quaternion)[4][];
            try
            {
                for (int mode = 0; mode < 2; mode++)
                {
                    var actor = actors[mode] = Object.Instantiate(prefab);
                    actor.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    var player = actor.GetComponent<CharacterActionPlayer>();
                    player.ConfigureTransitions(.1f, .2f, .15f);
                    Assert.That(player.SampleLocomotionSpeed(3, .55));
                    const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance |
                        System.Reflection.BindingFlags.NonPublic;
                    var owner = (ClipPlayback)typeof(CharacterActionPlayer).GetField("_playback", flags).GetValue(player);
                    var cycles = (GaitCycle[])typeof(CharacterActionPlayer).GetField("_cycles", flags).GetValue(player);
                    var graph = (PlayableGraph)typeof(ClipPlayback).GetField("_graph", flags).GetValue(owner);
                    var counter = EvaluationCounter.Attach(graph);
                    long id = player.StartMaskedAction(punch, mask), next = 0;
                    int markers = 0, finished = 0;
                    player.Marker += (key, cue) => markers += key == id && cue == "punch" ? 1 : 100;
                    player.Finished += state =>
                    {
                        if (state.Id != id) return;
                        finished++;
                        if (route == "Chain") next = player.StartMaskedAction(punch, mask);
                    };
                    Assert.That(player.Advance(id, .44));
                    counter.Calls = 0;
                    Assert.That(route == "Cancel" ? player.Cancel(id) : player.Advance(id, .5));
                    int terminal = counter.Calls;
                    Assert.That(terminal, Is.Positive);
                    Assert.That(player.Advance(id, .01) || player.Cancel(id), Is.False);
                    Assert.That(counter.Calls, Is.EqualTo(terminal));
                    var bones = actor.GetComponentsInChildren<Transform>(true);
                    if (mode == 0) reference = bones;
                    // Store each checkpoint before advancing the reference to the next one.
                    int Step(double phase, double delta, float speed, int index)
                    {
                        counter.Calls = 0;
                        if (mode == 0 || speed != 3)
                            Assert.That(player.SampleLocomotionSpeed(speed, phase, delta));
                        else
                        {
                            // Probe only. This bypasses the player's movement cache, so never reuse it in production.
                            owner.SampleSpeedBlendPhase(cycles, phase);
                            owner.AdvancePoseFade(delta);
                            if (next == 0) owner.AdvanceLayer(delta);
                        }
                        if (mode == 0)
                            checkpoints[index] = bones.Select(b => (b.localPosition, b.localRotation)).ToArray();
                        else
                        {
                            Assert.That(bones.Length, Is.EqualTo(reference.Length));
                            for (int i = 0; i < bones.Length; i++)
                            {
                                var pose = checkpoints[index][i];
                                Assert.That(Vector3.Distance(bones[i].localPosition, pose.Item1), Is.LessThan(.0001f));
                                Assert.That(Quaternion.Angle(bones[i].localRotation, pose.Item2), Is.LessThan(.1f));
                            }
                        }
                        return counter.Calls;
                    }
                    int restore = Step(.85, .25, 3, 0);
                    int repeat = Step(.85, 0, 3, 1);
                    int changed = Step(.95, .03, 3, 2);
                    int speedChange = Step(.15, .03, 2, 3);
                    Assert.That(restore, Is.EqualTo((next == 0 ? 3 : 2) - mode));
                    Assert.That(repeat, Is.EqualTo(2 - mode));
                    Assert.That(changed, Is.EqualTo(2 - mode));
                    Assert.That(speedChange, Is.EqualTo(2));
                    Assert.That(markers, Is.EqualTo(1));
                    Assert.That(finished, Is.EqualTo(1));
                    if (route == "Chain")
                    {
                        Assert.That(next, Is.GreaterThan(id));
                        Assert.That(player.Advance(next, .12));
                        Assert.That(player.ActionLayerWeight, Is.Positive);
                    }
                    else Assert.That(player.ActionLayerWeight, Is.Zero);
                    log?.WriteLine($"{mode},{terminal},{restore},{repeat},{changed},{speedChange},{markers},{finished}");
                }
            }
            finally { foreach (var actor in actors) if (actor) Object.DestroyImmediate(actor); }
        }

        [TestCase("Run", 0)]
        [TestCase("Strafe", 90)]
        [TestCase("Back", 180)]
        public void Move_PhaseEvaluation(string key, int angle)
        {
            var actor = NewActor();
            var mask = HumanoidMaskPreview.Create();
            try
            {
                var (clips, cycles) = Measure(actor, false);
                var clip = LoadMotion(PreviewPropBuilder.DefaultAttack);
                PreviewPropBuilder.MountRelease(actor, LoadMotion(PreviewPropBuilder.Release));
                var map = new ActionClipTimeMap(clip.length, .1, .9, RecoveryRates);
                var feet = new[] { HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot,
                    HumanBodyBones.LeftHand, HumanBodyBones.RightHand }.Select(actor.GetBoneTransform).ToArray();
                var poses = new Vector3[96, 4];
                var weights = new float[9];
                ResolveGait(angle, 1, weights);
                for (int mode = 0; mode < 3; mode++)
                {
                    string name = key + "-" + mode;
                    using var log = Table(name, "frame,angle,action,id,paused,events,gameTime,status,calls,foot,hand,ticks");
                    using var file = log == null ? null : new BinaryWriter(File.Create(Path.Combine(Capture, name + ".bin")));
                    using var probe = new GaitProbe(actor, clips, cycles, clip, mask);
                    var run = new HiddenRun(false);
                    float peak = 0;
                    for (int i = 0; i < 96; i++)
                    {
                        if (i == 42 || i == 84) run.Restart();
                        run.Tick(i == 0 ? 0 : 1d / 30, false);
                        var snap = run.Clock.Current;
                        double time = map.SampleSeconds(snap.Progress);
                        double phase = (mode == 1 ? i - i % 6 : i) / 24d;
                        long start = System.Diagnostics.Stopwatch.GetTimestamp();
                        probe.Sample(weights, phase, run.Time, 1, time, mode == 0);
                        long elapsed = System.Diagnostics.Stopwatch.GetTimestamp() - start;
                        float foot = 0, hand = 0;
                        for (int j = 0; j < feet.Length; j++)
                        {
                            if (mode == 0) poses[i, j] = feet[j].position;
                            float error = Vector3.Distance(poses[i, j], feet[j].position);
                            if (j < 2) foot = Mathf.Max(foot, error);
                            else hand = Mathf.Max(hand, error);
                        }
                        peak = Mathf.Max(peak, foot);
                        if (mode == 2) Assert.That(Mathf.Max(hand, foot), Is.LessThan(.001f));
                        log?.WriteLine(FormattableString.Invariant($"{i},{angle},K125,{snap.Id},0,{run.Events.Count},{run.Time},{snap.Status},{(mode == 0 ? 2 : 1)},{foot},{hand},{elapsed}"));
                        if (file != null) CaptureGeometry(actor.transform, 72 + i, file);
                    }
                    if (mode == 1) Assert.That(peak, Is.GreaterThan(.05f));
                }
            }
            finally { Object.DestroyImmediate(actor.gameObject); Object.DestroyImmediate(mask); }
        }

        [TestCase("ForwardLeft", 0, true)]
        [TestCase("ForwardRight", 0, false)]
        [TestCase("SideLeft", 90, true)]
        public void Move_SupportReturn(string key, int angle, bool left)
        {
            var actor = NewActor();
            var target = NewActor();
            var mask = HumanoidMaskPreview.Create();
            try
            {
                var (clips, cycles) = Measure(actor, false);
                var clip = LoadMotion(PreviewPropBuilder.DefaultAttack);
                PreviewPropBuilder.MountRelease(actor, LoadMotion(PreviewPropBuilder.Release));
                var map = new ActionClipTimeMap(clip.length, .1, .9, RecoveryRates);
                var toeId = left ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes;
                var toe = actor.GetBoneTransform(toeId);
                var goal = target.GetBoneTransform(toeId);
                var support = actor.GetBoneTransform(left ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
                var swing = actor.GetBoneTransform(left ? HumanBodyBones.RightUpperLeg : HumanBodyBones.LeftUpperLeg);
                var bones = Enumerable.Range(0, (int)HumanBodyBones.LastBone)
                    .Select(i => actor.GetBoneTransform((HumanBodyBones)i)).Where(b => b &&
                        (b.IsChildOf(support) || b.IsChildOf(swing))).Distinct().ToArray();
                var rotations = new Quaternion[bones.Length];
                var positions = new Vector3[bones.Length];
                var weights = new float[9];
                ResolveGait(angle, 1, weights);
                using var reference = new GaitProbe(target, clips, cycles, clip, mask);
                // Find a three-frame near-floor interval in a cyclic 120 Hz sweep.
                float[] heights = new float[96];
                for (int j = 0; j < heights.Length; j++)
                {
                    reference.Sample(weights, j / 96d, 0, 1, map.SampleSeconds(.4));
                    heights[j] = goal.position.y;
                }
                int first = Enumerable.Range(0, 96).OrderBy(j => Mathf.Max(heights[j],
                    Mathf.Max(heights[(j + 4) % 96], heights[(j + 8) % 96]))).First();
                float floor = heights.Min();
                for (int mode = 0; mode < 3; mode++)
                {
                    string name = $"{key}-{mode}";
                    using var log = Table(name, "frame,angle,action,id,sampled,paused,events,gameTime,blend,status,visible,handM,x,z,height,refX,refZ,refHeight,phase,offset");
                    using var file = log == null ? null : new BinaryWriter(File.Create(Path.Combine(Capture, name + ".bin")));
                    using var player = new GaitProbe(actor, clips, cycles, clip, mask);
                    var run = new HiddenRun(false);
                    int covered = 0;
                    for (int i = 0; i < 96; i++)
                    {
                        int section = Mathf.Min(2, i / 24);
                        int resume = 16 + section * 24;
                        int begin = resume - (4 + 3 * section);
                        bool visible = i < begin || i >= resume;
                        bool sample = visible || i == begin;
                        if (i == 28 || i == 52 || i == 80) run.Cancel(true);
                        run.Tick(i == 0 ? 0 : 1d / 30, false);
                        var snap = run.Clock.Current;
                        double phase = (first + 96 + (i - 16) * 4) / 96d;
                        double time = map.SampleSeconds(snap.Progress);
                        reference.Sample(weights, phase, run.Time, 1, time);
                        float blend = sample ? 1 : 0;
                        if (sample)
                        {
                            player.Sample(weights, phase, run.Time, 1, time);
                            if (i == begin)
                                for (int j = 0; j < bones.Length; j++)
                                {
                                    rotations[j] = bones[j].localRotation;
                                    positions[j] = bones[j].localPosition;
                                }
                            if (mode != 0 && i >= resume && i < resume + 3)
                            {
                                blend = .25f * (i - resume + 1);
                                for (int j = 0; j < bones.Length; j++)
                                {
                                    if (mode == 2 && bones[j].IsChildOf(support)) continue;
                                    bones[j].localRotation = Quaternion.Slerp(rotations[j], bones[j].localRotation, blend);
                                    bones[j].localPosition = Vector3.Lerp(positions[j], bones[j].localPosition, blend);
                                }
                            }
                        }
                        var root = (angle == 0 ? Vector3.forward : Vector3.right) * (i * .1f);
                        actor.transform.position = target.transform.position = root;
                        float Hand(HumanBodyBones id) => Vector3.Distance(actor.GetBoneTransform(id).position,
                            target.GetBoneTransform(id).position);
                        float hand = Mathf.Max(Hand(HumanBodyBones.LeftHand), Hand(HumanBodyBones.RightHand));
                        if (sample) Assert.That(hand, Is.LessThan(.001f));
                        if (sample && (mode != 1 || blend == 1))
                            Assert.That(Vector3.Distance(toe.position, goal.position), Is.LessThan(.001f));
                        if (i >= resume && i < resume + 3 && goal.position.y <= floor + .03f) covered++;
                        var p = toe.position;
                        var q = goal.position;
                        log?.WriteLine(FormattableString.Invariant($"{i},{angle},K125,{snap.Id},{(sample ? 1 : 0)},0,{run.Events.Count},{run.Time},{blend},Running,{(visible ? 1 : 0)},{hand},{p.x},{p.z},{p.y-floor},{q.x},{q.z},{q.y-floor},{phase},{i-resume}"));
                        if (file != null) CaptureGeometry(actor.transform, 72 + i, file);
                    }
                    Assert.That(covered, Is.EqualTo(9), key);
                    Assert.That(string.Join(",", run.Events), Is.EqualTo("1:early,1:late,1:cancel,2:early,2:late,2:cancel,3:early,3:late,3:cancel,4:early"));
                }
            }
            finally
            {
                Object.DestroyImmediate(actor.gameObject);
                Object.DestroyImmediate(target.gameObject);
                Object.DestroyImmediate(mask);
            }
        }

        [TestCase(1)]
        [TestCase(10)]
        [TestCase(20)]
        public void Move_ResidentEntryCost(int count)
        {
            const string folder = "Assets/Arpg/Content/Characters/RobotExpressive/";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "PF_RobotExpressive.prefab");
            var punch = AssetDatabase.LoadAssetAtPath<ActionClipDefinition>(folder + "SO_Punch.asset");
            var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(folder + "MASK_UpperBody.mask");
            var camera = new GameObject("ResidentView").AddComponent<Camera>();
            camera.enabled = false;
            camera.aspect = 1;
            var actors = new GameObject[count];
            var players = new CharacterActionPlayer[count];
            var ids = new long[count];
            var markers = new int[count];
            var finishes = new int[count];
            using var log = Table($"Resident{count}", "round,entryUs,entryBytes,finishUs,finishBytes,disposeUs,disposeBytes,calibration,heapProbe,heapDelta,advanceUs,returnUs");
            try
            {
                long heap = UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong();
                long startBytes = GC.GetAllocatedBytesForCurrentThread();
                var calibration = new byte[65536];
                long probe = GC.GetAllocatedBytesForCurrentThread() - startBytes;
                long heapProbe = UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong() - heap;
                GC.KeepAlive(calibration);
                for (int round = -2; round < 9; round++)
                {
                    Assert.That(InView(camera, 20), Is.False);
                    for (int j = 0; j < count; j++)
                    {
                        int slot = j;
                        actors[j] = Object.Instantiate(prefab);
                        actors[j].GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
                        var player = players[j] = actors[j].GetComponent<CharacterActionPlayer>();
                        markers[j] = finishes[j] = 0;
                        player.Marker += (id, cue) => markers[slot] += id == ids[slot] && cue == "punch" ? 1 : 100;
                        player.Finished += s => finishes[slot] += s.Id == ids[slot] && s.Status == ActionClock.State.Completed ? 1 : 100;
                        player.ConfigureTransitions(.1f, .2f, .15f);
                        Assert.That(player.SampleLocomotionSpeed(2, 0));
                        ids[j] = player.StartMaskedAction(punch, mask);
                        Assert.That(player.Advance(ids[j], .39));
                        Assert.That(markers[j], Is.Zero);
                    }
                    long bytes = GC.GetAllocatedBytesForCurrentThread();
                    long start = System.Diagnostics.Stopwatch.GetTimestamp();
                    bool ok = InView(camera, 0);
                    for (int j = 0; j < count; j++)
                    {
                        ok &= players[j].SampleLocomotionSpeed(3, .55, .05);
                        ok &= players[j].Advance(ids[j], .05);
                    }
                    long entry = System.Diagnostics.Stopwatch.GetTimestamp() - start;
                    long entryBytes = GC.GetAllocatedBytesForCurrentThread() - bytes;
                    Assert.That(ok);
                    for (int j = 0; j < count; j++)
                    {
                        var snap = actors[j].GetComponent<ActionKineVanceBinding>().Current;
                        Assert.That(snap.Id, Is.EqualTo(ids[j]));
                        Assert.That(snap.ElapsedSeconds, Is.EqualTo(.44).Within(1e-6));
                        Assert.That(players[j].ActionLayerWeight, Is.GreaterThan(0));
                        Assert.That(markers[j], Is.EqualTo(1));
                    }
                    heap = UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong();
                    bytes = GC.GetAllocatedBytesForCurrentThread();
                    start = System.Diagnostics.Stopwatch.GetTimestamp();
                    for (int j = 0; j < count; j++) ok &= players[j].Advance(ids[j], .5);
                    long advanced = System.Diagnostics.Stopwatch.GetTimestamp() - start;
                    for (int j = 0; j < count; j++) ok &= players[j].SampleLocomotionSpeed(3, .85, .25);
                    long finish = System.Diagnostics.Stopwatch.GetTimestamp() - start;
                    long finishBytes = GC.GetAllocatedBytesForCurrentThread() - bytes;
                    long heapDelta = UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong() - heap;
                    Assert.That(ok);
                    bytes = GC.GetAllocatedBytesForCurrentThread();
                    start = System.Diagnostics.Stopwatch.GetTimestamp();
                    for (int j = 0; j < count; j++) Object.DestroyImmediate(actors[j]);
                    long dispose = System.Diagnostics.Stopwatch.GetTimestamp() - start;
                    long disposeBytes = GC.GetAllocatedBytesForCurrentThread() - bytes;
                    for (int j = 0; j < count; j++)
                    {
                        Assert.That(markers[j], Is.EqualTo(1));
                        Assert.That(finishes[j], Is.EqualTo(1));
                    }
                    double us = 1e6 / System.Diagnostics.Stopwatch.Frequency;
                    if (round >= 0) log?.WriteLine(FormattableString.Invariant($"{round},{entry*us},{entryBytes},{finish*us},{finishBytes},{dispose*us},{disposeBytes},{probe},{heapProbe},{heapDelta},{advanced*us},{(finish-advanced)*us}"));
                }
            }
            finally
            {
                foreach (var actor in actors) if (actor) Object.DestroyImmediate(actor);
                Object.DestroyImmediate(camera.gameObject);
            }
        }

        [Test]
        public void Move_CrowdReturnCost()
        {
            var actors = new Animator[20];
            var graphs = new GaitProbe[actors.Length];
            var mask = HumanoidMaskPreview.Create();
            try
            {
                actors[0] = NewActor();
                var (clips, cycles) = Measure(actors[0], false);
                var clip = LoadMotion(PreviewPropBuilder.DefaultAttack);
                var weights = new float[9];
                ResolveGait(45, 1, weights);
                using var log = Table("ReturnCost", "count,round,us,bytes");
                for (int j = 0; j < graphs.Length; j++)
                {
                    if (j > 0) actors[j] = NewActor();
                    graphs[j] = new GaitProbe(actors[j], clips, cycles, clip, mask);
                    Assert.That(actors[j].hasBoundPlayables);
                }
                int[] counts = { 1, 5, 10, 20 };
                for (int round = -3; round < 15; round++)
                for (int k = 0; k < counts.Length; k++)
                {
                    int count = counts[(round + 4 + k) % 4];
                    for (int j = 0; j < count; j++) graphs[j].Sample(weights, .1, .08, 1, .05);
                    long before = GC.GetAllocatedBytesForCurrentThread();
                    long start = System.Diagnostics.Stopwatch.GetTimestamp();
                    for (int j = 0; j < count; j++) graphs[j].Sample(weights, .6, .48, 1, .5);
                    long ticks = System.Diagnostics.Stopwatch.GetTimestamp() - start;
                    long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
                    double us = ticks * 1e6 / System.Diagnostics.Stopwatch.Frequency;
                    if (round >= 0) log?.WriteLine(FormattableString.Invariant($"{count},{round},{us},{bytes}"));
                }
                for (int j = 0; j < graphs.Length; j++)
                {
                    graphs[j].Dispose();
                    Assert.That(actors[j].hasBoundPlayables, Is.False);
                }
            }
            finally
            {
                foreach (var graph in graphs) graph?.Dispose();
                foreach (var actor in actors) if (actor) Object.DestroyImmediate(actor.gameObject);
                Object.DestroyImmediate(mask);
            }
        }

        private static void RunMotion(string path, int hz, int mode)
        {
            bool study = mode >= 0;
            bool half = path == "Half";
            bool interrupt = path == "Interrupt";
            bool edge = path == "Edge", rest = path == "Rest", pulse = path == "Pulse";
            bool aligned = path == "Aligned", diagonal = path == "DiagonalTap", launch = path == "Launch";
            bool combined = aligned || diagonal || launch;
            bool taps = diagonal || pulse || path == "Taps", brake = path == "Brake", orbit = path == "Orbit";
            bool restart = path == "Restart" || interrupt || taps;
            string label = study ? $"{path}-{mode}-{hz}" : path;
            bool record = !study || (hz == 30 && (combined || edge || rest || pulse || orbit || half || mode == 0 || mode == 120 ||
                mode == (interrupt ? 160 : 80)));
            var actors = new Animator[3];
            var players = new ClipPlayback[3];
            var files = new BinaryWriter[3];
            var mask = HumanoidMaskPreview.Create();
            using var log = Table(label, "frame,angle,phase,F,B,L,R,weight,action,id,markers,leftX,leftY,leftZ,rightX,rightY,rightZ,legError,stage,idle,backWeight,stepM,stepDegrees");
            try
            {
                Assert.That(mask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.Head), Is.False);
                var light = LoadMotion(PreviewPropBuilder.DefaultAttack);
                var release = LoadMotion(PreviewPropBuilder.Release);
                actors[0] = NewActor();
                var (clips, cycles) = Measure(actors[0], false);
                for (int j = 0; j < 3; j++)
                {
                    if (j != 0) actors[j] = NewActor();
                    var grip = PreviewPropBuilder.MountRelease(actors[j], release);
                    players[j] = new ClipPlayback(actors[j]);
                    if (log == null || !record || (study && j != 2)) continue;
                    files[j] = new BinaryWriter(File.Create(Path.Combine(Capture, (study ? label : path + j) + ".bin")));
                    if (path == "Circle" && j == 0)
                    {
                        WriteRegions(actors[j], Capture);
                        var mesh = grip.Visual.GetComponentInChildren<MeshFilter>().sharedMesh;
                        File.WriteAllLines(Path.Combine(Capture, "uv.csv"),
                            Array.ConvertAll(mesh.uv, v => FormattableString.Invariant($"{v.x:R},{v.y:R}")));
                    }
                }

                var banks = new ResidentGait[3];
                if (combined || rest || (edge && mode != 0))
                    foreach (int j in new[] { 0, 2 }) banks[j] = new ResidentGait(players[j], clips, cycles);
                Quaternion restingSpine = default;
                float breathing = 0;
                var lower = new[] { HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg,
                    HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot };
                var clock = new ActionClock();
                var cursor = new ActionMarkerCursor(new[] { (.2, "early"), (.8, "late") });
                long session = 0;
                var action = light;
                var mixed = players[2];
                players[1].Play(light);
                int hits = 0, full = 0;
                double delta = 1d / hz;
                int ratio = hz / 30;
                var previousRotations = new Quaternion[lower.Length];
                Vector3 previousLeft = default, previousRight = default;
                float from = 0, target = 0;
                int changedAt = 0;
                double stride = 0;
                float previousSpeed = 0;
                for (int i = 0; i < 96 * ratio; i++)
                {
                    int frame = i / ratio;
                    bool back = taps ? (frame >= 2 && frame < 3) || (frame >= 11 && frame < 13) ||
                        (frame >= 21 && frame < 24) || (frame >= 34 && frame < 50) || (frame >= 66 && frame < 83)
                        : interrupt ? (frame >= 4 && frame < 7) || (frame >= 22 && frame < 25) ||
                        (frame >= 37 && frame < 62) : frame >= 26 && frame < 62;
                    double angle = orbit ? 360d * frame / 95 : brake ? (frame < 46 ? 45 : 225) : half ? 45 * (frame / 12) : (study || path == "Reverse")
                        ? (back ? 180 : 0) : 360d * frame / 95;
                    double phase = i / (24d * ratio) * (half ? .5 : 1);
                    if (edge || aligned)
                    {
                        angle = (359 + i * 360d / (96 * ratio)) % 360;
                        phase *= .5;
                    }
                    if (diagonal) angle = back ? 225 : 45;
                    int ramp = diagonal ? (mode == 0 ? 0 : mode == 1 ? 80 : 120) : pulse ? (mode == 0 || (mode == 2 && target == 1) ? 80 : 120) : mode;
                    float Blend(int tick) => ramp <= 0 ? target :
                        Mathf.Lerp(from, target, (tick - changedAt) * 1000f / (hz * ramp));
                    float requested = brake ? BrakeInput(frame) : back ? 1 : 0;
                    if (requested != target)
                    {
                        from = Blend(i);
                        changedAt = i;
                        target = requested;
                    }
                    if (pulse && mode == 2) ramp = target == 1 ? 80 : 120;
                    float speed = Blend(i);
                    if (rest)
                    {
                        angle = 45;
                        double tick = i / (double)ratio;
                        speed = Mathf.Clamp01((float)Math.Max((12 - tick) / 4, (tick - 76) / (mode == 2 ? 8 : 4)));
                        if (i > 0) stride += (previousSpeed + speed) * .5 * delta / .8;
                        previousSpeed = speed;
                        phase = stride;
                    }
                    if (launch)
                    {
                        angle = 45;
                        // Three starts at left strike, right strike and transfer. Each trial starts from rest.
                        double tick = i / (double)ratio % 32;
                        double duration = mode * 4;
                        double elapsed = Math.Max(0, tick - 4);
                        double origin = frame < 32 ? 0 : frame < 64 ? .5 : .25;
                        speed = tick < 4 ? 0 : duration == 0 ? 1 : Mathf.Clamp01((float)(elapsed / duration));
                        phase = origin + (elapsed < duration ? elapsed * elapsed / (2 * duration) : elapsed - duration / 2) / 24;
                    }
                    if (brake)
                    {
                        // Integrate linear ramps exactly, including a ramp ending between ticks.
                        double tail = mode == 0 ? 0 : Math.Max(0, Math.Min(delta, (i - changedAt) * delta - mode / 1000d));
                        stride += ((previousSpeed + speed) * .5 * (delta - tail) + speed * tail) / .8;
                        if (mode == 0) stride += (previousSpeed - speed) * .5 * delta / .8;
                        previousSpeed = speed;
                        phase = stride;
                    }
                    float idle = 0, weight = 0;
                    foreach (int j in new[] { 0, 2 })
                    {
                        var p = players[j];
                        if (combined)
                        {
                            float magnitude = aligned ? .5f : launch ? speed : 1;
                            banks[j].Sample(angle, magnitude, phase, i * delta, aligned && mode == 1,
                                aligned && mode == 0, diagonal ? speed : -1);
                            idle = p.GetInputWeight(0);
                            weight = p.GetInputWeight(7);
                            Assert.That(idle, Is.EqualTo(1 - magnitude).Within(.00001));
                            if (diagonal) Assert.That(weight, Is.EqualTo(speed).Within(.00001));
                        }
                        else if (banks[j] != null)
                        {
                            double seconds = rest && mode == 0 ? phase * clips[0].length : i * delta;
                            banks[j].Sample(angle, edge ? .5f : speed, phase, seconds, edge && mode == 1);
                            idle = p.GetInputWeight(0);
                            Assert.That(idle, Is.EqualTo(edge ? .5f : 1 - speed).Within(.00001));
                        }
                        else if (edge) idle = SampleHalf(p, clips, cycles, angle, 1, phase);
                        else if (brake)
                        {
                            var h = Heading(angle);
                            Drive(p, clips, cycles, h * (speed / (Mathf.Abs(h.x) + Mathf.Abs(h.y))), phase);
                            idle = p.GetInputWeight(0);
                            Assert.That(idle, Is.EqualTo(1 - speed).Within(.00001));
                            if (frame == 45 || frame == 95) Assert.That(idle, Is.EqualTo(1));
                        }
                        else if (orbit && mode != 0) SampleOctants(p, clips, cycles, angle, phase, mode == 1);
                        else if (half) idle = SampleHalf(p, clips, cycles, angle, mode, phase);
                        else if (pulse || mode > 0)
                        {
                            p.SetSpeedBlend(clips[1], clips[2], 0, 1, Blend(i));
                            p.SampleSpeedBlendPhase(cycles[1], cycles[2], phase);
                            weight = p.GetInputWeight(1);
                            Assert.That(weight, Is.InRange(0f, 1f));
                            Assert.That(weight + p.GetInputWeight(0), Is.EqualTo(1).Within(.00001));
                        }
                        else
                        {
                            Drive(p, clips, cycles, Heading(angle), phase);
                            weight = p.GetInputWeight(2);
                            idle = p.GetInputWeight(0);
                        }
                    }
                    if (rest && frame >= 13 && frame < 76)
                    {
                        var spine = actors[0].GetBoneTransform(HumanBodyBones.Spine).localRotation;
                        if (i == 13 * ratio) restingSpine = spine;
                        breathing = Mathf.Max(breathing, Quaternion.Angle(restingSpine, spine));
                        Assert.That(phase, Is.EqualTo(10d / 24).Within(.00001));
                    }
                    bool start = restart ? i == 3 * ratio || i == 12 * ratio || i == 24 * ratio || i == 38 * ratio : i == 9 * ratio;
                    string stage = "base";
                    if (start)
                    {
                        var old = clock.Current;
                        long previous = session;
                        action = restart && i == 38 * ratio ? release : light;
                        if (old.Status == ActionClock.State.Running)
                        {
                            clock.Replace(old.Id, action.length, out var cancelled);
                            Assert.That(cancelled.Status, Is.EqualTo(ActionClock.State.Cancelled));
                            Assert.That(cursor.Cancel(previous));
                        }
                        else clock.Start(action.length);
                        session = cursor.Restart();
                        if (old.Id != 0)
                        {
                            Assert.That(clock.TryAdvance(old.Id, delta, out _), Is.False);
                            Assert.That(cursor.Advance(previous, 1).Length, Is.Zero);
                        }
                        players[1].Play(action);
                        mixed.PlayMasked(action, mask, 1, .15f, 0);
                    }
                    if (restart && i == 5 * ratio)
                    {
                        Assert.That(mixed.LayerWeight, Is.InRange(.01f, .99f));
                        Assert.That(clock.TryCancel(clock.Current.Id, out _));
                        Assert.That(cursor.Cancel(session));
                        Assert.That(cursor.Advance(session, 1).Length, Is.Zero);
                        mixed.ReleaseMasked(.15f);
                    }
                    if (clock.Current.Status == ActionClock.State.Running)
                    {
                        Assert.That(clock.TryAdvance(clock.Current.Id, start ? 0 : delta, out var sample));
                        float time = (float)sample.ElapsedSeconds;
                        players[1].Seek(time);
                        mixed.SampleMasked(time, start ? 0 : delta);
                        hits += cursor.Advance(session, sample.Progress).Length;
                        Assert.That(cursor.Advance(session, sample.Progress).Length, Is.Zero);
                        stage = start ? "start" : "playing";
                        if (sample.Status == ActionClock.State.Completed) mixed.ReleaseMasked(.2f);
                    }
                    else
                    {
                        if (mixed.LayerWeight > 0) stage = "fade";
                        mixed.AdvanceLayer(delta);
                    }

                    float Angle(HumanBodyBones bone, int row) => Quaternion.Angle(
                        actors[row].GetBoneTransform(bone).localRotation, actors[2].GetBoneTransform(bone).localRotation);
                    float error = lower.Max(b => Angle(b, 0));
                    Assert.That(error, Is.LessThan(.1f), $"frame {i}");
                    Assert.That(mixed.TimeSeconds, Is.EqualTo(players[0].TimeSeconds).Within(.0001f));
                    if (mixed.LayerWeight == 1 && clock.Current.ElapsedSeconds > .2)
                    {
                        full++;
                        Assert.That(Angle(HumanBodyBones.RightUpperArm, 1), Is.LessThan(.1f));
                    }
                    if (i == 96 * ratio - 1) Assert.That(Angle(HumanBodyBones.RightUpperArm, 0), Is.LessThan(.1f));
                    var l = Foot(actors[2], true);
                    var r = Foot(actors[2], false);
                    if (restart)
                        Assert.That(action, Is.EqualTo(clock.Current.Id == 4 ? release : light));
                    string key = action == light ? "K125" : "K103";
                    float step = i == 0 ? 0 : Mathf.Max(Vector3.Distance(l, previousLeft), Vector3.Distance(r, previousRight));
                    previousLeft = l;
                    previousRight = r;
                    float turn = 0;
                    for (int k = 0; k < lower.Length; k++)
                    {
                        var rot = actors[2].GetBoneTransform(lower[k]).localRotation;
                        if (i > 0) turn = Mathf.Max(turn, Quaternion.Angle(rot, previousRotations[k]));
                        previousRotations[k] = rot;
                    }
                    string channels = mixed.InputCount == 5
                        ? FormattableString.Invariant($"{mixed.GetInputWeight(1)},{mixed.GetInputWeight(2)},{mixed.GetInputWeight(3)},{mixed.GetInputWeight(4)}")
                        : ",,,";
                    log?.WriteLine(FormattableString.Invariant($"{i},{angle},{phase % 1},{channels},{mixed.LayerWeight},{key},{clock.Current.Id},{hits},{l.x},{l.y},{l.z},{r.x},{r.y},{r.z},{error},{stage},{idle},{weight},{step},{turn}"));
                    for (int j = 0; j < 3; j++)
                        if (files[j] != null && !RecoveryOnly) CaptureGeometry(actors[j].transform, 72 + i, files[j]);
                }
                if (rest)
                {
                    Debug.Log($"MOVE {label} idle spine range={breathing}");
                    if (mode == 0) Assert.That(breathing, Is.LessThan(.1f));
                    else Assert.That(breathing, Is.GreaterThan(.1f));
                }
                Assert.That(full, Is.GreaterThan(20));
                Assert.That(hits, Is.EqualTo(restart ? 4 : 2));
                Assert.That(mixed.LayerWeight, Is.Zero);
                Debug.Log($"MOVE {label} full={full} markers={hits} finalWeight={mixed.LayerWeight}");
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
    }
}
#endif

#if UNITY_EDITOR && KV_HUMANOID_PREVIEW && KV_KNIGHT_PREVIEW && KV_MOVE_PREVIEW
using System;
using System.IO;
using System.Linq;
using Arpg.Gameplay.Action;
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
            var actor = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Local + "Armature.fbx"))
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
                        if (files[j] != null) CaptureGeometry(actors[j].transform, 72 + i, files[j]);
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

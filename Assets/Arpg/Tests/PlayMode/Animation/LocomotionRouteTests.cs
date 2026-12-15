#if UNITY_EDITOR && KV_GASP_PREVIEW && KV_MOVE_PREVIEW && KV_KNIGHT_PREVIEW && KV_HUMANOID_PREVIEW && KV_LOCOMOTION_PREVIEW
using System;
using System.Globalization;
using System.IO;
using System.Linq;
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
        private const string RouteFolder = "Assets/KvLocalHumanoid/LocomotionRoute/";
        private static readonly HumanBodyBones[] RouteLegs =
        {
            HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot,
            HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot
        };

        // Only the Starter idle and jump are Humanoid inputs. Convert their poses for the
        // same disposable Generic actor used by the baked GASP transform clips.
        private static AnimationClip SampleStarterClip(Animator source, AnimationClip clip)
        {
            Assert.That(clip.humanMotion && source.isHuman, Is.True);
            var bones = source.transform.Find("Skeleton").GetComponentsInChildren<Transform>();
            var paths = bones.Select(bone => AnimationUtility.CalculateTransformPath(bone, source.transform)).ToArray();
            string[] properties = { "m_LocalPosition.x", "m_LocalPosition.y", "m_LocalPosition.z",
                "m_LocalRotation.x", "m_LocalRotation.y", "m_LocalRotation.z", "m_LocalRotation.w" };
            var curves = Enumerable.Range(0, bones.Length * properties.Length).Select(_ => new AnimationCurve()).ToArray();
            var graph = PlayableGraph.Create("Starter pose capture");
            var output = AnimationPlayableOutput.Create(graph, "Starter", source);
            try
            {
                graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                var playable = AnimationClipPlayable.Create(graph, clip);
                playable.SetSpeed(0);
                output.SetSourcePlayable(playable);
                graph.Play();
                for (int frame = 0; frame <= Mathf.CeilToInt(clip.length * 30); frame++)
                {
                    float time = Mathf.Min(frame / 30f, clip.length);
                    playable.SetTime(time);
                    graph.Evaluate(0);
                    for (int index = 0; index < bones.Length; index++)
                    {
                        var position = bones[index].localPosition;
                        var rotation = bones[index].localRotation;
                        for (int axis = 0; axis < 3; axis++)
                            curves[index * 7 + axis].AddKey(time, position[axis]);
                        for (int axis = 0; axis < 4; axis++)
                            curves[index * 7 + 3 + axis].AddKey(time, rotation[axis]);
                    }
                }
            }
            finally
            {
                output.SetTarget(null);
                graph.Destroy();
            }

            var result = new AnimationClip { name = clip.name + "_Starter", frameRate = 30f };
            var bindings = curves.Select((_, index) =>
                EditorCurveBinding.FloatCurve(paths[index / 7], typeof(Transform), properties[index % 7])).ToArray();
            AnimationUtility.SetEditorCurves(result, bindings, curves);
            result.EnsureQuaternionContinuity();
            return result;
        }

        private static (float Time, Quaternion Rotation)[] ReadRouteYaw(string key) =>
            File.ReadLines(RouteFolder + key + ".csv").Skip(1).Select(line =>
            {
                var values = line.Split(',').Select(value => float.Parse(value, CultureInfo.InvariantCulture)).ToArray();
                return (values[0], new Quaternion(values[4], values[5], values[6], values[7]));
            }).ToArray();

        private static Quaternion SampleRouteYaw((float Time, Quaternion Rotation)[] samples, float time)
        {
            int next = Array.FindIndex(samples, sample => sample.Time >= time);
            if (next < 0) return samples[^1].Rotation;
            if (next == 0) return samples[0].Rotation;
            var from = samples[next - 1];
            var to = samples[next];
            return Quaternion.Slerp(from.Rotation, to.Rotation, Mathf.InverseLerp(from.Time, to.Time, time));
        }

        [TestCase("L", "Lfoot", 180)]
        [TestCase("R", "Rfoot", 180)]
        [TestCase("L", "Rfoot", 90)]
        [TestCase("R", "Lfoot", 90)]
        [TestCase("L", "Rfoot", 180)]
        [TestCase("R", "Lfoot", 180)]
        public void Gasp_TurnRestartAndJumpRoute(string direction, string foot, int restartAngle)
        {
            var actor = ResearchActor();
            var sampler = ResearchActor();
            var source = ResearchActor();
            var sample = sampler.gameObject;
            var mask = new AvatarMask();
            AnimationClip idle = null, jump = null, attack = null;
            try
            {
                var legs = RouteLegs.Select(actor.GetBoneTransform).ToArray();
                var reference = RouteLegs.Select(sampler.GetBoneTransform).ToArray();
                var hand = actor.GetBoneTransform(HumanBodyBones.RightHand);
                var spine = actor.GetBoneTransform(HumanBodyBones.Spine);
                var referenceSpine = sampler.GetBoneTransform(HumanBodyBones.Spine);
                var floor = actor.transform.position;
                idle = SampleStarterClip(source, LoadMotion("core_main_idle_01"));
                jump = SampleStarterClip(source, LoadMotion("core_main_jump_01"));
                attack = RigLayerSampler.UpperBody(source, LoadMotion(PreviewPropBuilder.DefaultAttack), mask);
                var prop = PreviewPropBuilder.MountRelease(actor, LoadMotion(PreviewPropBuilder.Release));
                Vector3 socket = hand.InverseTransformPoint(prop.Visual.position);
                Object.DestroyImmediate(sampler);
                actor.avatar = null;
                actor.Rebind();
                using var playback = new ClipPlayback(actor);
                string output = Environment.GetEnvironmentVariable("KV_ROUTE_CAPTURE");
                bool previewRoute = (direction, foot, restartAngle) is
                    ("L", "Lfoot", 180) or ("R", "Rfoot", 180) or ("R", "Lfoot", 90);
                bool capture = !string.IsNullOrEmpty(output) && previewRoute;
                string id = $"{direction}-{foot}-{restartAngle}";
                using var geometry = capture ? new BinaryWriter(File.Create(Path.Combine(output, id + ".bin"))) : null;
                using var timeline = capture ? File.CreateText(Path.Combine(output, id + ".csv")) : null;
                timeline?.WriteLine("frame,segment,yaw");
                int captured = 0, matches = 0;
                float totalZeroError = 0, totalMatchedError = 0;

                Quaternion[] Pose() => legs.Select(bone => bone.localRotation).ToArray();
                float MaxError(Quaternion[] pose, Transform[] other) =>
                    other.Select((bone, index) => Quaternion.Angle(pose[index], bone.localRotation)).Max();
                float Score(AnimationClip clip, float time, Quaternion[] previous)
                {
                    clip.SampleAnimation(sample, time);
                    return reference.Select((bone, i) => Mathf.Pow(Quaternion.Angle(previous[i], bone.localRotation), 2)).Sum();
                }

                AnimationClip Extra(string key)
                {
                    var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(RouteFolder + key + ".anim");
                    Assert.That(clip && !clip.humanMotion && clip.length > .15f, key);
                    return clip;
                }

                void Segment(string label, AnimationClip clip, float duration = 0, string turn = null, bool strike = false)
                {
                    bool loop = duration > 0;
                    float entry = 0, baseline = 0, optimized = 0, peak = 0, armChange = 0;
                    var previous = Pose();
                    if (playback.HasClip && loop && clip != idle)
                    {
                        baseline = Score(clip, 0, previous);
                        entry = RigLayerSampler.MatchEntry(sample, reference, previous, clip);
                        optimized = Score(clip, entry, previous);
                        Assert.That(optimized, Is.LessThanOrEqualTo(baseline + .05f), label);
                        if (optimized + 1 < baseline) matches++;
                        totalZeroError += baseline;
                        totalMatchedError += optimized;
                    }
                    bool fade = playback.HasClip;
                    playback.PlayFromCurrentPose(clip, fade ? .15f : 0);
                    playback.Seek(entry);
                    if (fade) Assert.That(MaxError(previous, legs), Is.LessThan(.1f), label);
                    var facing = actor.transform.rotation;
                    var yaw = turn == null ? null : ReadRouteYaw(turn);
                    var time = entry;
                    int frameCount = Mathf.CeilToInt((loop ? duration : clip.length) * 60);
                    for (int frame = 1; frame <= frameCount; frame++)
                    {
                        var before = Pose();
                        time = loop ? Mathf.Repeat(entry + frame / 60f, clip.length) : Mathf.Min(frame / 60f, clip.length);
                        if (yaw != null) actor.transform.rotation = facing * SampleRouteYaw(yaw, time);
                        playback.Seek(time);
                        playback.AdvancePoseFade(1d / 60);
                        if (strike)
                        {
                            if (frame == 10) playback.PlayMasked(attack, mask, 1, .1f, 0);
                            if (frame >= 10 && frame < 100)
                            {
                                playback.SampleMasked((frame - 10) / 60f, 1d / 60);
                            }
                            if (frame == 100) playback.ReleaseMasked(.15f);
                            if (frame >= 100) playback.AdvanceLayer(1d / 60);
                            if (frame >= 10)
                            {
                                clip.SampleAnimation(sample, time);
                                Assert.That(MaxError(Pose(), reference), Is.LessThan(.1f), label);
                                armChange = Mathf.Max(armChange, Quaternion.Angle(referenceSpine.localRotation, spine.localRotation));
                                Assert.That(Vector3.Distance(hand.TransformPoint(socket), prop.Visual.position), Is.LessThan(.0001f));
                            }
                        }
                        peak = Mathf.Max(peak, MaxError(before, legs));
                        if (geometry != null && frame % 2 == 0)
                        {
                            timeline.WriteLine(FormattableString.Invariant($"{captured},{label},{actor.transform.eulerAngles.y:R}"));
                            CaptureGeometry(actor.transform, 72 + captured++, geometry,
                                Matrix4x4.Translate(-actor.transform.position));
                        }
                    }
                    clip.SampleAnimation(sample, time);
                    Assert.That(MaxError(Pose(), reference), Is.LessThan(.1f), label);
                    Assert.That(peak, Is.LessThan(90), label);
                    if (strike)
                    {
                        Assert.That(armChange, Is.GreaterThan(5));
                        Assert.That(playback.LayerWeight, Is.Zero);
                    }
                    float turned = Vector3.SignedAngle(facing * Vector3.forward, actor.transform.forward, Vector3.up);
                    if (turn != null && (turn.Contains("_090_") || turn.Contains("_180_")))
                    {
                        int expected = turn.Contains("_090_") ? 90 : 180;
                        Assert.That(Mathf.Abs(turned), Is.InRange(expected - 40f, Mathf.Min(180, expected + 40f)), turn);
                    }
                    Debug.Log(FormattableString.Invariant($"LOCO segment {id},{label},{clip.name},{entry:F3},{baseline:F2},{optimized:F2},{peak:F3},{turned:F2}"));
                }

                var run = ResearchClip("Loop_F");
                var reverse = ResearchClip("Loop_B");
                var reface = $"Reface_{direction}_090_{foot}";
                var movingTurn = $"Turn_{direction}_090_{foot}";
                var restart = $"Reface_{direction}_{restartAngle:D3}_{foot}";
                Segment("Idle", idle, .65f);
                Segment("Turn Start 90", Extra(reface), turn: reface);
                Segment("Run", run, 1f);
                Segment("Moving Turn 90", Extra(movingTurn), turn: movingTurn);
                Segment("Arc", Extra($"Arc_{direction}"), turn: $"Arc_{direction}");
                Segment("Pivot", ResearchClip("Pivot_F_B_" + foot));
                Segment("Backward Run", reverse, .8f);
                Segment("Pivot to Forward", ResearchClip("Pivot_B_F_" + foot));
                Segment("Run", run, .85f);
                Segment("Stop", ResearchClip("Stop_F_" + foot));
                Segment("Idle", idle, .35f);
                Segment($"Restart {restartAngle}", Extra(restart), turn: restart);
                Segment("Attack", run, 2.05f, strike: true);
                Segment("Run", run, .8f);
                Segment("Jump", jump);
                Segment("Run", run, .8f);
                Assert.That(matches, Is.GreaterThan(0));
                Assert.That(totalMatchedError, Is.LessThan(totalZeroError));
                Assert.That(actor.transform.position, Is.EqualTo(floor));
                Debug.Log(FormattableString.Invariant($"LOCO total {id},{matches},{totalZeroError:F2},{totalMatchedError:F2}"));
            }
            finally
            {
                if (idle) Object.DestroyImmediate(idle);
                if (jump) Object.DestroyImmediate(jump);
                if (attack) Object.DestroyImmediate(attack);
                Object.DestroyImmediate(mask);
                Object.DestroyImmediate(actor.gameObject);
                Object.DestroyImmediate(sample);
                Object.DestroyImmediate(source.gameObject);
            }
        }
    }
}
#endif

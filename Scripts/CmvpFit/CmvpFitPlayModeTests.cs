#if UNITY_EDITOR
using System;
using System.Collections;
using Arpg.Integration.ActionAnimation;
using Arpg.Presentation.Animation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Arpg.Tests.Animation
{
    public sealed class CmvpFitPlayModeTests
    {
        private static long Start(CharacterActionPlayer player, CmvpFitPlan plan, double? overrideSeconds = null)
        {
            if (overrideSeconds.HasValue && overrideSeconds.Value != plan.Duration)
                throw new ArgumentException("Conflicting time authority.");
            return player.StartClip(plan.Clip, plan.Duration, plan.From, plan.To, plan.CopyRates(),
                Array.Empty<(double, string)>());
        }

        [UnityTest]
        public IEnumerator CompareTwoMigratedActionsAgainstOriginalPlayback()
        {
            const string folder = "Assets/Arpg/Content/Characters/RobotExpressive/";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "PF_RobotExpressive.prefab");
            var source = ScriptableObject.CreateInstance<CmvpClipSource>();
            source.StableId = "test.shared";
            var a = ScriptableObject.CreateInstance<CmvpActionDraft>();
            var b = ScriptableObject.CreateInstance<CmvpActionDraft>();
            a.StableId = "test.punch";
            b.StableId = "test.jab";
            var original = Object.Instantiate(prefab);
            var candidate = Object.Instantiate(prefab);
            int graphs = UnityEditor.Playables.Utility.GetAllGraphs().Length;
            try
            {
                var first = AssetDatabase.LoadAssetAtPath<ActionClipDefinition>(folder + "SO_Punch.asset");
                var second = AssetDatabase.LoadAssetAtPath<ActionClipDefinition>(folder + "SO_QuickJab.asset");
                source.Clip = first.Clip;
                a.ImportTiming(first, source);
                b.ImportTiming(second, source);
                var plans = CmvpActionDraft.CompilePair(a, b);
                foreach (var model in new[] { original, candidate })
                    model.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var left = original.GetComponent<CharacterActionPlayer>();
                var right = candidate.GetComponent<CharacterActionPlayer>();
                var controls = original.GetComponentsInChildren<Transform>(true);
                var targets = candidate.GetComponentsInChildren<Transform>(true);
                Assert.That(controls.Length, Is.EqualTo(targets.Length));
                int arm = Array.FindIndex(controls, t => t.name == "UpperArm.R");
                Assert.That(arm, Is.Positive);
                using var csv = System.IO.File.CreateText(Environment.GetEnvironmentVariable("CMVP_RANGE_TRACE"));
                csv.WriteLine("action,step,duration_s,elapsed_s,old_source_s,new_source_s,arm_motion_deg,max_angle_deg,max_position_m");
                void Compare(string name, ActionClipDefinition old, CmvpFitPlan plan)
                {
                    var map = old.CreatePreviewMap();
                    long x = left.StartAction(old);
                    long y = Start(right, plan);
                    var origin = controls[arm].localRotation;
                    float peak = 0;
                    for (int step = 1; step <= 64; step++)
                    {
                        Assert.That(left.Advance(x, old.Duration / 64d), Is.True);
                        Assert.That(right.Advance(y, plan.Duration / 64), Is.True);
                        double elapsed = right.GetComponent<ActionKineVanceBinding>().Current.ElapsedSeconds;
                        Assert.That(elapsed, Is.EqualTo(step * old.Duration / 64d).Within(1e-7));
                        double prior = map.SampleSeconds(step / 64d);
                        double after = plan.Sample(elapsed);
                        Assert.That(after, Is.EqualTo(prior).Within(1e-7));
                        float angle = 0, distance = 0;
                        for (int i = 1; i < controls.Length; i++)
                        {
                            var l = controls[i];
                            var r = targets[i];
                            Assert.That(r.name, Is.EqualTo(l.name));
                            angle = Mathf.Max(angle, Quaternion.Angle(l.localRotation, r.localRotation));
                            distance = Mathf.Max(distance, Vector3.Distance(l.localPosition, r.localPosition));
                        }
                        float motion = Quaternion.Angle(origin, controls[arm].localRotation);
                        peak = Mathf.Max(peak, motion);
                        Assert.That(angle, Is.LessThan(.1f));
                        Assert.That(distance, Is.LessThan(.0001f));
                        csv.WriteLine(FormattableString.Invariant($"{name},{step},{plan.Duration:R},{elapsed:R},{prior:R},{after:R},{motion:R},{angle:R},{distance:R}"));
                    }
                    Assert.That(peak, Is.GreaterThan(1));
                    Assert.That(left.GetComponent<Animator>().hasBoundPlayables, Is.False);
                    Assert.That(right.GetComponent<Animator>().hasBoundPlayables, Is.False);
                }
                Compare("Punch", first, plans.First);
                Compare("QuickJab", second, plans.Second);
                yield return null;
                Assert.That(UnityEditor.Playables.Utility.GetAllGraphs().Length, Is.EqualTo(graphs));
            }
            finally
            {
                Object.Destroy(original);
                Object.Destroy(candidate);
                Object.Destroy(a);
                Object.Destroy(b);
                Object.Destroy(source);
            }
        }

        [UnityTest]
        public IEnumerator SingleClockDrivesTwoDurations()
        {
            int graphs = UnityEditor.Playables.Utility.GetAllGraphs().Length;
            var actor = new GameObject("Fit", typeof(Animator));
            var source = ScriptableObject.CreateInstance<CmvpClipSource>();
            var a = ScriptableObject.CreateInstance<CmvpActionDraft>();
            var b = ScriptableObject.CreateInstance<CmvpActionDraft>();
            try
            {
                source.Clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(
                    "Assets/Arpg/Sandbox/AnimationLab/ANIM_MarkerRise.anim");
                source.From = .25f;
                source.To = .75f;
                a.Source = b.Source = source;
                a.Duration = 2;
                a.Rates[0].Rate = b.Rates[0].Rate = 0;
                var marker = new GameObject("Marker").transform;
                marker.SetParent(actor.transform, false);
                var player = actor.AddComponent<CharacterActionPlayer>();
                var binding = actor.GetComponent<ActionKineVanceBinding>();
                var animator = actor.GetComponent<Animator>();
                Assert.Throws<ArgumentException>(() => Start(player, a.Compile(), 1));
                Assert.That(animator.hasBoundPlayables, Is.False);
                long previous = 0;
                foreach (var plan in new[] { a.Compile(), b.Compile() })
                {
                    long id = Start(player, plan);
                    Assert.That(id, Is.GreaterThan(previous));
                    if (previous != 0) Assert.That(player.Advance(previous, .1), Is.False);
                    for (int i = 1; i <= 16; i++)
                    {
                        Assert.That(player.Advance(id, plan.Duration / 16), Is.True);
                        double p = i / 16d;
                        Assert.That(binding.Current.ElapsedSeconds, Is.EqualTo(p * plan.Duration));
                        Assert.That(binding.Current.Progress, Is.EqualTo(p));
                        Assert.That(marker.localPosition.y, Is.EqualTo(.5 + p * p).Within(.001));
                    }
                    Assert.That(animator.hasBoundPlayables, Is.False);
                    previous = id;
                }
                yield return null;
                Assert.That(UnityEditor.Playables.Utility.GetAllGraphs().Length, Is.EqualTo(graphs));
            }
            finally
            {
                Object.Destroy(actor);
                Object.Destroy(a);
                Object.Destroy(b);
                Object.Destroy(source);
            }
        }
    }
}
#endif

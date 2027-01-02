#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using Arpg.Gameplay.Action;
using Arpg.Integration.ActionAnimation;
using Arpg.Presentation.Animation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Arpg.Tests.Animation
{
    public sealed class CmvpTimingPlayModeTests
    {
        private static CharacterActionPlayer Actor(string name)
        {
            var root = new GameObject(name, typeof(Animator));
            new GameObject("Marker").transform.SetParent(root.transform, false);
            return root.AddComponent<CharacterActionPlayer>();
        }

        [UnityTest]
        public IEnumerator SequentialPlaybackAndIndependentRestart()
        {
            var draft = AssetDatabase.LoadAssetAtPath<CmvpActionDraft>("Assets/CmvpAuthorProbe/Adjusted.asset");
            var plan = draft.Compile();
            Assert.That((plan.Duration, plan.From, plan.To), Is.EqualTo((2d, .375, .625)));
            Assert.That(plan.TrackSeconds, Is.EqualTo(.5));
            long Play(CharacterActionPlayer actor) => actor.StartClip(plan.Clip, plan.Duration, plan.From, plan.To,
                plan.CopyRates(), Array.Empty<(double, string)>());
            int graphs = UnityEditor.Playables.Utility.GetAllGraphs().Length;
            var a = Actor("Sequential");
            var b = Actor("Interruptible");
            try
            {
                var marker = a.transform.Find("Marker");
                var other = b.transform.Find("Marker");
                var binding = a.GetComponent<ActionKineVanceBinding>();
                var exits = new System.Collections.Generic.List<ActionClock.State>();
                b.Finished += state => exits.Add(state.Status);
                using (var data = new SerializedObject(b))
                {
                    data.FindProperty("_walk").objectReferenceValue = plan.Clip;
                    data.FindProperty("_run").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AnimationClip>(
                        "Assets/Arpg/Sandbox/AnimationLab/ANIM_MarkerDrop.anim");
                    data.ApplyModifiedPropertiesWithoutUndo();
                }
                Assert.That(b.SampleLocomotion(1, 0), Is.True);
                Assert.That(other.localPosition.y, Is.EqualTo(4).Within(.001));
                long first = Play(a), old = Play(b);
                using var output = File.CreateText(Environment.GetEnvironmentVariable("CMVP_SEQUENCE"));
                output.WriteLine("step,elapsed_s,source_s,height");
                for (int i = 0; i <= 64; i++)
                {
                    if (i > 0) Assert.That(a.Advance(first, 1d / 32), Is.True);
                    if (i == 16)
                    {
                        Assert.That(b.Advance(old, 1), Is.True);
                        Assert.That(other.localPosition.y, Is.EqualTo(.875).Within(.001));
                        Assert.That(b.Cancel(old), Is.True);
                        Assert.That(other.localPosition.y, Is.EqualTo(4).Within(.001));
                        long current = Play(b);
                        Assert.That(current, Is.GreaterThan(old));
                        Assert.That(b.Advance(old, .5), Is.False);
                        Assert.That(b.Cancel(old), Is.False);
                        Assert.That(b.Advance(current, .5), Is.True);
                        Assert.That(other.localPosition.y, Is.EqualTo(.78125).Within(.001));
                        Assert.That(b.Advance(current, 1.5), Is.True);
                        Assert.That(other.localPosition.y, Is.EqualTo(4).Within(.001));
                    }
                    double time = binding.Current.ElapsedSeconds;
                    Assert.That(time, Is.EqualTo(i / 32d));
                    float y = marker.localPosition.y;
                    Assert.That(y, Is.EqualTo(.75 + .5 * (i / 64d) * (i / 64d)).Within(.001));
                    output.WriteLine(FormattableString.Invariant($"{i},{time:R},{plan.Sample(time):R},{y:R}"));
                }
                CollectionAssert.AreEqual(new[] { ActionClock.State.Cancelled, ActionClock.State.Completed }, exits);
                Assert.That(binding.Current.Status, Is.EqualTo(ActionClock.State.Completed));
                Assert.That(a.GetComponent<Animator>().hasBoundPlayables, Is.False);
                b.gameObject.SetActive(false);
                Assert.That(b.GetComponent<Animator>().hasBoundPlayables, Is.False);
                yield return null;
                Assert.That(UnityEditor.Playables.Utility.GetAllGraphs().Length, Is.EqualTo(graphs));
            }
            finally
            {
                Object.Destroy(a.gameObject);
                Object.Destroy(b.gameObject);
            }
        }
    }
}
#endif

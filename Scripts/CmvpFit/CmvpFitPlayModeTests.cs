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

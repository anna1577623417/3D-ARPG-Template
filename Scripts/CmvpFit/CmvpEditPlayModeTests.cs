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
    public sealed class CmvpEditPlayModeTests
    {
        [UnityTest]
        public IEnumerator ReloadEditedClipThroughCharacterPlayer()
        {
            const string root = "Assets/CmvpAuthorProbe/";
            var draft = AssetDatabase.LoadAssetAtPath<CmvpActionDraft>(root + "Adjusted.asset");
            var sibling = AssetDatabase.LoadAssetAtPath<CmvpActionDraft>(root + "Full.asset");
            var pair = CmvpActionDraft.CompilePair(draft, sibling);
            var plan = pair.First;
            Assert.That(draft.StableId, Is.EqualTo("adjusted"));
            Assert.That(plan.Duration, Is.EqualTo(1));
            Assert.That(plan.TrackSeconds, Is.EqualTo(.25));
            Assert.That(pair.Second.Duration, Is.EqualTo(2));
            Assert.That(pair.Second.TrackSeconds, Is.EqualTo(.5));
            Assert.That(pair.Second.Sample(1), Is.EqualTo(.5).Within(1e-7));
            Assert.That(plan.Clip, Is.SameAs(pair.Second.Clip));
            int initial = UnityEditor.Playables.Utility.GetAllGraphs().Length;
            var actor = new GameObject("Runtime", typeof(Animator));
            try
            {
                var marker = new GameObject("Marker").transform;
                marker.SetParent(actor.transform, false);
                var player = actor.AddComponent<CharacterActionPlayer>();
                var binding = actor.GetComponent<ActionKineVanceBinding>();
                int finishes = 0;
                player.Finished += result => finishes++;
                long id = player.StartClip(plan.Clip, plan.Duration, plan.From, plan.To,
                    plan.CopyRates(), Array.Empty<(double, string)>());
                using var log = File.CreateText(Environment.GetEnvironmentVariable("CMVP_REPLAY"));
                log.WriteLine("step,elapsed_s,source_s,height");
                for (int i = 0; i <= 64; i++)
                {
                    if (i > 0) Assert.That(player.Advance(id, 1d / 64), Is.True);
                    var clock = binding.Current;
                    Assert.That(clock.Id, Is.EqualTo(id));
                    Assert.That(clock.ElapsedSeconds, Is.EqualTo(i / 64d));
                    double time = clock.ElapsedSeconds;
                    double sample = plan.Sample(time);
                    float y = marker.localPosition.y;
                    Assert.That(y, Is.EqualTo(.5 + time * time).Within(.001));
                    log.WriteLine(FormattableString.Invariant($"{i},{time:R},{sample:R},{y:R}"));
                }
                Assert.That(finishes, Is.EqualTo(1));
                Assert.That(binding.Current.Status, Is.EqualTo(ActionClock.State.Completed));
                Assert.That(player.Advance(id, .1), Is.False);
                Assert.That(actor.GetComponent<Animator>().hasBoundPlayables, Is.False);
                yield return null;
                Assert.That(UnityEditor.Playables.Utility.GetAllGraphs().Length, Is.EqualTo(initial));
            }
            finally { Object.Destroy(actor); }
        }
    }
}
#endif

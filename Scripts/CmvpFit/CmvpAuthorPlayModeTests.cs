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
    public sealed class CmvpAuthorPlayModeTests
    {
        private const string Folder = "Assets/CmvpAuthorProbe";

        private static CharacterActionPlayer Actor(string name)
        {
            var actor = new GameObject(name, typeof(Animator));
            new GameObject("Marker").transform.SetParent(actor.transform, false);
            return actor.AddComponent<CharacterActionPlayer>();
        }

        private static long Play(CharacterActionPlayer player, CmvpFitPlan plan) =>
            player.StartClip(plan.Clip, plan.Duration, plan.From, plan.To,
                plan.CopyRates(), Array.Empty<(double, string)>());

        [UnityTest]
        public IEnumerator ReloadShareEditRejectAndRestart()
        {
            Assert.That(Environment.GetEnvironmentVariable("CMVP_AUTHOR_EXPORT"), Is.EqualTo("1"));
            var full = AssetDatabase.LoadAssetAtPath<CmvpActionDraft>(Folder + "/Full.asset");
            var tail = AssetDatabase.LoadAssetAtPath<CmvpActionDraft>(Folder + "/Tail.asset");
            Assert.That(full.StableId, Is.EqualTo("Full"));
            Assert.That(tail.StableId, Is.EqualTo("Tail"));
            Assert.That(full.Source.StableId, Is.EqualTo("source.rise"));
            var pair = CmvpActionDraft.CompilePair(full, tail);
            var old = pair.First;
            var draft = Object.Instantiate(full);
            var a = Actor("A");
            var b = Actor("B");
            int graphs = UnityEditor.Playables.Utility.GetAllGraphs().Length;
            try
            {
                using var log = File.CreateText(Environment.GetEnvironmentVariable("CMVP_AUTHOR_TRACE"));
                log.WriteLine("actor,stage,id,duration_s,elapsed_s,source_s,height");
                void Check(CharacterActionPlayer player, string stage, long id, CmvpFitPlan plan,
                    double seconds, double expected)
                {
                    var clock = player.GetComponent<ActionKineVanceBinding>().Current;
                    Assert.That(clock.Id, Is.EqualTo(id));
                    Assert.That(clock.Status, Is.EqualTo(ActionClock.State.Running));
                    Assert.That(clock.ElapsedSeconds, Is.EqualTo(seconds));
                    Assert.That(clock.DurationSeconds, Is.EqualTo(plan.Duration));
                    double source = plan.Sample(seconds);
                    Assert.That(source, Is.EqualTo(expected).Within(1e-7));
                    float y = player.transform.Find("Marker").localPosition.y;
                    Assert.That(y, Is.EqualTo(2 * expected).Within(.001));
                    log.WriteLine(FormattableString.Invariant(
                        $"{player.name},{stage},{id},{clock.DurationSeconds:R},{seconds:R},{source:R},{y:R}"));
                }

                long first = Play(a, old), other = Play(b, old);
                Assert.That(a.Advance(first, .5), Is.True);
                Assert.That(b.Advance(other, 1.5), Is.True);
                Check(a, "shared", first, old, .5, .375);
                Check(b, "shared", other, old, 1.5, .625);
                draft.Duration = 1;
                draft.Rates[0].Rate = 0;
                var published = CmvpActionDraft.CompilePair(draft, tail);
                Assert.That(published.First.TrackSeconds, Is.EqualTo(.25));
                Assert.That(old.TrackSeconds, Is.EqualTo(.5));
                Assert.That(b.Cancel(other), Is.True);
                long changed = Play(b, published.First);
                Assert.That(b.Advance(other, .25), Is.False);
                Assert.That(b.Advance(changed, .5), Is.True);
                Check(b, "edited", changed, published.First, .5, .375);
                Assert.That(a.Advance(first, .5), Is.True);
                Check(a, "retained", first, old, 1, .5);

                var valid = published.First;
                draft.PlaybackFrom = 1;
                var error = Assert.Throws<ArgumentException>(() => published = CmvpActionDraft.CompilePair(draft, tail));
                Assert.That(error.ParamName, Is.EqualTo("First.PlaybackFrom/PlaybackTo"));
                Assert.That(published.First, Is.SameAs(valid));
                Assert.That(b.Advance(changed, .25), Is.True);
                Check(b, "rejected", changed, valid, .75, .53125);

                long next = 0;
                int exits = 0;
                a.Finished += current =>
                {
                    exits++;
                    if (current.Id == first) next = Play(a, pair.Second);
                };
                Assert.That(a.Advance(first, 1), Is.True);
                Assert.That(exits, Is.EqualTo(1));
                Assert.That(next, Is.GreaterThan(first));
                Assert.That(a.GetComponent<Animator>().hasBoundPlayables, Is.True);
                Assert.That(a.Cancel(first), Is.False);
                Check(a, "restarted", next, pair.Second, 0, .5);
                Assert.That(a.Advance(next, .5), Is.True);
                Check(a, "tail", next, pair.Second, .5, .625);
                Assert.That(a.Advance(next, .5), Is.True);
                Assert.That(b.Advance(changed, .25), Is.True);
                Assert.That(exits, Is.EqualTo(2));
                Assert.That(a.GetComponent<Animator>().hasBoundPlayables, Is.False);
                Assert.That(b.GetComponent<Animator>().hasBoundPlayables, Is.False);
                yield return null;
                Assert.That(UnityEditor.Playables.Utility.GetAllGraphs().Length, Is.EqualTo(graphs));
            }
            finally
            {
                Object.Destroy(a.gameObject);
                Object.Destroy(b.gameObject);
                Object.Destroy(draft);
            }
        }
    }
}
#endif

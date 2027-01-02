#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using Arpg.Gameplay.Action;
using Arpg.Integration.ActionAnimation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Arpg.Tests.Animation
{
    // Existing public API probes only. No ADS scheduler or simulated generation check.
    public sealed class CmvpIdentityTests
    {
        private AnimationClip clip;
        private readonly List<GameObject> actors = new List<GameObject>();
        private static readonly (double, double)[] Rates = { (0, 1), (1, 1) };
        private static readonly (double, string)[] Cues = { (.5, "half"), (1, "end") };

        [SetUp]
        public void Load()
        {
            clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(
                "Assets/Arpg/Sandbox/AnimationLab/ANIM_MarkerRise.anim");
            Assert.That(clip, Is.Not.Null);
        }

        [TearDown]
        public void Release()
        {
            foreach (var go in actors)
                if (go) UnityEngine.Object.DestroyImmediate(go);
            actors.Clear();
        }

        private CharacterActionPlayer Actor()
        {
            var go = new GameObject("Identity probe", typeof(Animator));
            actors.Add(go);
            new GameObject("Marker").transform.SetParent(go.transform, false);
            return go.AddComponent<CharacterActionPlayer>();
        }

        private long Start(CharacterActionPlayer p) => p.StartClip(clip, 1, 0, 1, Rates, Cues);
        private static ActionKineVanceBinding Binding(CharacterActionPlayer p) =>
            p.GetComponent<ActionKineVanceBinding>();
        private static float Height(CharacterActionPlayer p) => p.transform.Find("Marker").localPosition.y;

        [Test]
        public void SharedClipIndependentClocks()
        {
            var a = Actor();
            var b = Actor();
            long first = Start(a), second = Start(b);
            Assert.That(first, Is.EqualTo(second));
            Assert.That(a.Advance(first, .25), Is.True);
            Assert.That(Height(a), Is.EqualTo(.5f).Within(.001));
            Assert.That(a.Cancel(first), Is.True);
            Assert.That(Binding(b).Current.ElapsedSeconds, Is.Zero);
            Assert.That(Height(b), Is.Zero.Within(.001));
            Assert.That(b.Advance(second, .75), Is.True);
            Assert.That(Height(b), Is.EqualTo(1.5f).Within(.001));
        }

        [Test]
        public void RecreatedBindingDemonstratesLocalIdCollision()
        {
            var old = Actor();
            long stale = Start(old);
            UnityEngine.Object.DestroyImmediate(old.gameObject);
            var next = Actor();
            long current = Start(next);
            Assert.That(current, Is.EqualTo(stale));
            // Deliberate misrouting demonstrates why long alone cannot identify the owner.
            Assert.That(next.Advance(stale, .25), Is.True);
            Assert.That(Binding(next).Current.ElapsedSeconds, Is.EqualTo(.25));
            Assert.That(next.Cancel(stale), Is.True);
            Assert.That(Binding(next).Current.Status, Is.EqualTo(ActionClock.State.Cancelled));
        }

        [Test]
        public void InvalidReplacePreservesClockPoseAndPendingCue()
        {
            var p = Actor();
            var b = Binding(p);
            long id = b.StartOrReplace(clip, 1, 0, 1, Rates, Cues).Snapshot.Id;
            Assert.That(b.TryAdvance(id, .25, out _), Is.True);
            int graphs = UnityEditor.Playables.Utility.GetAllGraphs().Length;
            Assert.Throws<ArgumentNullException>(() => b.StartOrReplace(null, 1, 0, 1, Rates, Cues));
            Assert.Throws<ArgumentOutOfRangeException>(() => b.StartOrReplace(clip, 0, 0, 1, Rates, Cues));
            Assert.That(b.Current.Id, Is.EqualTo(id));
            Assert.That(b.Current.ElapsedSeconds, Is.EqualTo(.25));
            Assert.That(Height(p), Is.EqualTo(.5f).Within(.001));
            Assert.That(p.GetComponent<Animator>().hasBoundPlayables, Is.True);
            Assert.That(UnityEditor.Playables.Utility.GetAllGraphs().Length, Is.EqualTo(graphs));
            Assert.That(b.TryAdvance(id, .25, out var result), Is.True);
            Assert.That(result.Markers.Length, Is.EqualTo(1));
            Assert.That(result.Markers[0].Id, Is.EqualTo("half"));
        }

        [Test]
        public void CompletionPreservesSuccessor()
        {
            var p = Actor();
            p.ConfigureTransitions(.1f, 0, 0);
            long first = Start(p), next = 0;
            var events = new List<string>();
            p.Marker += (id, cue) => events.Add(cue);
            p.Finished += s =>
            {
                if (s.Id != first) return;
                events.Add(s.Status.ToString());
                next = Start(p);
            };
            Assert.That(p.Advance(first, 1), Is.True);
            CollectionAssert.AreEqual(new[] { "half", "end", "Completed" }, events);
            Assert.That(next, Is.GreaterThan(first));
            Assert.That(p.GetComponent<Animator>().hasBoundPlayables, Is.True, "lost-successor-output");
            Assert.That(p.Cancel(first), Is.False);
            Assert.That(p.Advance(first, .5), Is.False);
            Assert.That(Binding(p).Current.ElapsedSeconds, Is.Zero);
            Assert.That(p.Advance(next, .25), Is.True);
            Assert.That(Height(p), Is.EqualTo(.5f).Within(.001));
        }

        [Test]
        public void MarkerReentryCannotAdvanceOrLeakOldBatch()
        {
            var p = Actor();
            long first = p.StartClip(clip, 1, 0, 1, Rates, new[] { (.5, "half"), (.6, "late") });
            long second = 0;
            var delivered = new List<string>();
            p.Marker += (id, cue) =>
            {
                delivered.Add(cue);
                if (id != first) return;
                Assert.That(p.Advance(id, .1), Is.False);
                Assert.That(p.Cancel(id), Is.True);
                second = Start(p);
            };
            Assert.That(p.Advance(first, .75), Is.True);
            Assert.That(second, Is.GreaterThan(first));
            Assert.That(Binding(p).Current.ElapsedSeconds, Is.Zero);
            Assert.That(p.Advance(first, .25), Is.False);
            CollectionAssert.AreEqual(new[] { "half" }, delivered);
        }

        [UnityTest]
        public IEnumerator DisableAndRestartRetireGraphs()
        {
            yield return null; // Drain graph destruction from the preceding test before measuring.
            int before = UnityEditor.Playables.Utility.GetAllGraphs().Length;
            var p = Actor();
            int exits = 0;
            p.Finished += s => exits++;
            long first = Start(p);
            p.gameObject.SetActive(false);
            Assert.That(exits, Is.EqualTo(1));
            Assert.That(p.GetComponent<Animator>().hasBoundPlayables, Is.False);
            yield return null;
            Assert.That(UnityEditor.Playables.Utility.GetAllGraphs().Length, Is.EqualTo(before));
            p.gameObject.SetActive(true);
            long next = Start(p);
            Assert.That(next, Is.GreaterThan(first));
            Assert.That(p.Advance(first, .5), Is.False);
            Assert.That(p.Cancel(first), Is.False);
            Assert.That(p.Cancel(next), Is.True);
            Assert.That(exits, Is.EqualTo(2));
            yield return null;
            Assert.That(UnityEditor.Playables.Utility.GetAllGraphs().Length, Is.EqualTo(before));
        }
    }
}
#endif

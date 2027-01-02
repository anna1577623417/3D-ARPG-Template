#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using Arpg.Gameplay.Action;
using Arpg.Integration.ActionAnimation;
using Arpg.Presentation.Animation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Arpg.Tests.Animation
{
    public sealed class CmvpResponseTests
    {
        // Scripted input adapter for the isolated export. KV owns playback and marker delivery.
        private sealed class Input
        {
            readonly CharacterActionPlayer player;
            readonly CmvpActionDraft action;
            public long Active { get; private set; }

            public Input(CharacterActionPlayer player, CmvpActionDraft action)
            {
                this.player = player;
                this.action = action;
                player.Finished += state => { if (state.Id == Active) Active = 0; };
            }

            public bool Press(string request)
            {
                if (Active != 0 || request != action.StableId) return false;
                var plan = action.Compile();
                Active = player.StartClip(plan.Clip, plan.Duration, plan.From, plan.To,
                    plan.CopyRates(), new[] { (.25, "Audio.Swing"), (.5, "VFX.Trail") });
                return true;
            }
        }

        [Test]
        public void PressDrivesPoseAndFeedback()
        {
            var root = new GameObject("Responder", typeof(Animator));
            var source = ScriptableObject.CreateInstance<CmvpClipSource>();
            var action = ScriptableObject.CreateInstance<CmvpActionDraft>();
            try
            {
                AnimationClip Load(string name) => AssetDatabase.LoadAssetAtPath<AnimationClip>(
                    "Assets/Arpg/Sandbox/AnimationLab/ANIM_" + name + ".anim");
                source.Clip = Load("MarkerRise");
                source.StableId = "rise";
                source.From = .25f;
                source.To = .75f;
                action.Source = source;
                action.StableId = "attack";
                action.Duration = 2;
                var marker = new GameObject("Marker").transform;
                marker.SetParent(root.transform, false);
                var player = root.AddComponent<CharacterActionPlayer>();
                using (var data = new SerializedObject(player))
                {
                    data.FindProperty("_walk").objectReferenceValue = source.Clip;
                    data.FindProperty("_run").objectReferenceValue = Load("MarkerDrop");
                    data.ApplyModifiedPropertiesWithoutUndo();
                }
                var input = new Input(player, action);
                var events = new List<(long,string)>();
                player.Marker += (id, cue) => events.Add((id, cue));
                player.Finished += state => events.Add((state.Id, state.Status.ToString()));
                var trace = new List<string> { "operation,active,height,eventCount" };
                void Observe(string op, double expected, int count)
                {
                    float y = marker.localPosition.y;
                    Assert.That(y, Is.EqualTo(expected).Within(.001), op);
                    Assert.That(events.Count, Is.EqualTo(count), op);
                    trace.Add(FormattableString.Invariant($"{op},{input.Active},{y:R},{events.Count}"));
                }
                Assert.That(player.SampleLocomotion(1, 0), Is.True);
                Assert.That(input.Press("unknown"), Is.False);
                Observe("ignored", 4, 0);
                Assert.That(input.Press("attack"), Is.True);
                long first = input.Active;
                Observe("start", .5, 0);
                Assert.That(input.Press("attack"), Is.False);
                Assert.That(player.Advance(first, .5), Is.True);
                Observe("swing", .75, 1);
                Assert.That(player.Cancel(first), Is.True);
                Observe("cancel", 4, 2);
                Assert.That(input.Press("attack"), Is.True);
                long second = input.Active;
                Assert.That(second, Is.GreaterThan(first));
                Assert.That(player.Advance(first, 2), Is.False);
                Assert.That(player.Cancel(first), Is.False);
                Observe("restart", .5, 2);
                Assert.That(player.Advance(second, 1.25), Is.True);
                Observe("crossBoth", 1.125, 4);
                Assert.That(player.Advance(second, .75), Is.True);
                Observe("complete", 4, 5);
                Assert.That(input.Active, Is.Zero);
                CollectionAssert.AreEqual(new[] { (first,"Audio.Swing"), (first,"Cancelled"),
                    (second,"Audio.Swing"), (second,"VFX.Trail"), (second,"Completed") }, events);
                string path = Environment.GetEnvironmentVariable("CMVP_RESPONSE_TRACE");
                if (!string.IsNullOrEmpty(path))
                {
                    File.WriteAllLines(path, trace);
                    File.WriteAllLines(path + ".events", events.ConvertAll(e => $"{e.Item1},{e.Item2}"));
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(action);
                Object.DestroyImmediate(source);
            }
        }
    }
}
#endif

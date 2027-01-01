#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Arpg.Gameplay.Action;
using Arpg.Integration.ActionAnimation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Arpg.Tests.Animation
{
    public sealed class CmvpScaffoldTests
    {
        private delegate (double At, Func<long, bool> Decide) PressProvider(ActionWindowProbe windows);

        [UnityTest]
        public IEnumerator ClipPress_ChangesOwnerOnlyInsideInputWindow()
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(
                "Assets/Arpg/Sandbox/AnimationLab/ANIM_MarkerRise.anim");
            Assert.That(clip, Is.Not.Null);
            string path = Environment.GetEnvironmentVariable("CMVP_TRACE");
            using var evidence = string.IsNullOrEmpty(path) ? null : File.CreateText(path);
            TextWriter trace = evidence;
            trace?.WriteLine("press_progress,action,observation,owner,elapsed_s,duration_s,progress,status,marker,position_y,action_layer_weight,attack,input,pending,bound");

            int graphs = UnityEditor.Playables.Utility.GetAllGraphs().Length;
            var actor = new GameObject("CMVP Phase A", typeof(Animator));
            try
            {
                var animator = actor.GetComponent<Animator>();
                var marker = new GameObject("Marker").transform;
                marker.SetParent(actor.transform, false);
                var player = actor.AddComponent<CharacterActionPlayer>();
                var binding = actor.GetComponent<ActionKineVanceBinding>();
                using var windows = new ActionWindowProbe(player);
                var events = new List<(long, string)>();
                double press = 0;
                string action = "";

                void Observe(string operation, string cue = "")
                {
                    if (trace == null) return;
                    var s = binding.Current;
                    trace.WriteLine(FormattableString.Invariant(
                        $"{press:R},{action},{operation},{s.Id},{s.ElapsedSeconds:R},{s.DurationSeconds:R},{s.Progress:R},{s.Status},{cue},{marker.localPosition.y:R},{player.ActionLayerWeight:R},{windows.Attack},{windows.Input},{windows.Pending},{animator.hasBoundPlayables}"));
                }

                player.Marker += (id, cue) =>
                {
                    events.Add((id, cue));
                    Observe("marker", cue);
                };
                player.Finished += result =>
                {
                    events.Add((result.Id, result.Status.ToString()));
                    Observe("finished");
                };

                long ToMidpoint(string name, double duration)
                {
                    action = name;
                    events.Clear();
                    long id = player.StartClip(clip, duration, 0, 1, new[] { (0d, 1d), (1d, 1d) },
                        new[] { (.2, "attack+"), (.4, "attack-"), (.5, "Cue"), (.6, "input+"), (.8, "input-") });
                    Observe("start");
                    Assert.That(animator.hasBoundPlayables, Is.True);
                    Assert.That(binding.Current.ElapsedSeconds, Is.Zero);
                    Assert.That(marker.localPosition.y, Is.EqualTo(0f).Within(.001f));
                    Assert.That(player.Advance(id, duration / 2), Is.True);
                    Observe("midpoint");
                    Assert.That(binding.Current.ElapsedSeconds, Is.EqualTo(duration / 2));
                    Assert.That(marker.localPosition.y, Is.EqualTo(1f).Within(.001f));
                    Assert.That(events, Is.EqualTo(new[] { (id, "attack+"), (id, "attack-"), (id, "Cue") }));
                    Assert.That(windows.Attack || windows.Input || windows.Pending, Is.False);
                    return id;
                }

                void Exercise(PressProvider provider, bool expected)
                {
                    var request = provider(windows);
                    press = request.At;
                    long a = ToMidpoint("A", 2);
                    Assert.That(player.Advance(a, 2 * press - binding.Current.ElapsedSeconds), Is.True);
                    bool accepted = request.Decide(a);
                    Observe(accepted ? "allow" : "deny");
                    Assert.That(accepted, Is.EqualTo(expected));
                    Assert.That(windows.Pending, Is.EqualTo(expected));
                    Assert.That(binding.Current.Id, Is.EqualTo(a));
                    Assert.That(binding.Current.Status, Is.EqualTo(ActionClock.State.Running));
                    Assert.That(binding.Current.Progress, Is.EqualTo(press));
                    Assert.That(marker.localPosition.y, Is.EqualTo(2 * press).Within(.001));

                    long live = a;
                    if (accepted)
                    {
                        // Provisional probe only. Cancel and StartClip are separate public calls.
                        Assert.That(player.Cancel(a), Is.True);
                        Assert.That(events, Is.EqualTo(new[] { (a, "attack+"), (a, "attack-"),
                            (a, "Cue"), (a, "input+"), (a, "Cancelled") }));
                        Assert.That(windows.Input || windows.Pending, Is.False);
                        Assert.That(animator.hasBoundPlayables, Is.False);
                        live = ToMidpoint("B", 1);
                        Assert.That(live, Is.GreaterThan(a));
                        Assert.That(player.Advance(a, 2), Is.False);
                        Assert.That(player.Cancel(a), Is.False);
                        Observe("stale_rejected");
                        Assert.That(binding.Current.Id, Is.EqualTo(live));
                        Assert.That(binding.Current.ElapsedSeconds, Is.EqualTo(.5));
                        Assert.That(marker.localPosition.y, Is.EqualTo(1f).Within(.001f));
                    }
                    else
                    {
                        Assert.That(events, Is.EqualTo(new[] { (a, "attack+"), (a, "attack-"),
                            (a, "Cue"), (a, "input+"), (a, "input-") }));
                        Assert.That(windows.Input, Is.False);
                        Assert.That(animator.hasBoundPlayables, Is.True);
                    }

                    Assert.That(player.Advance(live, 1), Is.True);
                    Observe("released");
                    Assert.That(events, Is.EqualTo(new[] { (live, "attack+"), (live, "attack-"),
                        (live, "Cue"), (live, "input+"), (live, "input-"), (live, "Completed") }));
                    Assert.That(binding.Current.Status, Is.EqualTo(ActionClock.State.Completed));
                    Assert.That(windows.Attack || windows.Input || windows.Pending, Is.False);
                    Assert.That(animator.hasBoundPlayables, Is.False);
                }

                void Replay()
                {
                    Exercise(w => (.6, w.TryPress), true);
                    Exercise(w => (.7, w.TryPress), true);
                    Exercise(w => (.8, w.TryPress), false);
                }

                Replay();
                evidence?.Flush();
                yield return null;
                Assert.That(UnityEditor.Playables.Utility.GetAllGraphs().Length, Is.EqualTo(graphs));
                var profile = Environment.GetEnvironmentVariable("CMVP_PROFILE");
                if (!string.IsNullOrEmpty(profile))
                {
                    using var costs = File.CreateText(profile);
                    costs.WriteLine("pair,trace,actions,elapsed_ms,before,at_stop,next_frame");
                    using var stream = new FileStream(profile + ".tmp", FileMode.CreateNew, FileAccess.Write,
                        FileShare.None, 4096, FileOptions.DeleteOnClose);
                    using var sink = new StreamWriter(stream);
                    var watch = new System.Diagnostics.Stopwatch();
                    // Each replay starts five actions. Include CSV formatting, buffering and flush;
                    // exclude setup/teardown and keep assertions identical in both arms.
                    for (int pair = 0; pair <= 10; pair++)
                    {
                        for (int pass = 0; pass < 2; pass++)
                        {
                            bool capture = (pair + pass) % 2 == 0;
                            trace = capture ? sink : null;
                            watch.Restart();
                            Replay();
                            trace?.Flush();
                            watch.Stop();
                            // Unbinding is immediate. Unity retires destroyed graphs at frame end.
                            Assert.That(animator.hasBoundPlayables, Is.False);
                            int stopping = UnityEditor.Playables.Utility.GetAllGraphs().Length;
                            yield return null;
                            int retired = UnityEditor.Playables.Utility.GetAllGraphs().Length;
                            if (pair > 0)
                                costs.WriteLine(FormattableString.Invariant(
                                    $"{pair},{capture},5,{watch.Elapsed.TotalMilliseconds:R},{graphs},{stopping},{retired}"));
                            Assert.That(retired, Is.EqualTo(graphs));
                        }
                    }
                }
                yield return null;
                Assert.That(UnityEditor.Playables.Utility.GetAllGraphs().Length, Is.EqualTo(graphs));
            }
            finally
            {
                UnityEngine.Object.Destroy(actor);
            }
        }
    }
}
#endif

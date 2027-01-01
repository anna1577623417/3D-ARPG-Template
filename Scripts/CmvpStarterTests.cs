#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Arpg.Gameplay.Action;
using Arpg.Integration.ActionAnimation;
using Arpg.Presentation.Animation;
using Arpg.Sandbox.Animation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Arpg.Tests.Animation
{
    // Copied only to the isolated, licensed PlayMode project. No scene or asset writes.
    public sealed class CmvpStarterTests
    {
        private const string Folder = "Assets/KvLocalHumanoid/";
        private const double Step = 1d / 60;

        private static AnimationClip Run(string direction) =>
            AssetDatabase.LoadAllAssetsAtPath(Folder + "core_main_run_" + direction + "_01.fbx")
                .OfType<AnimationClip>().Single(c => !c.name.StartsWith("__preview__"));

        private static void ConfigurePunch(ActionClipDefinition draft, string name, float seconds)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Folder + "ANIM_UalPunch" + name + ".anim");
            Assert.That(clip && clip.humanMotion && !clip.isLooping, Is.True);
            using var so = new SerializedObject(draft);
            so.FindProperty("_clip").objectReferenceValue = clip;
            so.FindProperty("_duration").floatValue = seconds;
            var markers = so.FindProperty("_markers");
            var ids = new[] { "attack+", "attack-", "Cue", "input+", "input-" };
            var positions = new[] { .2f, .4f, .5f, .6f, .8f };
            markers.arraySize = ids.Length;
            for (int i = 0; i < ids.Length; i++)
            {
                var marker = markers.GetArrayElementAtIndex(i);
                marker.FindPropertyRelative("Id").stringValue = ids[i];
                marker.FindPropertyRelative("Progress").floatValue = positions[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static CharacterActionPlayer Bind(GameObject actor, AnimationClip run)
        {
            var anim = actor.GetComponent<Animator>();
            Assert.That(anim.isHuman && anim.avatar.isValid, Is.True);
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            anim.applyRootMotion = false;
            var player = actor.AddComponent<CharacterActionPlayer>();
            using var data = new SerializedObject(player);
            // As in the HUD fixture the second input is wired, but blend=1 samples only forward run.
            data.FindProperty("_walk").objectReferenceValue = Run("R");
            data.FindProperty("_run").objectReferenceValue = run;
            data.ApplyModifiedPropertiesWithoutUndo();
            player.ConfigureTransitions(.12f, .20f, .12f);
            return player;
        }

        [UnityTest]
        public IEnumerator RunPunch_TracksSkinAndHandsAgainstSamePhaseRun()
        {
            int before = UnityEditor.Playables.Utility.GetAllGraphs().Length;
            var run = Run("F");
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "Armature.fbx");
            var actor = Object.Instantiate(model);
            var reference = Object.Instantiate(model);
            var jab = ScriptableObject.CreateInstance<ActionClipDefinition>();
            var cross = ScriptableObject.CreateInstance<ActionClipDefinition>();
            var mask = HumanoidMaskPreview.Create(MaskMode.KeepHead);
            var mesh = new Mesh();
            try
            {
                ConfigurePunch(jab, "Jab", 2);
                ConfigurePunch(cross, "Cross", 1);
                var player = Bind(actor, run);
                var control = Bind(reference, run);
                var binding = actor.GetComponent<ActionKineVanceBinding>();
                var anim = actor.GetComponent<Animator>();
                var other = reference.GetComponent<Animator>();
                Transform[][] Pair(HumanBodyBones a, HumanBodyBones b) =>
                    new[] { a, b }.Select(slot => new[] { anim.GetBoneTransform(slot), other.GetBoneTransform(slot) }).ToArray();
                var hands = Pair(HumanBodyBones.LeftHand, HumanBodyBones.RightHand);
                var feet = Pair(HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot);
                static float Distance(Transform[] pair) => Vector3.Distance(pair[0].position, pair[1].position);
                var skin = actor.GetComponentsInChildren<SkinnedMeshRenderer>()
                    .OrderByDescending(sm => sm.sharedMesh.vertexCount).First();
                skin.updateWhenOffscreen = true;
                int vertices = skin.sharedMesh.vertexCount;
                Assert.That(vertices, Is.Positive);
                mesh.MarkDynamic();
                var previous = new List<Vector3>(vertices);
                var current = new List<Vector3>(vertices);
                yield return null;
                using var windows = new ActionWindowProbe(player);
                using var trace = File.CreateText(Environment.GetEnvironmentVariable("CMVP_STARTER_TRACE"));
                trace.WriteLine("frame,t,owner,clip,elapsed,duration,progress,status,weight,phase,attack,input,request,stale,events,bound,leftY,rightY,vertices,mesh_rms,left_hand_m,right_hand_m,left_foot_m,right_foot_m");
                var events = new List<string>();
                var ends = new List<string>();
                player.Marker += (id, cue) => events.Add(id + "." + cue);
                player.Finished += state =>
                {
                    events.Add(state.Id + "." + state.Status);
                    ends.Add(state.Status.ToString());
                };
                long live = 0;
                string kind = "RUN";
                for (int i = 0; i < 438; i++)
                {
                    events.Clear();
                    double t = i * Step, phase = t / run.length % 1;
                    string request = "-";
                    bool stale = false;
                    Assert.That(control.SampleLocomotion(1, phase, Step), Is.True);
                    Assert.That(player.SampleLocomotion(1, phase, Step), Is.True);
                    if (live != 0)
                    {
                        Assert.That(player.Advance(live, Step), Is.True);
                        if (binding.Current.Status == ActionClock.State.Completed)
                        {
                            live = 0;
                            kind = "RUN";
                        }
                    }
                    if (i == 48 || i == 258)
                    {
                        Assert.That(live, Is.Zero);
                        live = player.StartMaskedAction(jab, mask);
                        kind = "JAB";
                        events.Add(live + ".BeginA");
                    }
                    if (i == 132 || i == 360)
                    {
                        Assert.That(binding.Current.Progress, Is.EqualTo(i == 132 ? .70 : .85).Within(1e-6));
                        bool allow = windows.TryPress(live);
                        request = allow ? "ALLOW" : "DENY";
                        Assert.That(allow, Is.EqualTo(i == 132));
                        if (allow)
                        {
                            long old = live;
                            Assert.That(player.Cancel(old), Is.True);
                            live = player.StartMaskedAction(cross, mask);
                            kind = "CROSS";
                            events.Add(live + ".BeginB");
                            stale = !player.Advance(old, Step) && !player.Cancel(old);
                            Assert.That(stale && binding.Current.Id == live, Is.True);
                        }
                    }

                    // Manual graph steps share an Editor frame. Sample the current skinned
                    // surface explicitly rather than reusing the renderer's previous frame.
                    skin.BakeMesh(mesh);
                    mesh.GetVertices(current);
                    Assert.That(current.Count, Is.EqualTo(vertices));
                    double squared = 0;
                    for (int v = 0; v < previous.Count; v++)
                        squared += (current[v] - previous[v]).sqrMagnitude;
                    double rms = Math.Sqrt(squared / vertices);
                    (current, previous) = (previous, current);

                    var state = binding.Current;
                    double elapsed = live == 0 ? 0 : state.ElapsedSeconds;
                    double duration = live == 0 ? 0 : state.DurationSeconds;
                    double progress = live == 0 ? 0 : state.Progress;
                    string status = live == 0 ? "Run" : state.Status.ToString();
                    trace.Write(FormattableString.Invariant($"{i},{t:R},{live},{kind},{elapsed:R},{duration:R},{progress:R},{status},{player.ActionLayerWeight:R},{phase:R},"));
                    trace.Write(FormattableString.Invariant($"{windows.Attack},{windows.Input},{request},{stale},{string.Join("|", events)},{anim.hasBoundPlayables},{feet[0][0].position.y:R},{feet[1][0].position.y:R},"));
                    trace.WriteLine(FormattableString.Invariant($"{vertices},{rms:R},{Distance(hands[0]):R},{Distance(hands[1]):R},{Distance(feet[0]):R},{Distance(feet[1]):R}"));
                    if (i % 30 == 0) yield return null;
                }
                Assert.That(ends, Is.EqualTo(new[] { "Cancelled", "Completed", "Completed" }));
                Assert.That(live, Is.Zero);
                Assert.That(player.ActionLayerWeight, Is.EqualTo(0).Within(.001));
                player.enabled = control.enabled = false;
                Assert.That(anim.hasBoundPlayables || other.hasBoundPlayables, Is.False);
                yield return null;
                Assert.That(UnityEditor.Playables.Utility.GetAllGraphs().Length, Is.EqualTo(before));
            }
            finally
            {
                Object.Destroy(mesh);
                Object.Destroy(actor);
                Object.Destroy(reference);
                Object.Destroy(jab);
                Object.Destroy(cross);
                Object.Destroy(mask);
            }
        }
    }
}
#endif

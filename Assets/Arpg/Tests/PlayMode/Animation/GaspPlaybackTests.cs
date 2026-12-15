#if UNITY_EDITOR && KV_GASP_PREVIEW && KV_MOVE_PREVIEW && KV_KNIGHT_PREVIEW && KV_HUMANOID_PREVIEW
using System;
using System.IO;
using System.Linq;
using Arpg.Presentation.Animation;
using Arpg.Sandbox.Animation;
using UnityEditor;
using UnityEngine;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace Arpg.Tests.Animation
{
    public partial class ClipPlaybackTests
    {
        const string ResearchFolder = "Assets/KvLocalHumanoid/GaspStarter/";
        static AnimationClip ResearchClip(string key)
        {
            var c = AssetDatabase.LoadAssetAtPath<AnimationClip>(ResearchFolder + key + ".anim");
            Assert.That(c && !c.humanMotion && c.length > 0, key);
            return c;
        }

        static Animator ResearchActor()
        {
            var actor = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/KvLocalHumanoid/Armature.fbx"))
                .GetComponent<Animator>();
            actor.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            actor.applyRootMotion = false;
            return actor;
        }

        [Test]
        public void Gasp_GenericGraphMatchesReference()
        {
            var actor = ResearchActor();
            var reference = ResearchActor().gameObject;
            try
            {
                var legPath = AnimationUtility.CalculateTransformPath(
                    actor.GetBoneTransform(HumanBodyBones.LeftUpperLeg), actor.transform);
                Object.DestroyImmediate(reference.GetComponent<Animator>());
                actor.avatar = null;
                actor.Rebind();
                var bones = actor.GetComponentsInChildren<Transform>();
                var other = reference.GetComponentsInChildren<Transform>();
                var paths = Directory.GetFiles(ResearchFolder, "*.anim");
                Assert.That(paths.Length, Is.EqualTo(10));
                using var player = new ClipPlayback(actor);
                foreach (var path in paths)
                {
                    var c = ResearchClip(Path.GetFileNameWithoutExtension(path));
                    Assert.That(AnimationUtility.GetCurveBindings(c).Any(binding =>
                        binding.type == typeof(Transform) && binding.path == legPath &&
                        binding.propertyName.StartsWith("m_LocalRotation.", StringComparison.Ordinal)),
                        Is.True, $"Missing Starter leg rotation in {path}");
                    player.Play(c);
                    float angle = 0, distance = 0;
                    for (int i = 0; i <= Mathf.CeilToInt(c.length * 60); i++)
                    {
                        float t = Mathf.Min(i / 60f, c.length);
                        c.SampleAnimation(reference, t);
                        player.Seek(t);
                        for (int j = 0; j < bones.Length; j++)
                        {
                            angle = Mathf.Max(angle, Quaternion.Angle(bones[j].localRotation, other[j].localRotation));
                            distance = Mathf.Max(distance, Vector3.Distance(bones[j].position, other[j].position));
                        }
                    }
                    Debug.Log($"GASP Graph {path} maxAngle={angle} maxDistance={distance}");
                    Assert.That(angle, Is.LessThan(.1f));
                    Assert.That(distance, Is.LessThan(.0001f));
                }
            }
            finally
            {
                Object.DestroyImmediate(actor.gameObject);
                Object.DestroyImmediate(reference);
            }
        }

        [TestCase("Pivot_F_B_Lfoot")]
        [TestCase("Pivot_F_B_Rfoot")]
        [TestCase("Pivot_B_F_Lfoot")]
        [TestCase("Pivot_B_F_Rfoot")]
        [TestCase("Stop_F_Lfoot")]
        [TestCase("Stop_F_Rfoot")]
        [TestCase("Start_F_Lfoot")]
        [TestCase("Start_F_Rfoot")]
        public void Gasp_KnightOverlay(string key)
        {
            var actor = ResearchActor();
            var reference = ResearchActor().gameObject;
            var source = ResearchActor();
            var mask = new AvatarMask();
            AnimationClip overlay = null;
            try
            {
                var clip = ResearchClip(key);
                var action = LoadMotion(PreviewPropBuilder.DefaultAttack);
                overlay = RigLayerSampler.UpperBody(source, action, mask);
                var prop = PreviewPropBuilder.MountRelease(actor, LoadMotion(PreviewPropBuilder.Release));
                var hand = actor.GetBoneTransform(HumanBodyBones.RightHand);
                var offset = hand.InverseTransformPoint(prop.Visual.position);
                var relative = Quaternion.Inverse(hand.rotation) * prop.Visual.rotation;
                var legIds = new[]{ HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg,
                    HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.LeftFoot,
                    HumanBodyBones.RightFoot, HumanBodyBones.Hips, HumanBodyBones.Neck, HumanBodyBones.Head };
                var armIds = new[]{HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm,
                    HumanBodyBones.RightHand, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm};
                Transform[] Map(Animator a, HumanBodyBones[] ids) => ids.Select(a.GetBoneTransform).ToArray();
                var other = reference.GetComponent<Animator>();
                var legs = Map(actor, legIds);
                var baseline = Map(other, legIds);
                var arms = Map(actor, armIds);
                var original = Map(other, armIds);
                var attack = Map(source, armIds);
                Object.DestroyImmediate(other);
                actor.avatar = null;
                actor.Rebind();
                using var player = new ClipPlayback(actor);
                using var control = new ClipPlayback(source);
                control.Play(action);
                player.Play(clip);
                float leg = 0, arm = 0, changed = 0, restored = 0, socket = 0, rotation = 0;
                string output = Environment.GetEnvironmentVariable("KV_GASP_CAPTURE");
                using var file = string.IsNullOrEmpty(output) ? null :
                    new BinaryWriter(File.Create(Path.Combine(output, key + ".bin")));
                for (int i = 0; i <= Mathf.CeilToInt(clip.length * 60); i++)
                {
                    float t = Mathf.Min(clip.length, i/60f);
                    clip.SampleAnimation(reference, t);
                    player.Seek(t);
                    if (i == 25) player.PlayMasked(overlay, mask, 1, .1f, 0);
                    if (i >= 25 && i < 110)
                    {
                        float seconds = (i - 25)/60f;
                        control.Seek(seconds);
                        player.SampleMasked(seconds, 1d/60);
                    }
                    if (i == 110) player.ReleaseMasked(.15f);
                    if (i >= 110) player.AdvanceLayer(1d/60);
                    float Angle(Transform a, Transform b) => Quaternion.Angle(a.localRotation,b.localRotation);
                    for (int j=0;j<legs.Length;j++) leg=Mathf.Max(leg,Angle(legs[j],baseline[j]));
                    for (int j=0;j<arms.Length;j++)
                    {
                        if (i>=32 && i<110)
                        {
                            arm=Mathf.Max(arm,Angle(arms[j],attack[j]));
                            changed=Mathf.Max(changed,Angle(arms[j],original[j]));
                        }
                        if (i>=121) restored=Mathf.Max(restored,Angle(arms[j],original[j]));
                    }
                    socket=Mathf.Max(socket,Vector3.Distance(hand.TransformPoint(offset),prop.Visual.position));
                    rotation=Mathf.Max(rotation,Quaternion.Angle(hand.rotation*relative,prop.Visual.rotation));
                    if (file!=null && i<144 && i%2==0) CaptureGeometry(actor.transform,72+i/2,file);
                }
                Debug.Log($"GASP Layer {key} leg={leg} arm={arm} changed={changed} restored={restored} socket={socket} rotation={rotation}");
                Assert.That(leg, Is.LessThan(.1f));
                Assert.That(arm, Is.LessThan(.1f));
                Assert.That(changed, Is.GreaterThan(10f));
                Assert.That(restored, Is.LessThan(.1f));
                Assert.That(player.LayerWeight, Is.Zero);
                Assert.That(socket, Is.LessThan(.0001f));
                Assert.That(rotation, Is.LessThan(.1f));
            }
            finally
            {
                if (overlay) Object.DestroyImmediate(overlay);
                Object.DestroyImmediate(mask);
                Object.DestroyImmediate(actor.gameObject);
                Object.DestroyImmediate(reference);
                Object.DestroyImmediate(source.gameObject);
            }
        }

        [TestCase("Lfoot")]
        [TestCase("Rfoot")]
        [TestCase("Auto")]
        public void Gasp_StartupReversalAndStop(string lead)
        {
            var a = ResearchActor();
            var b = ResearchActor();
            var sample = b.gameObject;
            try
            {
                var roles = new[]{HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg,
                    HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg,
                    HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot};
                var legs = roles.Select(a.GetBoneTransform).ToArray();
                var reference = roles.Select(b.GetBoneTransform).ToArray();
                Object.DestroyImmediate(b);
                a.avatar = null;
                a.Rebind();
                using var kv = new ClipPlayback(a);
                float peak = 0;
                Quaternion[] Pose() => legs.Select(t=>t.localRotation).ToArray();
                float Error(Quaternion[] target, Transform[] joints) =>
                    joints.Select((t,j)=>Quaternion.Angle(target[j],t.localRotation)).Max();
                void Segment(string key, bool loop)
                {
                    var from = Pose();
                    var clip = key.EndsWith("_Auto", StringComparison.Ordinal)
                        ? RigLayerSampler.ClosestStart(sample, reference, from,
                            ResearchClip(key.Replace("_Auto", "_Lfoot")), ResearchClip(key.Replace("_Auto", "_Rfoot")))
                        : ResearchClip(key);
                    float entry = loop ? RigLayerSampler.MatchEntry(sample,reference,from,clip) : 0;
                    var fade = kv.HasClip;
                    kv.PlayFromCurrentPose(clip, fade ? .15f : 0);
                    kv.Seek(entry);
                    if (fade) Assert.That(Error(from,legs), Is.LessThan(.1f), key);
                    int frames = loop ? 90 : Mathf.CeilToInt(clip.length*60);
                    float t = entry;
                    for (int i=1;i<=frames;i++)
                    {
                        var previous = Pose();
                        t = loop ? Mathf.Repeat(entry+i/60f,clip.length) : Mathf.Min(i/60f,clip.length);
                        kv.Seek(t);
                        kv.AdvancePoseFade(1d/60);
                        peak=Mathf.Max(peak,Error(previous,legs));
                    }
                    clip.SampleAnimation(sample,t);
                    Assert.That(Error(Pose(),reference),Is.LessThan(.1f),key);
                    Debug.Log($"GASP route {key} selected={clip.name} entry={entry} peakStep={peak}");
                }
                Segment("Start_F_"+(lead=="Auto" ? "Lfoot" : lead),false);
                Segment("Loop_F",true);
                Segment("Pivot_F_B_"+lead,false);
                Segment("Loop_B",true);
                Segment("Pivot_B_F_"+lead,false);
                Segment("Loop_F",true);
                Segment("Stop_F_"+lead,false);
                Assert.That(peak,Is.GreaterThan(1));
                Assert.That(peak,Is.LessThan(90));
                Assert.That(a.transform.position.sqrMagnitude,Is.LessThan(1e-8f));
            }
            finally
            {
                Object.DestroyImmediate(a.gameObject);
                Object.DestroyImmediate(sample);
            }
        }
    }
}
#endif

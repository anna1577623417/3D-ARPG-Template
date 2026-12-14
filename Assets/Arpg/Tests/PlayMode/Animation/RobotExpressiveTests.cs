#if UNITY_EDITOR
using System.Linq;
using Arpg.Gameplay.Action;
using Arpg.Integration.ActionAnimation;
using Arpg.Presentation.Animation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Arpg.Tests.Animation
{
    public class RobotExpressiveTests
    {
        private const string Model = "Assets/ThirdParty/Quaternius/RobotExpressive/MDL_RobotExpressive.fbx";

        [Test]
        public void CharacterPlayer_WhenCompletionStartsNextPunch_DisableAndDestroyPublishOnce()
        {
            const string prefab = "Assets/Arpg/Content/Characters/RobotExpressive/PF_RobotExpressive.prefab";
            var actor = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(prefab));
            try
            {
                var animator = actor.GetComponent<Animator>();
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var player = actor.GetComponent<CharacterActionPlayer>();
                Assert.That(player, Is.Not.Null);
                var punch = AssetDatabase.LoadAllAssetsAtPath(Model).OfType<AnimationClip>()
                    .Single(c => c.name == "Punch");
                var sequence = new System.Collections.Generic.List<string>();
                long Play() => player.StartClip(punch, punch.length, 0, 1,
                    new[] { (0d, 1d), (1d, 1d) }, new[] { (1d, "end") });
                long second = 0;
                player.Marker += (id, marker) => sequence.Add(marker);
                player.Finished += snapshot =>
                {
                    sequence.Add(snapshot.Status.ToString());
                    if (snapshot.Status == ActionClock.State.Completed)
                        second = Play();
                };
                long first = Play();
                Assert.That(player.Advance(first, punch.length), Is.True);
                Assert.That(second, Is.GreaterThan(first));
                Assert.That(animator.hasBoundPlayables, Is.True);
                Assert.That(player.Advance(first, 1), Is.False);
                Assert.That(player.Advance(second, punch.length / 2d), Is.True);
                actor.SetActive(false);
                Assert.That(animator.hasBoundPlayables, Is.False);
                Object.DestroyImmediate(actor);
                CollectionAssert.AreEqual(new[] { "end", "Completed", "Cancelled" }, sequence);
            }
            finally
            {
                if (actor)
                    Object.DestroyImmediate(actor);
            }
        }

        [TestCase(0d)]
        [TestCase(.5d)]
        [TestCase(.25d)]
        public void MaskedCompletion_RestartAtPhaseRetainsNextAction(double phase)
        {
            var actor = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(CharacterFolder + "PF_RobotExpressive.prefab"));
            try
            {
                actor.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var player = actor.GetComponent<CharacterActionPlayer>();
                var action = AssetDatabase.LoadAssetAtPath<ActionClipDefinition>(CharacterFolder + "SO_Punch.asset");
                var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(CharacterFolder + "MASK_UpperBody.mask");
                Assert.That(player.SampleLocomotionSpeed(0, phase));
                long first = player.StartMaskedAction(action, mask);
                long second = 0;
                int completions = 0;
                player.Finished += sample =>
                {
                    if (sample.Status != ActionClock.State.Completed) return;
                    completions++;
                    Assert.That(player.SampleLocomotionSpeed(3, phase, 0));
                    second = player.StartMaskedAction(action, mask);
                };
                Assert.That(player.Advance(first, 2));
                Assert.That(completions, Is.EqualTo(1));
                Assert.That(second, Is.GreaterThan(first));
                Assert.That(player.Advance(first, .05), Is.False);
                Assert.That(player.SampleLocomotionSpeed(3, phase + .05, .04));
                Assert.That(player.Advance(second, .04));
                Assert.That(player.Cancel(second));
                Assert.That(player.Cancel(second), Is.False);
            }
            finally { Object.DestroyImmediate(actor); }
        }

        [Test]
        public void CharacterPlayer_DisableReenableAndDestroyPreserveMarkerOrder()
        {
            var actor = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(CharacterFolder + "PF_RobotExpressive.prefab"));
            try
            {
                var animator = actor.GetComponent<Animator>();
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var player = actor.GetComponent<CharacterActionPlayer>();
                var punch = AssetDatabase.LoadAllAssetsAtPath(Model).OfType<AnimationClip>().Single(c => c.name == "Punch");
                long Play() => player.StartClip(punch, 1, 0, 1, new[] { (0d, 1d), (1d, 1d) },
                    new[] { (.25d, "early"), (.75d, "late") });
                var events = new System.Collections.Generic.List<string>();
                long next = 0;
                player.Marker += (id, marker) => events.Add($"{id}:{marker}");
                player.Finished += sample =>
                {
                    events.Add($"{sample.Id}:{sample.Status}");
                    if (sample.Status == ActionClock.State.Completed) next = Play();
                };
                long first = Play();
                Assert.That(player.Advance(first, .3));
                actor.SetActive(false);
                Assert.That(animator.hasBoundPlayables, Is.False);
                Assert.Throws<System.InvalidOperationException>(() => Play());
                actor.SetActive(true);
                long second = Play();
                Assert.That(second, Is.GreaterThan(first));
                Assert.That(player.Advance(first, 1), Is.False);
                Assert.That(player.Advance(second, 1));
                Assert.That(next, Is.GreaterThan(second));
                Assert.That(player.Advance(next, .3));
                Object.DestroyImmediate(actor);
                CollectionAssert.AreEqual(new[] { $"{first}:early", $"{first}:Cancelled", $"{second}:early",
                    $"{second}:late", $"{second}:Completed", $"{next}:early", $"{next}:Cancelled" }, events);
            }
            finally { if (actor) Object.DestroyImmediate(actor); }
        }

        private const string CharacterFolder = "Assets/Arpg/Content/Characters/RobotExpressive/";

        [Test]
        public void MaskedAction_ChangingSpeedMatchesIndependentRunnerAndKeepsSingleCue()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterFolder + "PF_RobotExpressive.prefab");
            var actor = Object.Instantiate(prefab);
            var runner = Object.Instantiate(prefab);
            try
            {
                actor.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
                runner.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var player = actor.GetComponent<CharacterActionPlayer>();
                var control = runner.GetComponent<CharacterActionPlayer>();
                var punch = AssetDatabase.LoadAssetAtPath<ActionClipDefinition>(CharacterFolder + "SO_Punch.asset");
                var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(CharacterFolder + "MASK_UpperBody.mask");
                var cues = new System.Collections.Generic.List<string>();
                player.Marker += (_, cue) => cues.Add(cue);
                var lower = actor.GetComponentsInChildren<Transform>().Where(t => !t.GetComponent<Renderer>() &&
                    (t.name == "Hips" || t.name.StartsWith("Foot.") || t.name.Contains("Leg."))).ToArray();
                var targets = lower.Select(t => runner.transform.Find(AnimationUtility.CalculateTransformPath(t, actor.transform))).ToArray();
                Assert.That(lower.Length, Is.GreaterThanOrEqualTo(7));
                player.ConfigureTransitions(.1f, .2f, .15f);
                Assert.That(player.SampleLocomotionSpeed(1, 0), Is.True);
                long id = player.StartMaskedAction(punch, mask);
                for (int i = 0; i < 36; i++)
                {
                    float speed = Mathf.Min(4f, 1 + i * .2f);
                    double phase = i / 24d;
                    Assert.That(control.SampleLocomotionSpeed(speed, phase), Is.True);
                    Assert.That(player.SampleLocomotionSpeed(speed, phase, 1d / 24), Is.True);
                    if (player.Advance(id, 1d / 24))
                        Assert.That(i, Is.LessThanOrEqualTo(20));
                    for (int j = 0; j < lower.Length; j++)
                    {
                        Assert.That(Vector3.Distance(targets[j].position, lower[j].position), Is.LessThan(.0001f), lower[j].name);
                        Assert.That(Quaternion.Angle(targets[j].rotation, lower[j].rotation), Is.LessThan(.1f), lower[j].name);
                    }
                }
                CollectionAssert.AreEqual(new[] { "punch" }, cues);
                Assert.That(player.ActionLayerWeight, Is.Zero);
            }
            finally
            {
                Object.DestroyImmediate(actor);
                Object.DestroyImmediate(runner);
            }
        }

        [Test]
        public void MaskedPunch_InterpolatesShoulderAndPreservesBaseWhenInterrupted()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterFolder + "PF_RobotExpressive.prefab");
            var actor = Object.Instantiate(prefab);
            var control = Object.Instantiate(prefab);
            try
            {
                var animator = actor.GetComponent<Animator>();
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                control.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var player = actor.GetComponent<CharacterActionPlayer>();
                var reference = control.GetComponent<CharacterActionPlayer>();
                var punch = AssetDatabase.LoadAssetAtPath<ActionClipDefinition>(CharacterFolder + "SO_Punch.asset");
                var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(CharacterFolder + "MASK_UpperBody.mask");
                Transform Bone(GameObject root, string name) =>
                    root.GetComponentsInChildren<Transform>().Single(t => t.name == name && !t.GetComponent<Renderer>());
                var shoulder = Bone(actor, "Shoulder.R");
                var foot = Bone(actor, "Foot.R");
                Assert.Throws<System.InvalidOperationException>(() => player.StartMaskedAction(punch, mask));
                Assert.That(player.SampleLocomotionSpeed(4, .25), Is.True);
                var gait = shoulder.localRotation;
                var footPose = foot.position;
                Assert.Throws<System.ArgumentOutOfRangeException>(() => player.StartMaskedAction(punch, mask, 1.1f));
                long full = reference.StartAction(punch);
                Assert.That(reference.Advance(full, .25), Is.True);
                var target = Bone(control, "Shoulder.R").localRotation;
                Assert.That(Quaternion.Angle(gait, target), Is.GreaterThan(10));
                player.ConfigureTransitions(.125f, .125f, .25f);
                long first = player.StartMaskedAction(punch, mask);
                Assert.That(player.Advance(first, .0625), Is.True);
                Assert.That(player.ActionLayerWeight, Is.EqualTo(.5f).Within(.001f));
                Assert.That(player.Advance(first, .1875), Is.True);
                foreach (string name in new[] { "Shoulder.R", "UpperArm.R", "LowerArm.R" })
                    Assert.That(Quaternion.Angle(Bone(actor, name).localRotation, Bone(control, name).localRotation),
                        Is.LessThan(.1f), name);
                Assert.That(player.Cancel(first), Is.True);
                Assert.That(player.SampleLocomotionSpeed(4, .25, .125), Is.True);
                Assert.That(player.ActionLayerWeight, Is.EqualTo(.5f).Within(.001f));
                var mid = shoulder.localRotation;
                Assert.That(Quaternion.Angle(gait, mid), Is.GreaterThan(1));
                Assert.That(Quaternion.Angle(target, mid), Is.GreaterThan(1));
                long next = player.StartMaskedAction(punch, mask, .75f);
                Assert.That(Quaternion.Angle(mid, shoulder.localRotation), Is.LessThan(.1f));
                Assert.That(player.Advance(first, 1), Is.False);
                Assert.That(player.Advance(next, .125), Is.True);
                Assert.That(player.ActionLayerWeight, Is.EqualTo(.75f).Within(.001f));
                Assert.That(Vector3.Distance(footPose, foot.position), Is.LessThan(.0001f));
                player.enabled = false;
                Assert.That(animator.hasBoundPlayables, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(actor);
                Object.DestroyImmediate(control);
            }
        }

        [Test]
        public void CharacterFades_ReenterDuringRecoveryAndRejectStaleTicks()
        {
            var actor = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(CharacterFolder + "PF_RobotExpressive.prefab"));
            try
            {
                var animator = actor.GetComponent<Animator>();
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var player = actor.GetComponent<CharacterActionPlayer>();
                var punch = AssetDatabase.LoadAssetAtPath<ActionClipDefinition>(CharacterFolder + "SO_Punch.asset");
                var arm = actor.GetComponentsInChildren<Transform>().Single(t => t.name == "UpperArm.R");
                player.ConfigureTransitions(.125f, .25f, .2f);
                Assert.Throws<System.ArgumentException>(() => player.ConfigureTransitions(0, float.NaN, 1));
                Assert.That(player.SampleLocomotionSpeed(3, .3), Is.True);
                var gait = arm.localRotation;
                for (int i = 0; i < 12; i++)
                {
                    var current = arm.localRotation;
                    long id = player.StartAction(punch);
                    Assert.That(Quaternion.Angle(current, arm.localRotation), Is.LessThan(.1f));
                    Assert.That(player.Advance(id, .04), Is.True);
                    var interrupted = arm.localRotation;
                    Assert.That(player.Cancel(id), Is.True);
                    Assert.That(player.Advance(id, 1), Is.False);
                    Assert.That(Quaternion.Angle(interrupted, arm.localRotation), Is.LessThan(.1f));
                    Assert.That(player.SampleLocomotionSpeed(3, .3, .03), Is.True);
                }
                Assert.That(player.SampleLocomotionSpeed(3, .3, .21), Is.True);
                Assert.That(Quaternion.Angle(gait, arm.localRotation), Is.LessThan(.1f));
                long last = player.StartAction(punch);
                Assert.That(player.Advance(last, punch.Duration), Is.True);
                Assert.That(Quaternion.Angle(gait, arm.localRotation), Is.GreaterThan(1));
                Assert.That(player.SampleLocomotionSpeed(3, .3, .25), Is.True);
                Assert.That(Quaternion.Angle(gait, arm.localRotation), Is.LessThan(.1f));
                player.StartAction(punch);
                player.enabled = false;
                Assert.That(animator.hasBoundPlayables, Is.False);
            }
            finally { Object.DestroyImmediate(actor); }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AuthoredActions_WhenChained_RestoreLocomotionAfterLastAction(bool cancel) =>
            AssertChainedActionRestores(cancel, -1f);


        [TestCase(false, 1f)]
        [TestCase(true, 3f)]
        public void SpeedSamples_WhenChained_RestoreLocomotionAfterLastAction(bool cancel, float speed) =>
            AssertChainedActionRestores(cancel, speed);

        private static void AssertChainedActionRestores(bool cancel, float speed)
        {
            var actor = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(CharacterFolder + "PF_RobotExpressive.prefab"));
            try
            {
                actor.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var player = actor.GetComponent<CharacterActionPlayer>();
                var arm = actor.GetComponentsInChildren<Transform>().Single(t => t.name == "UpperArm.R");
                var punch = AssetDatabase.LoadAssetAtPath<ActionClipDefinition>(CharacterFolder + "SO_Punch.asset");
                var jab = AssetDatabase.LoadAssetAtPath<ActionClipDefinition>(CharacterFolder + "SO_QuickJab.asset");
                Assert.That(speed < 0 ? player.SampleLocomotion(.6f, .25) : player.SampleLocomotionSpeed(speed, .25), Is.True);
                var pose = arm.localRotation;
                long second = 0;
                var cues = new System.Collections.Generic.List<string>();
                player.Marker += (_, cue) => cues.Add(cue);
                long first = player.StartAction(punch);
                player.Finished += result => { if (result.Id == first) second = player.StartAction(jab); };
                Assert.That(player.Advance(first, punch.Duration), Is.True);
                Assert.That(second, Is.GreaterThan(first));
                Assert.That(player.Advance(first, 1), Is.False);
                Assert.That(player.SampleLocomotion(.1f, 0), Is.False);
                Assert.That(player.Advance(second, jab.Duration * .6), Is.True);
                Assert.That(Quaternion.Angle(pose, arm.localRotation), Is.GreaterThan(1));
                CollectionAssert.AreEqual(new[] { "punch", "jab" }, cues);
                Assert.That(cancel ? player.Cancel(second) : player.Advance(second, jab.Duration), Is.True);
                Assert.That(Quaternion.Angle(pose, arm.localRotation), Is.LessThan(.1f));
            }
            finally { Object.DestroyImmediate(actor); }
        }

        [Test]
        public void MarkedClips_WhenLoopingSeekingAndInterrupted_OnlyCurrentTargetEmits()
        {
            var actor = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Model));
            try
            {
                var animator = actor.GetComponent<Animator>();
                animator.applyRootMotion = false;
                var clips = AssetDatabase.LoadAllAssetsAtPath(Model).OfType<AnimationClip>();
                var walk = clips.Single(c => c.name == "Walking");
                var punch = clips.Single(c => c.name == "Punch");
                using var playback = new MarkedClipPlayer(animator);
                var cues = new System.Collections.Generic.List<string>();
                var old = playback.Play(walk, 0, new[] { (.5d,"step"), (1d,"wrap") });
                Assert.That(playback.Advance(old, walk.length * 2.25f, cues), Is.True);
                CollectionAssert.AreEqual(new[] { "step","wrap","step","wrap" }, cues);
                cues.Clear();
                Assert.That(playback.Seek(old, .8), Is.True);
                Assert.That(playback.Advance(old, walk.length * .3f, cues), Is.True);
                CollectionAssert.AreEqual(new[] { "wrap" }, cues);
                var replay = playback.Play(walk, 1, new[] { (.1d,"replay") });
                Assert.That(playback.Advance(old, 1, cues), Is.False);
                Assert.That(playback.Advance(replay, walk.length * .2f, cues), Is.True);
                var attack = playback.Play(punch, 1, new[] { (.2d,"strike") });
                Assert.That(playback.Seek(replay, .9), Is.False);
                Assert.That(playback.Advance(attack, punch.length, cues), Is.True);
                CollectionAssert.AreEqual(new[] { "wrap","replay","strike" }, cues);
            }
            finally { Object.DestroyImmediate(actor); }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void InterruptedPunch_WhenRestarted_RejectsOldCommandsWithoutChangingNewPose(bool deactivateActor)
        {
            var actor = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Model));
            try
            {
                var animator = actor.GetComponent<Animator>();
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var arm = actor.GetComponentsInChildren<Transform>().Single(t => t.name == "UpperArm.R");
                var binding = actor.AddComponent<ActionKineVanceBinding>();
                var punch = AssetDatabase.LoadAllAssetsAtPath(Model).OfType<AnimationClip>()
                    .Single(c => c.name == "Punch");
                var rates = new[] { (0d, 1d), (1d, 1d) };
                var markers = new[] { (1d, "end") };
                long oldId = binding.StartOrReplace(punch, punch.length, 0, 1, rates, markers).Snapshot.Id;
                Assert.That(binding.TryAdvance(oldId, punch.length / 4d, out var partial), Is.True);
                Assert.That(partial.Markers.IsEmpty, Is.True);
                if (deactivateActor)
                    actor.SetActive(false);
                else
                {
                    Assert.That(binding.TryCancel(oldId, out var cancelled), Is.True);
                    Assert.That(cancelled.Id, Is.EqualTo(oldId));
                }
                Assert.That(binding.Current.Status, Is.EqualTo(ActionClock.State.Cancelled));
                Assert.That(animator.hasBoundPlayables, Is.False);
                Assert.That(binding.TryCancel(oldId, out _), Is.False);

                if (deactivateActor)
                    actor.SetActive(true);
                long nextId = binding.StartOrReplace(punch, punch.length, 0, 1, rates, markers).Snapshot.Id;
                Assert.That(nextId, Is.GreaterThan(oldId));
                Assert.That(binding.TryAdvance(nextId, punch.length / 2d, out _), Is.True);
                var pose = arm.localRotation;
                Assert.That(binding.TryAdvance(oldId, punch.length, out var stale), Is.False);
                Assert.That(stale.Markers.IsEmpty, Is.True);
                Assert.That(binding.TryCancel(oldId, out _), Is.False);
                Assert.That(binding.Current.Id, Is.EqualTo(nextId));
                Assert.That(binding.Current.Progress, Is.EqualTo(0.5d).Within(1e-6));
                Assert.That(Quaternion.Angle(pose, arm.localRotation), Is.LessThan(0.1f));
                Assert.That(binding.TryAdvance(nextId, punch.length, out var completed), Is.True);
                Assert.That(completed.Snapshot.Status, Is.EqualTo(ActionClock.State.Completed));
                Assert.That(completed.Markers.Length, Is.EqualTo(1));
                Assert.That(completed.Markers[0].Id, Is.EqualTo("end"));
            }
            finally
            {
                Object.DestroyImmediate(actor);
            }
        }

        [Test]
        public void ImportedRig_WhenLocomotionYieldsToPunch_SamplesBonesAndCompletesOnce()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Model);
            Assert.That(prefab, Is.Not.Null);
            var clips = AssetDatabase.LoadAllAssetsAtPath(Model).OfType<AnimationClip>().ToArray();
            var walk = clips.Single(c => c.name == "Walking");
            var run = clips.Single(c => c.name == "Running");
            var punch = clips.Single(c => c.name == "Punch");
            Assert.That(walk.isLooping && run.isLooping, Is.True);
            Assert.That(punch.isLooping, Is.False);
            Assert.That(punch.events, Is.Empty);
            var actor = Object.Instantiate(prefab);
            try
            {
                var animator = actor.GetComponent<Animator>();
                Assert.That(animator, Is.Not.Null);
                Assert.That(animator.avatar && animator.avatar.isValid, Is.True);
                Assert.That(animator.runtimeAnimatorController, Is.Null);
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var arm = actor.GetComponentsInChildren<Transform>().Single(t => t.name == "UpperArm.R");
                using (var movement = new ClipPlayback(animator))
                {
                    var gait = new GaitCycle(0.1, 0.65, 0.7, 0.22);
                    movement.SetSpeedBlend(walk, run, 1f, 3f, 2f);
                    movement.SampleSpeedBlendPhase(gait, gait, 0.25);
                    var savedPose = arm.localRotation;
                    movement.Stop();
                    var binding = actor.AddComponent<ActionKineVanceBinding>();
                    var start = binding.StartOrReplace(punch, punch.length, 0, 1,
                        new[] { (0d, 1d), (1d, 1d) }, new[] { (1d, "end") });
                    var id = start.Snapshot.Id;
                    var first = arm.localRotation;
                    float maxChange = 0f;
                    for (int i = 0; i < 8; i++)
                    {
                        Assert.That(binding.TryAdvance(id, punch.length / 8d, out var update), Is.True);
                        maxChange = Mathf.Max(maxChange, Quaternion.Angle(first, arm.localRotation));
                        Assert.That(update.Markers.Length, Is.EqualTo(i == 7 ? 1 : 0));
                    }
                    Assert.That(maxChange, Is.GreaterThan(1f));
                    Assert.That(binding.Current.Status, Is.EqualTo(ActionClock.State.Completed));
                    Assert.That(binding.TryAdvance(id, 0, out _), Is.False);
                    binding.enabled = false;
                    movement.SetSpeedBlend(walk, run, 1f, 3f, 2f);
                    movement.SampleSpeedBlendPhase(gait, gait, 0.25);
                    Assert.That(Quaternion.Angle(savedPose, arm.localRotation), Is.LessThan(0.1f));
                }
            }
            finally
            {
                Object.DestroyImmediate(actor);
            }
        }
    }
}
#endif

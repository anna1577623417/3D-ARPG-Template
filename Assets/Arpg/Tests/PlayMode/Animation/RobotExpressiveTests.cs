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

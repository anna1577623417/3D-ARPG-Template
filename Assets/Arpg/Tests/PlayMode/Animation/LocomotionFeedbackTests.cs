#if UNITY_EDITOR
using Arpg.Integration.ActionAnimation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Arpg.Tests.Animation
{
    public sealed class LocomotionFeedbackTests
    {
        [TestCase(1, TestName = "Locomotion_WhenReversedAfterFirstBlockedTick_ResumesFromActualSpeed")]
        [TestCase(5, TestName = "Locomotion_WhenReversedAfterFiveBlockedTicks_ResumesFromActualSpeed")]
        [TestCase(15, TestName = "Locomotion_WhenReversedAfterFifteenBlockedTicks_ResumesFromActualSpeed")]
        public void Locomotion_WhenBlockedAndReversed_UsesActualDisplacement(int blockedTicks)
        {
            const float delta = 1f / 30;
            const float runSpeed = 4f;
            const double referencePhase = .25;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Arpg/Content/Characters/RobotExpressive/PF_RobotExpressive.prefab");
            Assert.That(prefab, Is.Not.Null);
            var actor = Object.Instantiate(prefab);
            var reference = Object.Instantiate(prefab);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                var origin = new Vector3(200, 30, 200);
                floor.transform.position = origin + new Vector3(0, -.5f, 0);
                floor.transform.localScale = new Vector3(12, 1, 12);
                wall.transform.position = origin + new Vector3(0, 1, 1.75f);
                wall.transform.localScale = new Vector3(4, 2, .5f);
                actor.transform.position = origin + .05f * Vector3.up;
                reference.transform.position = origin + 20 * Vector3.right;
                var controller = actor.AddComponent<CharacterController>();
                controller.height = 1.8f;
                controller.center = .9f * Vector3.up;
                controller.radius = .27f;
                controller.minMoveDistance = 0;
                var animator = actor.GetComponent<Animator>();
                var referenceAnimator = reference.GetComponent<Animator>();
                animator.cullingMode = referenceAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.applyRootMotion = referenceAnimator.applyRootMotion = false;
                var player = actor.GetComponent<CharacterActionPlayer>();
                var referencePlayer = reference.GetComponent<CharacterActionPlayer>();
                var bones = actor.GetComponentsInChildren<Transform>();
                var referenceBones = reference.GetComponentsInChildren<Transform>();
                Assert.That(referenceBones.Length, Is.EqualTo(bones.Length));

                float PoseError()
                {
                    float error = 0;
                    for (int i = 1; i < bones.Length; i++)
                        error = Mathf.Max(error, Quaternion.Angle(bones[i].localRotation, referenceBones[i].localRotation));
                    return error;
                }

                Physics.SyncTransforms();
                double phase = referencePhase;
                int tick = 0;
                (float Speed, CollisionFlags Flags) Step(float intent, string stage)
                {
                    var before = actor.transform.position;
                    Vector3 planned = Vector3.forward * (intent * delta) - .05f * Vector3.up;
                    var flags = controller.Move(planned);
                    var actual = actor.transform.position - before;
                    float actualSpeed = new Vector2(actual.x, actual.z).magnitude / delta;
                    phase = (phase + actualSpeed * delta / 3.2) % 1;
                    var afterMove = actor.transform.position;
                    Assert.That(player.SampleLocomotionSpeed(actualSpeed, phase, delta), Is.True);
                    Assert.That(Vector3.Distance(actor.transform.position, afterMove), Is.LessThan(.0001f),
                        "Evaluating KV must not introduce a second root move.");
                    Assert.That((flags & CollisionFlags.Below) != 0, Is.True);
                    Debug.Log(System.FormattableString.Invariant(
                        $"LOCOMOTION_TICK,{blockedTicks},{++tick},{stage},{intent:F3},{planned.z:F5},{actual.z:F5},{actualSpeed:F3},{phase:F5},{flags}"));
                    return (actualSpeed, flags);
                }

                Assert.That(Step(0, "Idle").Speed, Is.LessThan(.01f));
                Assert.That(Step(runSpeed, "Start").Speed, Is.EqualTo(runSpeed).Within(.01f));
                bool stopped = false;
                for (int i = 0; i < 30; i++)
                {
                    var move = Step(runSpeed, "Approach");
                    if ((move.Flags & CollisionFlags.Sides) == 0 || move.Speed >= .01f)
                        continue;
                    stopped = true;
                    break;
                }
                Assert.That(stopped, Is.True, "Expected a real wall stop while input was still forward.");
                double stoppedPhase = phase;
                for (int i = 1; i < blockedTicks; i++)
                    Assert.That(Step(runSpeed, "Blocked").Speed, Is.LessThan(.01f));
                Assert.That(phase, Is.EqualTo(stoppedPhase).Within(.005));
                Assert.That(referencePlayer.SampleLocomotionSpeed(0, phase), Is.True);
                Assert.That(PoseError(), Is.LessThan(.5f), "A stopped actor should use the idle pose at this phase.");
                Assert.That(referencePlayer.SampleLocomotionSpeed(runSpeed, phase), Is.True);
                Assert.That(PoseError(), Is.GreaterThan(5f), "The planned-speed pose must differ from the idle pose.");

                float previousZ = actor.transform.position.z;
                actor.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                var restart = Step(-runSpeed, "Reverse");
                Assert.That(restart.Speed, Is.EqualTo(runSpeed).Within(.01f));
                Assert.That(actor.transform.position.z, Is.LessThan(previousZ - .12f));
                Assert.That(Vector3.Dot(actor.transform.forward, Vector3.back), Is.GreaterThan(.999f));
                Assert.That(referencePlayer.SampleLocomotionSpeed(runSpeed, phase), Is.True);
                Assert.That(PoseError(), Is.LessThan(.5f), "The first reverse tick should already use the run pose.");
            }
            finally
            {
                Object.DestroyImmediate(actor);
                Object.DestroyImmediate(reference);
                Object.DestroyImmediate(floor);
                Object.DestroyImmediate(wall);
            }
        }
    }
}
#endif

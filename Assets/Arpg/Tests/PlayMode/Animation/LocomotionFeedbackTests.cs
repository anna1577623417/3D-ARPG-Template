#if UNITY_EDITOR
using Arpg.Integration.ActionAnimation;
using NUnit.Framework;
using Arpg.Presentation.Animation;
using Arpg.Sandbox.Animation;
using Foot = Arpg.Sandbox.Animation.LocomotionRoute.Foot;
using Stage = Arpg.Sandbox.Animation.LocomotionRoute.Stage;
using UnityEditor;
using UnityEngine;

namespace Arpg.Tests.Animation
{
    public sealed class LocomotionFeedbackTests
    {
        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        public void BorrowedRoute_UsesLatestStepOnceAndKeepsActor(bool cancel, bool chain)
        {
            const string root = "Assets/Arpg/Content/Characters/RobotExpressive/";
            var actor = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(root + "PF_RobotExpressive.prefab"));
            try
            {
                actor.transform.position = Vector3.up * 80;
                var motor = actor.AddComponent<CharacterController>();
                var player = actor.GetComponent<CharacterActionPlayer>();
                var punch = AssetDatabase.LoadAssetAtPath<ActionClipDefinition>(root + "SO_Punch.asset");
                var route = new LocomotionRoute((_, _, _) => false);
                route.Select(true, 0, 0, Foot.Left, false);
                int done = 0;
                player.Finished += _ => done++;
                using (var session = new CharacterPreview(player, punch, punch, null, 4, .25))
                {
                    Assert.IsTrue(session.Punch(chain));
                    route.Move(motor, 0, Vector3.forward * .1f, .1f, 1);
                    session.StepRoute(0, route, .1);
                    Assert.Throws<System.InvalidOperationException>(() => session.StepRoute(0, route, .1));
                    route.Move(motor, 1, Vector3.zero, .1f, 1);
                    session.StepRoute(1, route, cancel ? .1 : 1);
                    if (cancel) Assert.IsTrue(session.Cancel());
                    if (chain)
                    {
                        Assert.AreEqual(1, done);
                        Assert.IsFalse(session.Punch(false));
                        route.Move(motor, 2, Vector3.back * .2f, .1f, 1);
                        var position = actor.transform.position;
                        session.StepRoute(2, route, 1);
                        Assert.AreEqual(position, actor.transform.position);
                    }
                    Assert.AreEqual(chain ? 2 : 1, done);
                    Assert.AreEqual("Gait", session.Motion);
                    Assert.AreEqual(route.Phase, session.Phase, 1e-6);
                    Assert.AreEqual(route.Speed, session.Speed);
                }
                Assert.IsTrue(actor.activeSelf);
            }
            finally { Object.DestroyImmediate(actor); }
        }

        [Test]
        public void SupportCentersAlignAcrossWrap()
        {
            Assert.That(LocomotionRoute.AlignSupport(.95, .5, .2), Is.EqualTo(.10).Within(1e-6));
            Assert.That(LocomotionRoute.AlignSupport(0, .2, .5), Is.EqualTo(.85).Within(1e-6));
        }

        [Test]
        public void StrideUsesProjectedDistanceOnBothDiagonals()
        {
            foreach (int sign in new[] { -1, 1 })
            {
                var walk = new Vector3(sign, 0, 1);
                Assert.That(LocomotionRoute.BlendedStride(Vector3.forward * 3, walk, 1, walk),
                    Is.EqualTo(Mathf.Sqrt(2)).Within(.00001));
                Assert.That(LocomotionRoute.BlendedStride(Vector3.forward * 3, walk, .5f, Vector3.forward),
                    Is.EqualTo(2).Within(.00001));
            }
        }

        [Test]
        public void StopEntryLimitsDistanceWithoutJumpingToRest()
        {
            Assert.IsFalse(LocomotionRoute.BrakingEntry(5, 5, 1.58f, 1));
            Assert.IsFalse(LocomotionRoute.BrakingEntry(5, .1f, .05f, 1));
            Assert.IsTrue(LocomotionRoute.BrakingEntry(5, 4, .6f, 1));
        }

        [Test]
        public void ClearanceLimitsPresentationOnly()
        {
            Assert.That(LocomotionRoute.VisualDrop(.025f, .0564f), Is.EqualTo(.025f));
            Assert.That(LocomotionRoute.VisualDrop(.15f, .0564f), Is.EqualTo(.0564f));
            Assert.That(LocomotionRoute.VisualDrop(-.01f, .0564f), Is.Zero);
        }

        [Test]
        public void RunCurve_ClosesPoseAndTangentWithoutChangingSourceOrInterior()
        {
            float[] original = { 1, 2, 3, 5, 7, 6, 5, 4, 3 };
            var curve = LocomotionRoute.CycleCurve(original, 30);
            Assert.That(curve.Evaluate(0), Is.EqualTo(2));
            Assert.That(curve.Evaluate(8f / 30), Is.EqualTo(curve.Evaluate(0)));
            Assert.That(curve[0].outTangent, Is.EqualTo(curve[8].inTangent));
            Assert.That(curve.Evaluate(4f / 30), Is.EqualTo(7).Within(.0001));
            CollectionAssert.AreEqual(new float[] { 1, 2, 3, 5, 7, 6, 5, 4, 3 }, original);
        }

        [Test]
        public void MatchEntry_PrefersSameSwingDirectionAndChecksBothFeet()
        {
            Quaternion[] Pose(float degrees)
            {
                var pose = new Quaternion[6];
                for (int i = 0; i < 6; i++) pose[i] = Quaternion.identity;
                pose[5] = Quaternion.Euler(degrees, 0, 0);
                return pose;
            }
            var current = Pose(0);
            var previous = Pose(-15);
            Assert.That(LocomotionRoute.LegCost(previous, current, previous, current), Is.Zero);
            Assert.That(LocomotionRoute.LegCost(previous, current, Pose(15), current), Is.GreaterThan(800));
            var wrongLeft = Pose(0);
            wrongLeft[0] = Quaternion.Euler(80, 0, 0);
            Assert.That(LocomotionRoute.LegCost(previous, current, previous, wrongLeft), Is.GreaterThan(6000));
        }

        [Test]
        public void MatchEntry_ReanchorsOnlyOnceAndAddsTheNextResolvedStep()
        {
            var route = new LocomotionRoute((_, _, foot) => foot == Foot.Left);
            route.Select(true, 90, 0, Foot.Unknown, false);
            Assert.Throws<System.ArgumentException>(() => route.MatchEntry(Foot.Right, 0));
            Assert.That(route.Variant, Is.EqualTo(Foot.Left));
            route.Select(true, 90, 90, Foot.Unknown, true);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => route.MatchEntry(Foot.Unknown, double.NaN));
            route.MatchEntry(Foot.Unknown, .875);
            var actor = new GameObject("Phase anchor");
            try
            {
                actor.transform.position = Vector3.up * 80;
                route.Move(actor.AddComponent<CharacterController>(), 0, .5f * Vector3.forward, .1f, 2);
                route.Select(true, 90, 90, Foot.Left, false);
                Assert.Throws<System.InvalidOperationException>(() => route.MatchEntry(Foot.Unknown, 0));
                Assert.That(route.Phase, Is.EqualTo(.125).Within(.0001));
            }
            finally { Object.DestroyImmediate(actor); }
        }

        [TestCase(90, true)]
        [TestCase(-90, false)]
        [TestCase(180, true)]
        [TestCase(-180, false)]
        [TestCase(90, false)]
        [TestCase(-90, true)]
        [TestCase(180, false)]
        [TestCase(-180, true)]
        public void Route_SeparatesStandingAndMovingTurns(int degrees, bool left)
        {
            var route = new LocomotionRoute((_, _, _) => true);
            var foot = left ? Foot.Left : Foot.Right;
            route.Select(true, degrees, 0, foot, false);
            Assert.That(route.Current, Is.EqualTo(Stage.TurnStart));
            route.Select(true, degrees, degrees, foot, true);
            Assert.That(route.Current, Is.EqualTo(Stage.Travel));
            var body = new GameObject("Turning");
            try
            {
                body.transform.position = Vector3.up * 80;
                var motor = body.AddComponent<CharacterController>();
                route.Move(motor, 0, Vector3.forward * .1f, .02f, 2);
                route.Select(true, 2 * degrees, degrees, foot, false);
                Assert.That(route.Current, Is.EqualTo(Mathf.Abs(degrees) == 180 ? Stage.Reverse : Stage.Corner));
                Assert.That(route.Degrees, Is.EqualTo(degrees));
                Assert.That(route.Variant, Is.EqualTo(foot));
                int generation = route.Generation;
                for (int i = 0; i < 120; i++)
                    route.Select(true, 2 * degrees, degrees + degrees * i / 120f, Foot.Unknown, false);
                Assert.That(route.Generation, Is.EqualTo(generation));
                route.Select(true, 2 * degrees, 2 * degrees, foot, true);
                Assert.That(route.Current, Is.EqualTo(Stage.Travel));
            }
            finally { Object.DestroyImmediate(body); }
        }

        [TestCase(1)]
        [TestCase(5)]
        [TestCase(9)]
        public void Route_StopCanBeInterruptedBeforeTheLastFrame(int restart)
        {
            var body = new GameObject("Restart");
            try
            {
                body.transform.position = Vector3.up * 80;
                var motor = body.AddComponent<CharacterController>();
                var route = new LocomotionRoute((_, _, _) => true);
                route.Select(true, 0, 0, Foot.Left, false);
                Assert.That(route.Current, Is.EqualTo(Stage.Start));
                route.Move(motor, 0, Vector3.forward * .25f, .05f, 2);
                for (int i = 1; i <= restart; i++)
                {
                    route.Select(false, 0, 0, Foot.Right, false);
                    Assert.That(route.Current, Is.EqualTo(Stage.Stop));
                    route.Move(motor, i, i < 8 ? Vector3.forward * .1f : Vector3.zero, .05f, 2);
                }
                int generation = route.Generation;
                route.Select(true, 0, 0, Foot.Left, false);
                Assert.That(route.Current, Is.EqualTo(restart < 8 ? Stage.Travel : Stage.Start));
                Assert.That(route.Generation, Is.EqualTo(generation + 1));
                route.Select(true, 0, 0, Foot.Right, false);
                Assert.That(route.Generation, Is.EqualTo(generation + 1));
            }
            finally { Object.DestroyImmediate(body); }
        }

        [Test]
        public void Route_MissingVariantsAndShortPressDoNotTrapTheActor()
        {
            var route = new LocomotionRoute((stage, _, foot) => stage == Stage.Start && foot == Foot.Right);
            route.Select(true, 0, 0, Foot.Left, false);
            Assert.That(route.Variant, Is.EqualTo(Foot.Right));
            Assert.IsTrue(route.Fallback);
            route.Select(false, 0, 0, Foot.Unknown, false);
            Assert.That(route.Current, Is.EqualTo(Stage.Idle));
            route.Select(true, 180, 0, Foot.Unknown, false);
            Assert.That(route.Current, Is.EqualTo(Stage.Travel));
            Assert.IsTrue(route.Fallback);
            Assert.That(route.Degrees, Is.Zero);
        }

        [Test]
        public void Route_BlendsBothSidesAcrossWrapAndRejectsRepeatedReceipts()
        {
            var body = new GameObject("Stride", typeof(Animator), typeof(CharacterController));
            try
            {
                body.transform.position = Vector3.up * 80;
                var motor = body.GetComponent<CharacterController>();
                var route = new LocomotionRoute((_, _, _) => true);
                route.Select(true, 0, 0, Foot.Unknown, false);
                route.Select(true, 0, 0, Foot.Unknown, true);
                var playback = new ClipPlayback(body.GetComponent<Animator>());
                const string lab = "Assets/Arpg/Sandbox/AnimationLab/";
                AnimationClip Load(string name) => AssetDatabase.LoadAssetAtPath<AnimationClip>(lab + name);
                var left = Load("ANIM_MarkerRise.anim");
                var right = Load("ANIM_MarkerDrop.anim");
                var run = Object.Instantiate(left);
                try
                {
                    var samples = new[] { (-1f, left), (0f, run), (1f, right) };
                    var cycle = new GaitCycle(0, .5, .2, .7);
                    var cycles = new[] { cycle, cycle, cycle };
                    for (int i = 0; i < 5; i++)
                    {
                        route.Move(motor, i, Vector3.forward * .25f, .1f, 1);
                        route.SampleTravel(playback, samples, cycles, i % 2 == 0 ? -1 : 1, 1, 4);
                        Assert.That(playback.GetInputWeight(1), Is.EqualTo(.5f).Within(.001f));
                        Assert.That(playback.GetInputWeight(i % 2 == 0 ? 0 : 2), Is.EqualTo(.5f).Within(.001f));
                        Assert.That(route.Phase, Is.EqualTo((i + 1) * .25 % 1).Within(.001));
                    }
                    var before = body.transform.position;
                    Assert.Throws<System.InvalidOperationException>(() => route.Move(motor, 4, Vector3.right, .1f, 1));
                    Assert.That(body.transform.position, Is.EqualTo(before));
                    Assert.That(cycle.IsLeftSupporting(0), Is.True);
                    Assert.That(cycle.IsRightSupporting(.5), Is.True);
                }
                finally { playback.Dispose(); Object.DestroyImmediate(run); }
            }
            finally { Object.DestroyImmediate(body); }
        }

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

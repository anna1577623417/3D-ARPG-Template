using System;
using UnityEngine;
using Arpg.Presentation.Animation;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Arpg.PlayMode.Tests.Animation")]

namespace Arpg.Sandbox.Animation
{
    // One instance per actor. The host supplies absolute headings and ends each one-shot.
    internal sealed class LocomotionRoute
    {
        internal enum Stage { Idle, Start, Travel, Stop, TurnStart, Corner, Reverse, Blocked }
        internal enum Foot { Unknown, Left, Right }
        private readonly Func<Stage, int, Foot, bool> _available;
        private float _goal;
        private bool _held;
        private int _lastTick = -1;

        internal Stage Current { get; private set; }
        internal int Generation { get; private set; }
        internal int Degrees { get; private set; }
        internal Foot Variant { get; private set; }
        internal bool Fallback { get; private set; }
        internal double Phase { get; private set; }
        internal float Speed { get; private set; }
        internal Vector3 Actual { get; private set; }

        internal LocomotionRoute(Func<Stage, int, Foot, bool> available) =>
            _available = available ?? throw new ArgumentNullException(nameof(available));

        private void Enter(Stage stage, int degrees = 0, Foot foot = Foot.Unknown)
        {
            Fallback = false;
            if (stage is Stage.Start or Stage.Stop or Stage.TurnStart or Stage.Corner or Stage.Reverse)
            {
                // A default variant is not evidence of a foot contact.
                Foot first = foot == Foot.Unknown ? Foot.Left : foot;
                Foot other = first == Foot.Left ? Foot.Right : Foot.Left;
                if (_available(stage, degrees, first))
                    foot = first;
                else if (_available(stage, degrees, other))
                {
                    foot = other;
                    Fallback = true;
                }
                else
                {
                    stage = stage == Stage.Stop ? Stage.Idle : Stage.Travel;
                    Fallback = true;
                    foot = Foot.Unknown;
                    degrees = 0;
                }
            }
            Current = stage;
            Degrees = degrees;
            Variant = foot;
            Generation++;
        }

        // Screen right = 0 degrees, counterclockwise positive. Preserve the tie sign at 180.
        internal void Select(bool held, float heading, float facing, Foot foot, bool ended)
        {
            if (!float.IsFinite(heading) || !float.IsFinite(facing))
                throw new ArgumentOutOfRangeException(nameof(heading));
            bool pressed = held && !_held;
            _held = held;
            if (!held)
            {
                if (Current == Stage.Stop)
                {
                    if (ended) Enter(Stage.Idle);
                }
                else if (Current != Stage.Idle)
                    Enter(Speed > .1f ? Stage.Stop : Stage.Idle, 0, foot);
                return;
            }

            bool changed = Mathf.Abs(Mathf.DeltaAngle(_goal, heading)) > 5;
            if (!pressed && !changed)
            {
                if (ended && Current is Stage.Start or Stage.TurnStart or Stage.Corner or Stage.Reverse)
                    Enter(Stage.Travel);
                return;
            }

            _goal = heading;
            float turn = (heading - facing) % 360;
            if (turn > 180) turn -= 360;
            if (turn < -180) turn += 360;
            float angle = Mathf.Abs(turn);
            bool stopped = Speed <= .1f;
            if (angle >= 60)
            {
                bool reverse = angle >= 150;
                int degrees = (reverse ? 180 : 90) * (turn < 0 ? -1 : 1);
                Enter(stopped ? Stage.TurnStart : reverse ? Stage.Reverse : Stage.Corner, degrees, foot);
            }
            else if (stopped && Current != Stage.Start)
                Enter(Stage.Start, 0, foot);
            else if (Current != Stage.Travel && (Current != Stage.Start || ended))
                Enter(Stage.Travel);
        }

        // Samples are ordered left walk, run, right walk. Mirror the speed parameter
        // around the run sample so both sides converge to a single forward pose.
        internal void SampleTravel(ClipPlayback player, (float Speed, AnimationClip Clip)[] samples,
            GaitCycle[] cycles, float lateral, float walkSpeed, float runSpeed)
        {
            if (!(walkSpeed > 0 && runSpeed > walkSpeed) || !float.IsFinite(runSpeed)
                || !float.IsFinite(lateral) || samples == null || samples.Length != 3
                || samples[0].Speed != -1 || samples[1].Speed != 0 || samples[2].Speed != 1
                || cycles == null || cycles.Length != 3 || Array.Exists(cycles, c => c == null))
                throw new ArgumentException("Expected calibrated left, forward and right gait samples.");
            float bias = Mathf.Clamp(lateral, -1, 1) * (1 - Mathf.InverseLerp(walkSpeed, runSpeed, Speed));
            player.SetSpeedBlend(samples, bias);
            player.SampleSpeedBlendPhase(cycles, Phase);
        }

        // Call once per simulation tick. Vertical grounding does not advance the gait.
        internal CollisionFlags Move(CharacterController motor, int tick, Vector3 request, float dt, float stride)
        {
            if (tick <= _lastTick) throw new InvalidOperationException("Duplicate or stale movement tick.");
            if (!(dt > 0 && stride > 0) || !float.IsFinite(dt) || !float.IsFinite(stride)
                || !float.IsFinite(request.sqrMagnitude))
                throw new ArgumentOutOfRangeException(nameof(request));
            Vector3 before = motor.transform.position;
            var flags = motor.Move(request);
            _lastTick = tick;
            Actual = Vector3.ProjectOnPlane(motor.transform.position - before, Vector3.up);
            request.y = 0;
            Speed = Actual.magnitude / dt;
            Phase = (Phase + Actual.magnitude / stride) % 1;
            if ((flags & CollisionFlags.Sides) != 0 && request.sqrMagnitude > 1e-6f &&
                Vector3.Dot(Actual, request) < .25f * request.sqrMagnitude)
            {
                if (Current != Stage.Blocked) Enter(Stage.Blocked);
            }
            else if (Current == Stage.Blocked && _held && Speed > .1f)
                Enter(Stage.Travel);
            return flags;
        }
    }
}

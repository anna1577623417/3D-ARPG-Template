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
        internal int LastTick => _lastTick;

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

        // Keep the two contact centres aligned when stance durations differ.
        internal static double AlignSupport(double strike, double duration, double referenceDuration)
        {
            if (!(strike >= 0 && strike < 1 && duration > 0 && duration <= 1 &&
                  referenceDuration > 0 && referenceDuration <= 1))
                throw new ArgumentOutOfRangeException(nameof(duration));
            double phase = strike + (duration - referenceDuration) * .5;
            return phase - Math.Floor(phase);
        }

        // Estimate advance along the requested direction, including the sideways component.
        internal static float BlendedStride(Vector3 run, Vector3 walk, float weight, Vector3 direction)
        {
            var axis = Vector3.ProjectOnPlane(direction, Vector3.up).normalized;
            float stride = Vector3.Dot(Vector3.Lerp(run, walk, weight), axis);
            if (!(weight >= 0 && weight <= 1 && stride > 0 && float.IsFinite(stride)))
                throw new ArgumentException("Expected a forward projected stride.");
            return stride;
        }

        // Reject long pre-roll as well as a cut into an already stopped pose.
        internal static bool BrakingEntry(float speed, float entrySpeed, float remaining, float budget)
        {
            return speed > 0 && float.IsFinite(speed) && entrySpeed >= .75f * speed &&
                entrySpeed <= 1.25f * speed && budget > 0 && float.IsFinite(budget) &&
                remaining > 0 && remaining <= budget;
        }

        // Grounded sandbox only. Never lower the visual below the measured clearance.
        internal static float VisualDrop(float clearance, float calibration)
        {
            if (!float.IsFinite(clearance) || !float.IsFinite(calibration) || calibration < 0)
                throw new ArgumentOutOfRangeException(nameof(calibration));
            return Mathf.Clamp(clearance, 0, calibration);
        }

        // Work on a sampled copy. The last key represents the same instant as the first.
        // Quaternion channels must be hemisphere-aligned before component interpolation.
        internal static AnimationCurve CycleCurve(float[] samples, float fps)
        {
            if (samples == null || samples.Length < 5 || !(fps > 0) || !float.IsFinite(fps))
                throw new ArgumentException("Expected one sampled cycle and its closing key.");
            int last = samples.Length - 1;
            float[] values = (float[])samples.Clone();
            float halfGap = (samples[last] - samples[0]) * .5f;
            int width = Math.Min(3, last / 2);
            for (int i = 0; i < width; i++)
            {
                float correction = halfGap * (1 - Mathf.SmoothStep(0, 1, (float)i / width));
                values[i] += correction;
                values[last - i] -= correction;
            }
            values[last] = values[0];
            var keys = new Keyframe[last + 1];
            for (int i = 0; i <= last; i++)
            {
                float slope = (values[(i + 1) % last] - values[(i + last - 1) % last]) * fps * .5f;
                keys[i] = new Keyframe(i / fps, values[i], slope, slope);
            }
            return new AnimationCurve(keys);
        }

        // Compare both legs at the shared boundary and their last local angular steps.
        // Candidates are sampled at the same interval as the actor by the sandbox host.
        internal static float LegCost(ReadOnlySpan<Quaternion> previous, ReadOnlySpan<Quaternion> current,
            ReadOnlySpan<Quaternion> candidatePrevious, ReadOnlySpan<Quaternion> candidate)
        {
            if (previous.Length != 6 || current.Length != 6 || candidatePrevious.Length != 6 || candidate.Length != 6)
                throw new ArgumentException("Expected both thighs, shins and feet.");
            float cost = 0;
            for (int i = 0; i < 6; i++)
            {
                float pose = Quaternion.Angle(current[i], candidate[i]);
                float step = Quaternion.Angle(Quaternion.Inverse(previous[i]) * current[i],
                    Quaternion.Inverse(candidatePrevious[i]) * candidate[i]);
                cost += pose * pose + step * step;
            }
            return cost;
        }

        private int _matchedGeneration = -1;

        // Called once on a cut, before Move applies the next resolved displacement.
        internal void MatchEntry(Foot variant, double phase)
        {
            if (_matchedGeneration == Generation || Current is Stage.Idle or Stage.Blocked)
                throw new InvalidOperationException("No new transition to match.");
            if (Current == Stage.Travel)
            {
                if (!(phase >= 0 && phase < 1))
                    throw new ArgumentOutOfRangeException(nameof(phase));
                Phase = phase;
            }
            else
            {
                if (variant == Foot.Unknown || !_available(Current, Degrees, variant))
                    throw new ArgumentException("The matched variant must be present.");
                Variant = variant;
            }
            _matchedGeneration = Generation;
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

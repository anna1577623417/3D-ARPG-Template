using System;
using System.Collections.Generic;
using Arpg.Gameplay.Action;
using Arpg.Presentation.Animation;
using UnityEngine;

namespace Arpg.Integration.ActionAnimation
{
    /// <summary>Character-facing owner for a single active action. Drive Advance from the gameplay clock.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ActionKineVanceBinding))]
    public sealed class CharacterActionPlayer : MonoBehaviour
    {
        private ActionKineVanceBinding _binding;
        [SerializeField] private AnimationClip _walk;
        [SerializeField] private AnimationClip _run;
        [Serializable]
        private struct GaitSample
        {
            public float Speed;
            public AnimationClip Clip;
            [Range(0, 1)] public float LeftStrike, RightStrike, LeftToeOff, RightToeOff;
        }

        [SerializeField] private GaitSample[] _gaitSamples;
        private (float Speed, AnimationClip Clip)[] _samples;
        private GaitCycle[] _cycles;
        private float _enterSeconds;
        private float _completeSeconds;
        private float _cancelSeconds;
        private bool _moving;
        private bool _masked;
        private bool _usingSpeed;
        private static readonly GaitCycle NormalizedCycle = new GaitCycle(0, 0.5, 0.6, 0.1);
        private ClipPlayback _playback;
        private double _phase;
        private float _movementInput;
        private bool _resumeMovement;
        private long _activeId;
        private bool _deliveringCompletion;
        private long _publishingId;

        public float ActionLayerWeight => _playback?.LayerWeight ?? 0;
        public event Action<long, string> Marker;
        public event Action<ActionClock.Snapshot> Finished;

        private void OnEnable()
        {
            _binding = GetComponent<ActionKineVanceBinding>();
            _binding.BindingDisabled += HandleShutdown;
        }

        private void OnValidate() => _samples = null;

        /// <summary>All durations default to zero for immediate handoffs.</summary>
        public void ConfigureTransitions(float enter, float complete, float cancel)
        {
            static bool Valid(float value) => value >= 0 && !float.IsInfinity(value);
            if (!Valid(enter) || !Valid(complete) || !Valid(cancel))
                throw new ArgumentException("Transition durations must be finite and non-negative.");
            _enterSeconds = enter;
            _completeSeconds = complete;
            _cancelSeconds = cancel;
        }

        // Absolute samples snap to the requested gait. Clock-driven callers supply deltaSeconds.
        public bool SampleLocomotion(float blend, double phase) => SampleMovement(blend, phase, false, null);

        public bool SampleLocomotion(float blend, double phase, double deltaSeconds) =>
            SampleMovement(blend, phase, false, deltaSeconds);

        public bool SampleLocomotionSpeed(float metresPerSecond, double phase) =>
            SampleMovement(metresPerSecond, phase, true, null);

        public bool SampleLocomotionSpeed(float metresPerSecond, double phase, double deltaSeconds) =>
            SampleMovement(metresPerSecond, phase, true, deltaSeconds);

        private bool SampleMovement(float value, double phase, bool useSpeed, double? deltaSeconds)
        {
            if (!isActiveAndEnabled || !_binding.isActiveAndEnabled || (_activeId != 0 && !_masked))
                return false;
            if (deltaSeconds.HasValue && (!(deltaSeconds.Value >= 0) || double.IsInfinity(deltaSeconds.Value)))
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds));
            if (double.IsInfinity(phase) || double.IsNaN(phase))
                throw new ArgumentOutOfRangeException(nameof(phase));
            _playback ??= new ClipPlayback(GetComponent<Animator>());
            if (useSpeed)
            {
                if (_samples == null)
                {
                    if (_gaitSamples == null || _gaitSamples.Length < 2)
                        throw new InvalidOperationException("Configure at least two locomotion samples.");
                    var samples = new (float, AnimationClip)[_gaitSamples.Length];
                    var cycles = new GaitCycle[samples.Length];
                    for (int i = 0; i < samples.Length; i++)
                    {
                        var sample = _gaitSamples[i];
                        samples[i] = (sample.Speed, sample.Clip);
                        cycles[i] = new GaitCycle(sample.LeftStrike, sample.RightStrike, sample.LeftToeOff, sample.RightToeOff);
                    }
                    _cycles = cycles;
                    _samples = samples;
                }
                _playback.SetSpeedBlend(_samples, value);
                _playback.SampleSpeedBlendPhase(_cycles, phase);
            }
            else
            {
                _playback.SetSpeedBlend(_walk, _run, 0, 1, value);
                _playback.SampleSpeedBlendPhase(NormalizedCycle, NormalizedCycle, phase);
            }
            if (deltaSeconds.HasValue)
                _playback.AdvancePoseFade(deltaSeconds.Value);
            else
                _playback.CompletePoseFade();
            if (!_masked)
            {
                if (deltaSeconds.HasValue)
                    _playback.AdvanceLayer(deltaSeconds.Value);
                else
                    _playback.ReleaseMasked(0);
            }
            _moving = true;
            _usingSpeed = useSpeed;
            _phase = phase;
            _movementInput = value;
            _resumeMovement = true;
            return true;
        }

        public long StartAction(ActionClipDefinition definition)
        {
            if (!definition)
                throw new ArgumentNullException(nameof(definition));
            return StartClip(definition.Clip, definition.Duration, definition.From, definition.To,
                definition.ReadRates(), definition.ReadMarkers());
        }

        public long StartMaskedAction(ActionClipDefinition definition, AvatarMask mask, float weight = 1)
        {
            if (!definition)
                throw new ArgumentNullException(nameof(definition));
            if (!mask)
                throw new ArgumentNullException(nameof(mask));
            if (!_moving)
                throw new InvalidOperationException("Sample locomotion before starting an upper-body action.");
            return StartClip(definition.Clip, definition.Duration, definition.From, definition.To,
                definition.ReadRates(), definition.ReadMarkers(), mask, weight);
        }

        public long StartClip(AnimationClip clip, double duration, double from, double to,
            IReadOnlyList<(double Progress, double Rate)> rate,
            IReadOnlyList<(double Progress, string Id)> markers) =>
            StartClip(clip, duration, from, to, rate, markers, null, 1);

        private long StartClip(AnimationClip clip, double duration, double from, double to,
            IReadOnlyList<(double Progress, double Rate)> rate,
            IReadOnlyList<(double Progress, string Id)> markers, AvatarMask mask, float weight)
        {
            if (!isActiveAndEnabled || _activeId != 0)
                throw new InvalidOperationException("A new action requires an enabled, idle character player.");
            _playback ??= new ClipPlayback(GetComponent<Animator>());
            var result = _binding.StartOrReplace(clip, duration, from, to, rate, markers, _playback, _enterSeconds, mask, weight);
            _masked = mask != null;
            _moving = _masked;
            _activeId = result.Snapshot.Id;
            PublishMarkers(result);
            return result.Snapshot.Id;
        }

        public bool Advance(long id, double seconds)
        {
            if (id == 0 || id != _activeId || id == _publishingId || !_binding.TryAdvance(id, seconds, out var result))
                return false;
            if (result.Snapshot.Status != ActionClock.State.Completed)
            {
                PublishMarkers(result);
                return true;
            }

            _deliveringCompletion = true;
            try { PublishMarkers(result); }
            finally
            {
                _deliveringCompletion = false;
                Finish(result.Snapshot);
            }
            return true;
        }

        // Both completion and cancellation may synchronously start a blended successor.
        // Keep the graph only for the duration of Finished unless the next owner claims it.
        private bool CanBlendSuccessor => _enterSeconds > 0 && Finished != null &&
            isActiveAndEnabled && _binding && _binding.isActiveAndEnabled;

        public bool Cancel(long id)
        {
            if (id == 0 || id != _activeId ||
                !_binding.TryCancel(id, out var snapshot, _resumeMovement || CanBlendSuccessor))
                return false;
            Finish(snapshot);
            return true;
        }

        private void PublishMarkers(ActionKineVanceBinding.Update result)
        {
            if (result.Markers.IsEmpty)
                return;

            // The cursor already consumed this batch. A nested tick would overtake its pending cues.
            // Cancellation may still start a different action and publish that action's start cues.
            long previous = _publishingId;
            _publishingId = result.Snapshot.Id;
            try
            {
                foreach (var marker in result.Markers)
                {
                    if (_activeId != result.Snapshot.Id)
                        break;
                    Marker?.Invoke(result.Snapshot.Id, marker.Id);
                }
            }
            finally
            {
                _publishingId = previous;
            }
        }

        private void Finish(ActionClock.Snapshot snapshot)
        {
            bool masked = _masked;
            _masked = false;
            _activeId = 0;
            bool retainPose = !_resumeMovement && CanBlendSuccessor;
            if (_binding)
                _binding.ReleaseTerminal(snapshot.Id, _resumeMovement || retainPose ? _playback : null);
            try { Finished?.Invoke(snapshot); }
            finally
            {
                // A subscriber can start another clip or destroy the actor during delivery.
                if (retainPose && _activeId == 0 && !_resumeMovement)
                    _playback?.Stop();
                if (this && isActiveAndEnabled && _binding && _binding.isActiveAndEnabled &&
                    _activeId == 0 && _resumeMovement)
                {
                    float fade = snapshot.Status == ActionClock.State.Cancelled ? _cancelSeconds : _completeSeconds;
                    if (masked)
                        _playback.ReleaseMasked(fade);
                    else if (!_moving)
                    {
                        _playback.BeginPoseFade(fade);
                        SampleMovement(_movementInput, _phase, _usingSpeed, 0);
                    }
                }
            }
        }

        private void HandleShutdown()
        {
            _moving = false;
            _resumeMovement = false;
            _playback?.Dispose();
            _playback = null;
            if (_activeId == 0 || _deliveringCompletion)
                return;
            if (!Cancel(_activeId) && _binding.Current.Id == _activeId)
                Finish(_binding.Current);
        }

        private void OnDisable()
        {
            if (_binding)
            {
                _binding.BindingDisabled -= HandleShutdown;
                HandleShutdown();
            }
        }
    }
}

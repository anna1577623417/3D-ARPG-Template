using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Arpg.Presentation.Animation
{
    /// <summary>Owns manual clip playback and interruptible linear transitions on a dedicated Animator.</summary>
    public sealed class ClipPlayback : IDisposable
    {
        private readonly Animator _animator;
        private PlayableGraph _graph;
        private AnimationPlayableOutput _output;
        private AnimationMixerPlayable _mixer;
        private readonly List<(float StartWeight, bool Loops)> _inputs = new List<(float, bool)>();
        private float _fadeDuration;
        private float _elapsed;
        private bool _velocityBlend;
        private bool _disposed;
        private AnimationLayerMixerPlayable _layers;
        private readonly AnimationLayerMixerPlayable _parent;
        private ClipPlayback _overlay;
        private AvatarMask _mask;
        private float _fromWeight;
        private float _toWeight;
        private double _layerDuration;
        private double _layerElapsed;
        private bool _releasing;

        // Action and locomotion have independent clocks. Hold outgoing mixers at their
        // last evaluated times so they cannot run past a crop or emit further markers.
        private AnimationMixerPlayable _handoff;
        private readonly List<(float Weight, double Lifetime)> _sources = new List<(float, double)>();
        private double _handoffElapsed;
#if UNITY_EDITOR
        // Per-instance research switch. Player builds and normal previews stay linear.
        internal bool SmoothPoseFadeExperiment { get; set; }
#endif

        public ClipPlayback(Animator animator)
        {
            if (!animator)
                throw new ArgumentNullException(nameof(animator));
            if (animator.runtimeAnimatorController || animator.applyRootMotion)
                throw new ArgumentException("A dedicated Animator with no Controller and Root Motion disabled is required.", nameof(animator));

            _animator = animator;
        }

        // The overlay borrows the base graph and routes its mixer into layer 1.
        // Only the base player owns the Animator output and destroys the graph.
        private ClipPlayback(ClipPlayback owner)
        {
            _animator = owner._animator;
            _graph = owner._graph;
            _parent = owner._layers;
            _mixer = AnimationMixerPlayable.Create(_graph, 0);
            _graph.Connect(_mixer, 0, _parent, 1);
        }

        private void RoutePose(Playable source)
        {
            if (!_parent.IsValid())
            {
                _output.SetSourcePlayable(source);
                return;
            }
            float weight = _parent.GetInputWeight(1);
            _graph.Disconnect(_parent, 1);
            _graph.Connect(source, 0, _parent, 1);
            _parent.SetInputWeight(1, weight);
        }

        // One manually sampled delta clip owned by the active masked action.
        // The caller supplies a clip authored against the intended reference pose.
        private AnimationClipPlayable _additive;
        private float _addStart, _addTarget, _addDuration;
        private double _addElapsed;

        public float AdditiveWeight => _additive.IsValid() ? _layers.GetInputWeight(2) : 0;

        public void PlayAdditive(AnimationClip clip, float time, float weight, float fade)
        {
            ThrowIfDisposed();
            ValidateClip(clip, true);
            if (_overlay == null || _releasing)
                throw new InvalidOperationException("An active masked action is required.");
            if (!(weight > 0 && weight <= 1)) throw new ArgumentOutOfRangeException(nameof(weight));
            if (!IsFinite(fade) || fade < 0) throw new ArgumentOutOfRangeException(nameof(fade));
            CheckAdditiveTime(time, clip);
            RemoveAdditive();
            _layers.SetInputCount(3);
            _additive = AnimationClipPlayable.Create(_graph, clip);
            _additive.SetSpeed(0);
            _additive.SetTime(time);
            _graph.Connect(_additive, 0, _layers, 2);
            _layers.SetLayerAdditive(2, true);
            _layers.SetInputWeight(2, 0);
            FadeAdditive(weight, fade);
        }

        private static void CheckAdditiveTime(float time, AnimationClip clip)
        {
            if (!(time >= 0 && time <= clip.length)) throw new ArgumentOutOfRangeException(nameof(time));
        }

        public void SampleAdditive(float time)
        {
            ThrowIfDisposed();
            if (!_additive.IsValid()) throw new InvalidOperationException("No additive clip.");
            CheckAdditiveTime(time, _additive.GetAnimationClip());
            _additive.SetTime(time);
            _graph.Evaluate(0);
        }

        // AdvanceLayer (including SampleMasked) owns elapsed time for both envelopes.
        public void ReleaseAdditive(float seconds)
        {
            if (!IsFinite(seconds) || seconds < 0) throw new ArgumentOutOfRangeException(nameof(seconds));
            if (_additive.IsValid()) FadeAdditive(0, seconds);
        }

        private void FadeAdditive(float target, float seconds)
        {
            _addStart = AdditiveWeight;
            _addTarget = target;
            _addDuration = seconds;
            _addElapsed = 0;
            AdvanceLayer(0);
        }

        private void RemoveAdditive()
        {
            if (!_additive.IsValid()) return;
            _layers.SetInputWeight(2, 0);
            _graph.Disconnect(_layers, 2);
            _graph.DestroyPlayable(_additive);
            _additive = default;
        }

        public float LayerWeight => _layers.IsValid() ? _layers.GetInputWeight(1) : 0f;

        public void PlayMasked(AnimationClip clip, AvatarMask mask, float weight, float fade, float startTime)
        {
            ThrowIfDisposed();
            ValidateClip(clip, false);
            if (!mask)
                throw new ArgumentNullException(nameof(mask));
            // A single non-looping base (such as a jump) can be sampled via Seek.
            // Reject ambiguous transitions between multiple non-locomotion inputs.
            if (!HasClip || (!_velocityBlend && InputCount != 1))
                throw new InvalidOperationException("A masked action requires locomotion or one base clip.");
            if (!(weight >= 0 && weight <= 1))
                throw new ArgumentOutOfRangeException(nameof(weight));
            if (!IsFinite(fade) || fade < 0 || !IsFinite(startTime))
                throw new ArgumentException("Invalid layer fade or start time.");
            if (_overlay != null && _mask != mask)
                throw new InvalidOperationException("Release the previous mask before changing bone sets.");

            if (_overlay == null)
            {
                CompletePoseFade();
                _layers = AnimationLayerMixerPlayable.Create(_graph, 2);
                _graph.Connect(_mixer, 0, _layers, 0);
                _layers.SetInputWeight(0, 1);
                _layers.SetLayerMaskFromAvatarMask(1, mask);
                _mask = mask;
                _overlay = new ClipPlayback(this);
                _output.SetSourcePlayable(_layers);
            }
            RemoveAdditive();
            _overlay.PlayFromCurrentPose(clip, fade);
            _overlay.Seek(startTime);
            _releasing = false;
            FadeLayer(weight, fade);
        }

        private void FadeLayer(float weight, float seconds)
        {
            _fromWeight = LayerWeight;
            _toWeight = weight;
            _layerDuration = seconds;
            _layerElapsed = 0;
            AdvanceLayer(0);
        }

        public void SampleMasked(float time, double delta)
        {
            if (_overlay == null || _releasing)
                throw new InvalidOperationException("No active masked action.");
            if (!(delta >= 0) || double.IsInfinity(delta))
                throw new ArgumentOutOfRangeException(nameof(delta));
            _overlay.Seek(time);
            _overlay.AdvancePoseFade(delta);
            AdvanceLayer(delta);
        }

        public void ReleaseMasked(float seconds)
        {
            if (!IsFinite(seconds) || seconds < 0)
                throw new ArgumentOutOfRangeException(nameof(seconds));
            if (_overlay == null)
                return;
            _releasing = true;
            ReleaseAdditive(seconds);
            FadeLayer(0, seconds);
        }

        public void AdvanceLayer(double delta)
        {
            if (!(delta >= 0) || double.IsInfinity(delta))
                throw new ArgumentOutOfRangeException(nameof(delta));
            if (_overlay == null)
                return;
            if (_additive.IsValid())
            {
                _addElapsed += delta;
                float blend = _addDuration == 0 ? 1 : Mathf.Clamp01((float)(_addElapsed / _addDuration));
                _layers.SetInputWeight(2, Mathf.Lerp(_addStart, _addTarget, blend));
                if (_addTarget == 0 && blend >= 1) RemoveAdditive();
            }
            _layerElapsed += delta;
            float progress = _layerDuration == 0 ? 1 : Mathf.Clamp01((float)(_layerElapsed / _layerDuration));
            _layers.SetInputWeight(1, Mathf.Lerp(_fromWeight, _toWeight, progress));
            if (_releasing && LayerWeight == 0)
            {
                _graph.Disconnect(_layers, 0);
                _output.SetSourcePlayable(_mixer);
                _graph.DestroySubgraph(_layers);
                _layers = default;
                _overlay = null;
                _mask = null;
            }
            _graph.Evaluate(0);
        }

        public int InputCount => _inputs.Count;
        public bool HasClip => InputCount > 0;
        private AnimationClipPlayable Target => (AnimationClipPlayable)_mixer.GetInput(InputCount - 1);
        public float TimeSeconds => HasClip ? (float)Target.GetTime() : 0f;
        public float DurationSeconds => HasClip ? Target.GetAnimationClip().length : 0f;

        public float GetInputWeight(int index) => _mixer.GetInputWeight(index);

        public void Play(AnimationClip clip) => StartClip(clip, 0f);

        public void PlayFromCurrentPose(AnimationClip clip, float seconds)
        {
            ThrowIfDisposed();
            ValidateClip(clip, false);
            BeginPoseFade(seconds);
            Play(clip);
        }

        /// <summary>Retain the current output while the caller binds the next motion.</summary>
        public void BeginPoseFade(float seconds)
        {
            ThrowIfDisposed();
            if (!IsFinite(seconds) || seconds < 0)
                throw new ArgumentOutOfRangeException(nameof(seconds));
            ReleaseMasked(0);
            if (seconds == 0 || !HasClip)
            {
                EndPoseFade();
                return;
            }

            if (!_handoff.IsValid())
            {
                _handoff = AnimationMixerPlayable.Create(_graph, 1);
                RoutePose(_handoff);
                _graph.Connect(_mixer, 0, _handoff, 0);
                _handoff.SetInputWeight(0, 1);
            }

            // Rebase from actual weights. An interruption can shorten a source's
            // lifetime, but never restarts it or builds a chain of nested mixers.
            int kept = 0;
            for (int i = 0; i <= _sources.Count; i++)
            {
                float current = _handoff.GetInputWeight(i);
                var input = _handoff.GetInput(i);
                _graph.Disconnect(_handoff, i);
                if (current <= 0 && i < _sources.Count)
                {
                    _graph.DestroySubgraph(input);
                    continue;
                }
                _graph.Connect(input, 0, _handoff, kept);
                _handoff.SetInputWeight(kept, current);
                if (i < _sources.Count)
                {
                    double remaining = _sources[i].Lifetime - _handoffElapsed;
                    _sources[kept] = (current, Math.Min(seconds, remaining));
                    kept++;
                }
            }
            _sources.RemoveRange(kept, _sources.Count - kept);
            _handoff.SetInputCount(kept + 1);
            int slot = _sources.Count;
            float weight = _handoff.GetInputWeight(slot);
            if (weight > 0)
            {
                _sources.Add((weight, seconds));
                _handoff.SetInputCount(slot + 2);
                _mixer = AnimationMixerPlayable.Create(_graph, 0);
                _graph.Connect(_mixer, 0, _handoff, slot + 1);
                _handoff.SetInputWeight(slot + 1, 0);
                _inputs.Clear();
                _velocityBlend = false;
            }
            _handoffElapsed = 0;
        }

        public void AdvancePoseFade(double seconds)
        {
            ThrowIfDisposed();
            if (!(seconds >= 0) || double.IsInfinity(seconds))
                throw new ArgumentOutOfRangeException(nameof(seconds));
            if (!_handoff.IsValid() || seconds == 0)
                return;
            _handoffElapsed += seconds;
            float remaining = 0;
            for (int i = 0; i < _sources.Count; i++)
            {
                var source = _sources[i];
                double fraction = Math.Max(0, 1 - _handoffElapsed / source.Lifetime);
#if UNITY_EDITOR
                if (SmoothPoseFadeExperiment)
                    fraction = fraction * fraction * (3 - 2 * fraction);
#endif
                float weight = source.Weight * (float)fraction;
                _handoff.SetInputWeight(i, weight);
                remaining += weight;
            }
            if (remaining <= 0)
                EndPoseFade();
            else
                _handoff.SetInputWeight(_sources.Count, Mathf.Clamp01(1 - remaining));
            _graph.Evaluate(0);
        }

        public void CompletePoseFade()
        {
            ThrowIfDisposed();
            if (!_handoff.IsValid())
                return;
            EndPoseFade();
            _graph.Evaluate(0);
        }

        private void EndPoseFade()
        {
            if (!_handoff.IsValid())
                return;
            _graph.Disconnect(_handoff, _sources.Count);
            RoutePose(_mixer);
            _graph.DestroySubgraph(_handoff);
            _handoff = default;
            _sources.Clear();
        }

        public void CrossFade(AnimationClip clip, float durationSeconds)
        {
            ThrowIfDisposed();
            if (float.IsNaN(durationSeconds) || float.IsInfinity(durationSeconds) || durationSeconds < 0f)
                throw new ArgumentOutOfRangeException(nameof(durationSeconds));
            if (!_velocityBlend && HasClip && clip && Target.GetAnimationClip() == clip)
                return;
            StartClip(clip, durationSeconds);
        }

        internal void StartClip(AnimationClip clip, float durationSeconds, bool allowLoop = false)
        {
            ThrowIfDisposed();
            ValidateClip(clip, allowLoop);
            if (!_animator)
                throw new InvalidOperationException("The Animator was destroyed. Dispose this playback owner.");

            ReleaseMasked(0);
            if (!_graph.IsValid())
                CreateGraph();

            _velocityBlend = false;

            // Compact contributors before appending the new target. A zero-time
            // interruption may otherwise retain a node that never contributed.
            int kept = 0;
            for (int i = 0; i < InputCount; i++)
            {
                var source = _mixer.GetInput(i);
                float weight = _mixer.GetInputWeight(i);
                _graph.Disconnect(_mixer, i);
                if (durationSeconds == 0f || weight == 0f)
                {
                    source.Destroy();
                    continue;
                }
                _graph.Connect(source, 0, _mixer, kept);
                _mixer.SetInputWeight(kept, weight);
                _inputs[kept++] = (weight, _inputs[i].Loops);
            }
            _inputs.RemoveRange(kept, InputCount - kept);
            _mixer.SetInputCount(kept + 1);
            var target = AnimationClipPlayable.Create(_graph, clip);
            target.SetSpeed(0);
            _graph.Connect(target, 0, _mixer, kept);
            _inputs.Add((0f, allowLoop && clip.isLooping));
            _mixer.SetInputWeight(kept, kept == 0 ? 1f : 0f);
            _elapsed = 0f;
            _fadeDuration = kept == 0 ? 0f : durationSeconds;
            _graph.Evaluate(0);
        }

        /// <summary>Blend two cyclic motions on a signed velocity axis (metres per second).</summary>
        public void SetSpeedBlend(AnimationClip slow, AnimationClip fast, float slowSpeed, float fastSpeed, float speed)
        {
            ThrowIfDisposed();
            ValidateClip(slow, allowLoop: true);
            ValidateClip(fast, allowLoop: true);
            if (slow == fast)
                throw new ArgumentException("Speed samples must use distinct clips.");
            if (!IsFinite(slowSpeed) || !IsFinite(fastSpeed) || fastSpeed <= slowSpeed)
                throw new ArgumentException("Speed thresholds must be finite and strictly increasing.");
            if (!IsFinite(speed))
                throw new ArgumentOutOfRangeException(nameof(speed));
            if (!_animator)
                throw new InvalidOperationException("The Animator was destroyed.");

            if (!_velocityBlend || InputCount != 2 || !HasSample(0, slow) || !HasSample(1, fast))
            {
                ResetVelocityInputs(2);
                BindVelocitySample(0, slow);
                BindVelocitySample(1, fast);
            }

            float weight = SpeedWeight(slowSpeed, fastSpeed, speed);
            _mixer.SetInputWeight(0, 1f - weight);
            _mixer.SetInputWeight(1, weight);
            _graph.Evaluate(0);
        }

        /// <summary>Interpolate adjacent samples on an ordered, signed speed axis in metres per second.</summary>
        public void SetSpeedBlend(ReadOnlySpan<(float Speed, AnimationClip Clip)> samples, float speed)
        {
            ThrowIfDisposed();
            if (!IsFinite(speed))
                throw new ArgumentOutOfRangeException(nameof(speed));
            if (samples.Length < 2)
                throw new ArgumentException("At least two speed samples are required.", nameof(samples));
            if (!_animator)
                throw new InvalidOperationException("The Animator was destroyed.");

            bool reuse = _velocityBlend && InputCount == samples.Length;
            int upper = 1;
            for (int i = 0; i < samples.Length; i++)
            {
                var sample = samples[i];
                ValidateClip(sample.Clip, allowLoop: true);
                if (!IsFinite(sample.Speed) || (i > 0 && sample.Speed <= samples[i - 1].Speed))
                    throw new ArgumentException("Speed thresholds must be finite and strictly increasing.", nameof(samples));
                reuse = reuse && HasSample(i, sample.Clip);
                if (i > 0 && speed > sample.Speed && i + 1 < samples.Length)
                    upper = i + 1;
            }

            for (int i = 1; i < samples.Length; i++)
                for (int j = 0; j < i; j++)
                    if (samples[i].Clip == samples[j].Clip)
                        throw new ArgumentException("Speed samples must use distinct clips.", nameof(samples));

            if (!reuse)
            {
                ResetVelocityInputs(samples.Length);
                for (int i = 0; i < samples.Length; i++)
                    BindVelocitySample(i, samples[i].Clip);
            }

            int lower = upper - 1;
            float weight = SpeedWeight(samples[lower].Speed, samples[upper].Speed, speed);
            for (int i = 0; i < samples.Length; i++)
                _mixer.SetInputWeight(i, i == lower ? 1f - weight : i == upper ? weight : 0f);
            _graph.Evaluate(0);
        }

        private static float SpeedWeight(float low, float high, float speed) =>
            Mathf.Clamp01((float)(((double)speed - low) / ((double)high - low)));

        /// <summary>
        /// Blends local X/Z velocity using idle and four cardinal samples equally spaced from idle.
        /// Mixer input order is idle, forward, backward, left, right.
        /// </summary>
        public void SetDirectionalBlend(AnimationClip idle, AnimationClip forward, AnimationClip backward,
            AnimationClip left, AnimationClip right, float sampleSpeed, Vector2 localVelocity)
        {
            ThrowIfDisposed();
            ValidateClip(idle, allowLoop: true);
            ValidateClip(forward, allowLoop: true);
            ValidateClip(backward, allowLoop: true);
            ValidateClip(left, allowLoop: true);
            ValidateClip(right, allowLoop: true);
            if (!IsFinite(sampleSpeed) || sampleSpeed <= 0f)
                throw new ArgumentOutOfRangeException(nameof(sampleSpeed));
            if (!IsFinite(localVelocity.x) || !IsFinite(localVelocity.y))
                throw new ArgumentOutOfRangeException(nameof(localVelocity));
            if (!_animator)
                throw new InvalidOperationException("The Animator was destroyed.");

            if (!_velocityBlend || InputCount != 5 || !HasSample(0, idle) || !HasSample(1, forward) ||
                !HasSample(2, backward) || !HasSample(3, left) || !HasSample(4, right))
            {
                ResetVelocityInputs(5);
                BindVelocitySample(0, idle);
                BindVelocitySample(1, forward);
                BindVelocitySample(2, backward);
                BindVelocitySample(3, left);
                BindVelocitySample(4, right);
            }

            // Project outer velocities along their heading to the edge of the sample diamond.
            double magnitude = Math.Abs((double)localVelocity.x) + Math.Abs((double)localVelocity.y);
            double scale = Math.Max(sampleSpeed, magnitude);
            float x = (float)(localVelocity.x / scale);
            float z = (float)(localVelocity.y / scale);
            _mixer.SetInputWeight(0, (float)(1d - magnitude / scale));
            _mixer.SetInputWeight(1, Mathf.Max(0f, z));
            _mixer.SetInputWeight(2, Mathf.Max(0f, -z));
            _mixer.SetInputWeight(3, Mathf.Max(0f, -x));
            _mixer.SetInputWeight(4, Mathf.Max(0f, x));
            _graph.Evaluate(0);
        }

        /// <summary>Samples both clips of an active speed blend on the caller's shared gait clock.</summary>
        public void SampleSpeedBlendPhase(GaitCycle slow, GaitCycle fast, double phase)
        {
            ThrowIfDisposed();
            if (!_velocityBlend || InputCount != 2)
                throw new InvalidOperationException("A two-clip speed blend must be active.");
            if (slow == null)
                throw new ArgumentNullException(nameof(slow));
            if (fast == null)
                throw new ArgumentNullException(nameof(fast));

            double slowTime = slow.ToClipTime(phase);
            double fastTime = fast.ToClipTime(phase);
            var slowInput = (AnimationClipPlayable)_mixer.GetInput(0);
            var fastInput = (AnimationClipPlayable)_mixer.GetInput(1);
            slowInput.SetTime(slowTime * slowInput.GetAnimationClip().length);
            fastInput.SetTime(fastTime * fastInput.GetAnimationClip().length);
            _graph.Evaluate(0);
        }

        /// <summary>Sample every bound velocity input at the same logical gait phase.</summary>
        public void SampleSpeedBlendPhase(ReadOnlySpan<GaitCycle> cycles, double phase)
        {
            ThrowIfDisposed();
            if (!_velocityBlend || cycles.Length != InputCount)
                throw new InvalidOperationException("Provide one gait cycle for every active velocity input.");
            if (double.IsNaN(phase) || double.IsInfinity(phase))
                throw new ArgumentOutOfRangeException(nameof(phase));
            for (int i = 0; i < cycles.Length; i++)
                if (cycles[i] == null)
                    throw new ArgumentException("A gait cycle is missing.", nameof(cycles));
            for (int i = 0; i < cycles.Length; i++)
            {
                var input = (AnimationClipPlayable)_mixer.GetInput(i);
                input.SetTime(cycles[i].ToClipTime(phase) * input.GetAnimationClip().length);
            }
            _graph.Evaluate(0);
        }

        private bool HasSample(int index, AnimationClip clip) =>
            ((AnimationClipPlayable)_mixer.GetInput(index)).GetAnimationClip() == clip;

        private void ResetVelocityInputs(int count)
        {
            if (!_graph.IsValid())
                CreateGraph();
            for (int i = 0; i < InputCount; i++)
                _mixer.GetInput(i).Destroy();
            _inputs.Clear();
            _mixer.SetInputCount(count);
            _velocityBlend = true;
        }

        private void BindVelocitySample(int index, AnimationClip clip)
        {
            var input = AnimationClipPlayable.Create(_graph, clip);
            input.SetSpeed(0);
            _graph.Connect(input, 0, _mixer, index);
            _inputs.Add((0f, true));
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        private static void ValidateClip(AnimationClip clip, bool allowLoop)
        {
            if (!clip)
                throw new ArgumentNullException(nameof(clip));
            if (clip.empty || clip.legacy || (!allowLoop && clip.isLooping) || clip.length <= 0f)
                throw new ArgumentException("The clip is incompatible with the requested playback mode.", nameof(clip));
        }

        public void Advance(float deltaSeconds)
        {
            ThrowIfDisposed();

            if (float.IsNaN(deltaSeconds) || float.IsInfinity(deltaSeconds) || deltaSeconds < 0f)
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds));

            if (!HasClip)
                return;

            if (_velocityBlend)
            {
                for (int i = 0; i < InputCount; i++)
                {
                    AdvanceInput(i, deltaSeconds);
                }
                _graph.Evaluate(0);
                return;
            }

            _elapsed = Mathf.Min(_elapsed + deltaSeconds, _fadeDuration);
            float progress = _fadeDuration > 0f ? _elapsed / _fadeDuration : 1f;
            int last = InputCount - 1;
            for (int i = 0; i <= last; i++)
            {
                AdvanceInput(i, deltaSeconds);
                _mixer.SetInputWeight(i, i == last ? progress : _inputs[i].StartWeight * (1f - progress));
            }

            if (last > 0 && progress == 1f)
            {
                var target = Target;
                _graph.Disconnect(_mixer, last);
                for (int i = 0; i < last; i++)
                    _mixer.GetInput(i).Destroy();
                _mixer.SetInputCount(1);
                _graph.Connect(target, 0, _mixer, 0);
                _mixer.SetInputWeight(0, 1f);
                _inputs[0] = _inputs[last];
                _inputs.RemoveRange(1, last);
            }
            _graph.Evaluate(0);
        }

        private void AdvanceInput(int index, float deltaSeconds)
        {
            var input = (AnimationClipPlayable)_mixer.GetInput(index);
            double time = input.GetTime() + deltaSeconds;
            double duration = input.GetAnimationClip().length;
            input.SetTime(_inputs[index].Loops ? time % duration : Math.Min(time, duration));
        }

        /// <summary>Samples the active clip at an absolute time, clamped to the clip bounds.</summary>
        public void Seek(float seconds)
        {
            ThrowIfDisposed();
            if (float.IsNaN(seconds) || float.IsInfinity(seconds))
                throw new ArgumentOutOfRangeException(nameof(seconds));
            if (!HasClip)
                return;
            if (InputCount != 1)
                throw new InvalidOperationException("Absolute seek requires a single playback input.");

            SeekTarget(seconds);
        }

        internal void SeekTarget(float seconds)
        {
            Target.SetTime(Mathf.Clamp(seconds, 0f, DurationSeconds));
            _graph.Evaluate(0);
        }

        public void Stop()
        {
            if (_graph.IsValid())
            {
                _output.SetTarget(null);
                _graph.Destroy();
            }

            _velocityBlend = false;
            _sources.Clear();
            _handoff = default;
            _additive = default;
            _layers = default;
            _overlay = null;
            _mask = null;
            _graph = default;
            _output = default;
            _mixer = default;
            _inputs.Clear();
        }

        public void Dispose()
        {
            Stop();
            _disposed = true;
        }

        private void CreateGraph()
        {
            if (_animator.hasBoundPlayables)
                throw new InvalidOperationException("The Animator already has a playable binding.");

            _graph = PlayableGraph.Create("KineVance Playback");
            _graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            _output = AnimationPlayableOutput.Create(_graph, "KineVance Animation", _animator);
            _mixer = AnimationMixerPlayable.Create(_graph, 0);
            _output.SetSourcePlayable(_mixer);
            _graph.Play();
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(ClipPlayback));
        }
    }
}

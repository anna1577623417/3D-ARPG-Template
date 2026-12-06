using System;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Arpg.Presentation.Animation
{
    /// <summary>Owns manual, single-clip playback on a dedicated Animator.</summary>
    public sealed class ClipPlayback : IDisposable
    {
        private readonly Animator _animator;
        private PlayableGraph _graph;
        private AnimationPlayableOutput _output;
        private AnimationClipPlayable _playable;
        private bool _disposed;

        public ClipPlayback(Animator animator)
        {
            if (!animator)
                throw new ArgumentNullException(nameof(animator));
            if (animator.runtimeAnimatorController || animator.applyRootMotion)
                throw new ArgumentException("A dedicated Animator with no Controller and Root Motion disabled is required.", nameof(animator));

            _animator = animator;
        }

        public bool HasClip => _playable.IsValid();
        public float TimeSeconds { get; private set; }
        public float DurationSeconds { get; private set; }

        public void Play(AnimationClip clip)
        {
            ThrowIfDisposed();

            if (!clip)
                throw new ArgumentNullException(nameof(clip));
            if (clip.empty || clip.legacy || clip.isLooping || clip.length <= 0f)
                throw new ArgumentException("A non-empty, non-looping, non-legacy clip with positive duration is required.", nameof(clip));
            if (!_animator)
                throw new InvalidOperationException("The Animator was destroyed. Dispose this playback owner.");

            if (!_graph.IsValid())
                CreateGraph();

            var previous = _playable;
            _playable = AnimationClipPlayable.Create(_graph, clip);
            _playable.SetSpeed(0);
            _output.SetSourcePlayable(_playable);
            if (previous.IsValid())
                previous.Destroy();

            DurationSeconds = clip.length;
            Sample(0f);
        }

        public void Advance(float deltaSeconds)
        {
            ThrowIfDisposed();

            if (float.IsNaN(deltaSeconds) || float.IsInfinity(deltaSeconds) || deltaSeconds < 0f)
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds));

            if (HasClip)
                Sample(Mathf.Min(TimeSeconds + deltaSeconds, DurationSeconds));
        }

        /// <summary>Samples the active clip at an absolute time, clamped to the clip bounds.</summary>
        public void Seek(float seconds)
        {
            ThrowIfDisposed();
            if (float.IsNaN(seconds) || float.IsInfinity(seconds))
                throw new ArgumentOutOfRangeException(nameof(seconds));
            if (HasClip)
                Sample(Mathf.Clamp(seconds, 0f, DurationSeconds));
        }

        public void Stop()
        {
            if (_graph.IsValid())
            {
                _output.SetTarget(null);
                _graph.Destroy();
            }

            _graph = default;
            _output = default;
            _playable = default;
            TimeSeconds = 0f;
            DurationSeconds = 0f;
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
            _graph.Play();
        }

        private void Sample(float timeSeconds)
        {
            _playable.SetTime(timeSeconds);
            _graph.Evaluate(0);
            TimeSeconds = timeSeconds;
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(ClipPlayback));
        }
    }
}

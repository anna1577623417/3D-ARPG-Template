using System;
using System.Collections.Generic;
using Arpg.Gameplay.Action;
using Arpg.Presentation.Animation;
using UnityEngine;

namespace Arpg.Integration.ActionAnimation
{
    /// <summary>Opt-in owner of one actor's Action clock and KV playback graph.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    public sealed class ActionKineVanceBinding : MonoBehaviour
    {
        public readonly ref struct Update
        {
            public ActionClock.Snapshot Replaced { get; }
            public ActionClock.Snapshot Snapshot { get; }
            public ReadOnlySpan<(double Progress, string Id)> Markers { get; }

            internal Update(ActionClock.Snapshot replaced, ActionClock.Snapshot snapshot,
                ReadOnlySpan<(double Progress, string Id)> markers)
            {
                Replaced = replaced;
                Snapshot = snapshot;
                Markers = markers;
            }
        }

        private readonly ActionClock _clock = new ActionClock();
        private ClipPlayback _playback;
        private ActionClipTimeMap _timeMap;
        private ActionMarkerCursor _markers;
        private long _markerSession;

        public ActionClock.Snapshot Current => _clock.Current;

        /// <summary>Processes replacement as old cancellation, new begin, then start markers.</summary>
        public Update StartOrReplace(AnimationClip clip, double duration, double clipStart, double clipEnd,
            IReadOnlyList<(double Progress, double Rate)> rate, IReadOnlyList<(double Progress, string Id)> markers)
        {
            if (!isActiveAndEnabled)
                throw new InvalidOperationException("The binding must be active.");
            if (!(duration > 0d) || double.IsInfinity(duration))
                throw new ArgumentOutOfRangeException(nameof(duration));
            if (!clip)
                throw new ArgumentNullException(nameof(clip));
            if (clip.events.Length != 0)
                throw new ArgumentException("This binding dispatches explicit markers only. Clip AnimationEvents are not supported.", nameof(clip));
            if (_clock.Current.Id == long.MaxValue)
                throw new InvalidOperationException("The action ID range for this binding is exhausted.");

            var preparedMap = new ActionClipTimeMap(clip.length, clipStart, clipEnd, rate);
            var preparedMarkers = new ActionMarkerCursor(markers);
            var animator = GetComponent<Animator>();
            if (!animator.isActiveAndEnabled || animator.runtimeAnimatorController || animator.applyRootMotion)
                throw new InvalidOperationException("An enabled, dedicated Animator with Root Motion disabled is required.");

            var playback = _playback ?? new ClipPlayback(animator);
            try
            {
                // ClipPlayback validates the clip before touching the prior graph.
                playback.Play(clip);
                playback.Seek((float)preparedMap.SampleSeconds(0d));
            }
            catch
            {
                if (_playback == null)
                    playback.Dispose();
                throw;
            }

            ActionClock.Snapshot cancelled = default;
            ActionClock.Snapshot start;
            if (_clock.Current.Status == ActionClock.State.Running || _clock.Current.Status == ActionClock.State.Paused)
            {
                start = _clock.Replace(_clock.Current.Id, duration, out cancelled);
                _markers.Cancel(_markerSession);
            }
            else
            {
                start = _clock.Start(duration);
            }

            _playback = playback;
            _timeMap = preparedMap;
            _markers = preparedMarkers;
            _markerSession = _markers.Restart();
            return new Update(cancelled, start, _markers.Advance(_markerSession, 0d));
        }

        /// <summary>Consume returned markers before publishing a completion snapshot.</summary>
        public bool TryAdvance(long id, double elapsedSeconds, out Update update)
        {
            update = default;
            if (!_clock.TryAdvance(id, elapsedSeconds, out var snapshot))
                return false;

            _playback.Seek((float)_timeMap.SampleSeconds(snapshot.Progress));
            update = new Update(default, snapshot, _markers.Advance(_markerSession, snapshot.Progress));
            return true;
        }

        public bool TrySetPaused(long id, bool paused, out ActionClock.Snapshot snapshot) =>
            _clock.TrySetPaused(id, paused, out snapshot);

        public bool TryCancel(long id, out ActionClock.Snapshot snapshot)
        {
            if (!_clock.TryCancel(id, out snapshot))
                return false;

            _markers.Cancel(_markerSession);
            _playback.Stop();
            return true;
        }

        internal event Action BindingDisabled;

        internal void ReleaseCompleted(long id)
        {
            if (Current.Id == id && Current.Status == ActionClock.State.Completed)
                _playback?.Stop();
        }

        private void OnDisable()
        {
            TryCancel(_clock.Current.Id, out _);
            _playback?.Dispose();
            _playback = null;
            _timeMap = null;
            _markers = null;
            BindingDisabled?.Invoke();
        }
    }
}

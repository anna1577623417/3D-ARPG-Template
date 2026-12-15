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
        private bool _masked;

        public ActionClock.Snapshot Current => _clock.Current;

        /// <summary>Processes replacement as old cancellation, new begin, then start markers.</summary>
        public Update StartOrReplace(AnimationClip clip, double duration, double clipStart, double clipEnd,
            IReadOnlyList<(double Progress, double Rate)> rate, IReadOnlyList<(double Progress, string Id)> markers)
            => StartOrReplace(clip, duration, clipStart, clipEnd, rate, markers, null, 0);

        internal Update StartOrReplace(AnimationClip clip, double duration, double clipStart, double clipEnd,
            IReadOnlyList<(double Progress, double Rate)> rate, IReadOnlyList<(double Progress, string Id)> markers,
            ClipPlayback movement, float fade, AvatarMask mask = null, float weight = 1)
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

            var playback = _playback ?? movement ?? new ClipPlayback(animator);
            try
            {
                // ClipPlayback validates the clip before touching the prior graph.
                float startTime = (float)preparedMap.SampleSeconds(0d);
                if (mask)
                    playback.PlayMasked(clip, mask, weight, fade, startTime);
                else
                {
                    playback.PlayFromCurrentPose(clip, fade);
                    playback.Seek(startTime);
                }
                _masked = mask != null;
            }
            catch
            {
                if (_playback == null && movement == null)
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

            float time = (float)_timeMap.SampleSeconds(snapshot.Progress);
            double delta = snapshot.Status == ActionClock.State.Paused ? 0 : elapsedSeconds;
            if (_masked)
                _playback.SampleMasked(time, delta);
            else
            {
                _playback.Seek(time);
                _playback.AdvancePoseFade(delta);
            }
            update = new Update(default, snapshot, _markers.Advance(_markerSession, snapshot.Progress));
            return true;
        }

        public bool TrySetPaused(long id, bool paused, out ActionClock.Snapshot snapshot) =>
            _clock.TrySetPaused(id, paused, out snapshot);

        public bool TryCancel(long id, out ActionClock.Snapshot snapshot) =>
            TryCancel(id, out snapshot, false);

        internal bool TryCancel(long id, out ActionClock.Snapshot snapshot, bool keepPose)
        {
            if (!_clock.TryCancel(id, out snapshot))
                return false;

            _markers.Cancel(_markerSession);
            if (!keepPose)
                _playback.Stop();
            return true;
        }

        internal event Action BindingDisabled;

        internal void ReleaseTerminal(long id, ClipPlayback movement)
        {
            if (Current.Id != id)
                return;
            if (_playback != movement)
                _playback?.Stop();
            _playback = null;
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

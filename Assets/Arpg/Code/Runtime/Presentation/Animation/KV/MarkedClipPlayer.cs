using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arpg.Presentation.Animation
{
    /// <summary>Only the current target delivers markers. Seek silently repositions its cursor.</summary>
    public sealed class MarkedClipPlayer : IDisposable
    {
        public sealed class Handle
        {
            internal Handle() { }
        }

        private readonly ClipPlayback _playback;
        private Handle _current;
        private (double Progress, string Id)[] _markers;
        private bool _loops;
        private double _phase;
        private float _speed = 1f;

        public MarkedClipPlayer(Animator animator) => _playback = new ClipPlayback(animator);

        public Handle Play(AnimationClip clip, float fade, IReadOnlyList<(double Progress, string Id)> markers)
        {
            if (!(fade >= 0) || float.IsInfinity(fade))
                throw new ArgumentOutOfRangeException(nameof(fade));
            if (!clip || clip.events.Length != 0)
                throw new ArgumentException("An event-free clip is required.", nameof(clip));
            if (markers == null)
                throw new ArgumentNullException(nameof(markers));
            var copy = new (double Progress, string Id)[markers.Count];
            for (int i = 0; i < copy.Length; i++)
            {
                copy[i] = markers[i];
                if (!(copy[i].Progress > 0 && copy[i].Progress <= 1) || string.IsNullOrWhiteSpace(copy[i].Id)
                    || (i > 0 && copy[i].Progress < copy[i - 1].Progress))
                    throw new ArgumentException("Use ordered markers in (0, 1].", nameof(markers));
            }
            _playback.StartClip(clip, fade, allowLoop: true);
            _current = new Handle();
            _markers = copy;
            _loops = clip.isLooping;
            _speed = 1f;
            _phase = 0;
            return _current;
        }

        /// <summary>Scale the current playback clock. Zero freezes the pose, fade and marker cursor.</summary>
        public bool SetSpeed(Handle handle, float multiplier)
        {
            if (handle == null || handle != _current)
                return false;
            if (!(multiplier >= 0f) || float.IsInfinity(multiplier))
                throw new ArgumentOutOfRangeException(nameof(multiplier));
            _speed = multiplier;
            return true;
        }

        public bool Seek(Handle handle, double phase)
        {
            if (handle == null || handle != _current)
                return false;
            if (!(phase >= 0 && phase <= 1))
                throw new ArgumentOutOfRangeException(nameof(phase));
            _phase = _loops && phase == 1 ? 0 : phase;
            _playback.SeekTarget((float)(_phase * _playback.DurationSeconds));
            return true;
        }

        public bool Advance(Handle handle, float seconds, List<string> crossed)
        {
            if (handle == null || handle != _current)
                return false;
            if (crossed == null)
                throw new ArgumentNullException(nameof(crossed));
            if (!(seconds >= 0) || float.IsInfinity(seconds))
                throw new ArgumentOutOfRangeException(nameof(seconds));
            float delta = seconds * _speed;
            if (float.IsInfinity(delta))
                throw new ArgumentOutOfRangeException(nameof(seconds));
            if (delta == 0)
                return true;
            double end = _phase + (double)delta / _playback.DurationSeconds;
            if (!_loops)
                end = Math.Min(1, end);
            double cycles = Math.Floor(end);
            if (_markers.Length > 0 && cycles * _markers.Length > int.MaxValue - crossed.Count)
                throw new ArgumentOutOfRangeException(nameof(seconds));
            _playback.Advance(delta);
            if (_markers.Length > 0)
                for (long cycle = 0; cycle <= cycles; cycle++)
                    foreach (var marker in _markers)
                        if (cycle + marker.Progress > _phase && cycle + marker.Progress <= end)
                            crossed.Add(marker.Id);
            _phase = _loops ? end - cycles : end;
            return true;
        }

        public void Dispose()
        {
            _current = null;
            _playback.Dispose();
        }
    }
}

using System;
using System.Collections.Generic;

namespace Arpg.Presentation.Animation
{
    /// <summary>Returns each configured occurrence once for a single monotonic action run.</summary>
    public sealed class ActionMarkerCursor
    {
        private readonly (double Progress, string Id)[] _markers;
        private long _sessionId;
        private int _next;
        private double _progress;
        private bool _active;

        public ActionMarkerCursor(IReadOnlyList<(double Progress, string Id)> markers)
        {
            if (markers == null)
                throw new ArgumentNullException(nameof(markers));

            _markers = new (double, string)[markers.Count];
            for (int i = 0; i < _markers.Length; i++)
            {
                var marker = markers[i];
                if (!(marker.Progress >= 0d && marker.Progress <= 1d) || string.IsNullOrWhiteSpace(marker.Id)
                    || (i > 0 && marker.Progress < _markers[i - 1].Progress))
                    throw new ArgumentException("Markers must be named and ordered by progress in [0, 1].", nameof(markers));
                _markers[i] = marker;
            }
        }

        public long Restart()
        {
            _sessionId = checked(_sessionId + 1);
            _next = 0;
            _progress = 0d;
            _active = true;
            return _sessionId;
        }

        public ReadOnlySpan<(double Progress, string Id)> Advance(long sessionId, double progress)
        {
            if (!_active || sessionId != _sessionId)
                return ReadOnlySpan<(double, string)>.Empty;
            if (!(progress >= _progress && progress <= 1d))
                throw new ArgumentOutOfRangeException(nameof(progress), "Active action progress must advance in [0, 1].");

            int first = _next;
            while (_next < _markers.Length && _markers[_next].Progress <= progress)
                _next++;

            _progress = progress;
            if (progress == 1d)
                _active = false;

            return new ReadOnlySpan<(double, string)>(_markers, first, _next - first);
        }

        public bool Cancel(long sessionId)
        {
            if (!_active || sessionId != _sessionId)
                return false;

            _active = false;
            return true;
        }
    }
}

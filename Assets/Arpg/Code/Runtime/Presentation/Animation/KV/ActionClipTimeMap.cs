using System;
using System.Collections.Generic;

namespace Arpg.Presentation.Animation
{
    /// <summary>Integrates a rate curve authored in normalized action time.</summary>
    public sealed class ActionClipTimeMap
    {
        private readonly double[] _progress;
        private readonly double[] _rate;
        private readonly double[] _area;
        private readonly double _startSeconds;
        private readonly double _endSeconds;

        public ActionClipTimeMap(double clipDuration, double clipStart, double clipEnd,
            IReadOnlyList<(double Progress, double Rate)> knots)
        {
            if (!IsFinite(clipDuration) || clipDuration <= 0d)
                throw new ArgumentOutOfRangeException(nameof(clipDuration));
            CheckProgress(clipStart, nameof(clipStart));
            CheckProgress(clipEnd, nameof(clipEnd));
            if (clipStart >= clipEnd)
                throw new ArgumentException("Clip range must have positive width.");
            if (knots == null)
                throw new ArgumentNullException(nameof(knots));
            if (knots.Count < 2 || knots[0].Progress != 0d || knots[knots.Count - 1].Progress != 1d)
                throw new ArgumentException("Rate knots must cover the action interval [0, 1].", nameof(knots));

            _progress = new double[knots.Count];
            _rate = new double[knots.Count];
            _area = new double[knots.Count];
            double peak = 0d;
            for (int i = 0; i < knots.Count; i++)
            {
                var knot = knots[i];
                CheckProgress(knot.Progress, nameof(knots));
                if (!IsFinite(knot.Rate) || knot.Rate < 0d || (i > 0 && knot.Progress <= _progress[i - 1]))
                    throw new ArgumentException("Knots require increasing positions and finite nonnegative rates.", nameof(knots));
                _progress[i] = knot.Progress;
                _rate[i] = knot.Rate;
                peak = Math.Max(peak, knot.Rate);
            }
            if (peak == 0d)
                throw new ArgumentException("The rate curve has no positive area.", nameof(knots));

            for (int i = 0; i < _rate.Length; i++)
            {
                _rate[i] /= peak;
                if (i > 0)
                    _area[i] = _area[i - 1] + (_progress[i] - _progress[i - 1]) * ((_rate[i - 1] + _rate[i]) * 0.5d);
            }
            if (_area[_area.Length - 1] <= 0d)
                throw new ArgumentException("The rate curve area cannot be represented.", nameof(knots));

            _startSeconds = clipDuration * clipStart;
            _endSeconds = clipDuration * clipEnd;
        }

        public double SampleSeconds(double actionProgress)
        {
            CheckProgress(actionProgress, nameof(actionProgress));
            if (actionProgress == 0d)
                return _startSeconds;
            if (actionProgress == 1d)
                return _endSeconds;

            int index = Array.BinarySearch(_progress, actionProgress);
            double area;
            if (index >= 0)
            {
                area = _area[index];
            }
            else
            {
                int right = ~index;
                int left = right - 1;
                double width = actionProgress - _progress[left];
                double fraction = width / (_progress[right] - _progress[left]);
                double rate = _rate[left] + (_rate[right] - _rate[left]) * fraction;
                area = _area[left] + width * ((_rate[left] + rate) * 0.5d);
            }

            return _startSeconds + (_endSeconds - _startSeconds) * (area / _area[_area.Length - 1]);
        }

        private static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);

        private static void CheckProgress(double progress, string name)
        {
            if (!(progress >= 0d && progress <= 1d))
                throw new ArgumentOutOfRangeException(name, "Progress must be in [0, 1].");
        }
    }
}

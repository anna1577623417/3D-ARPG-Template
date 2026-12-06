using System;

namespace Arpg.Presentation.Animation
{
    /// <summary>Maps a common gait phase to a clip using its two foot strikes.</summary>
    public sealed class GaitCycle
    {
        private readonly double _leftStrike;
        private readonly double _rightOffset;
        private readonly double _leftSupport;
        private readonly double _rightSupport;

        public GaitCycle(double leftStrike, double rightStrike, double leftToeOff, double rightToeOff)
        {
            CheckMarker(leftStrike, nameof(leftStrike));
            CheckMarker(rightStrike, nameof(rightStrike));
            CheckMarker(leftToeOff, nameof(leftToeOff));
            CheckMarker(rightToeOff, nameof(rightToeOff));

            _leftStrike = leftStrike;
            _rightOffset = Wrap(rightStrike - leftStrike);
            _leftSupport = Wrap(leftToeOff - leftStrike);
            _rightSupport = Wrap(rightToeOff - rightStrike);
            if (_rightOffset == 0d || _leftSupport == 0d || _rightSupport == 0d)
                throw new ArgumentException("Foot strikes must differ, and each toe-off must differ from its strike.");
        }

        /// <summary>Logical phase 0 is left strike and 0.5 is right strike.</summary>
        public double ToClipTime(double phase) => Wrap(_leftStrike + ToOffset(phase));

        public bool IsLeftSupporting(double phase) => ToOffset(phase) < _leftSupport;

        public bool IsRightSupporting(double phase) => Wrap(ToOffset(phase) - _rightOffset) < _rightSupport;

        private double ToOffset(double phase)
        {
            if (double.IsNaN(phase) || double.IsInfinity(phase))
                throw new ArgumentOutOfRangeException(nameof(phase));

            phase = Wrap(phase);
            return phase < 0.5d
                ? phase * 2d * _rightOffset
                : _rightOffset + (phase - 0.5d) * 2d * (1d - _rightOffset);
        }

        private static double Wrap(double value) => value - Math.Floor(value);

        private static void CheckMarker(double marker, string name)
        {
            if (!(marker >= 0d && marker < 1d))
                throw new ArgumentOutOfRangeException(name, "Contact markers must be in [0, 1).");
        }
    }
}

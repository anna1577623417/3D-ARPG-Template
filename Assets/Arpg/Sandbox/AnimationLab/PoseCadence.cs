using System;

namespace Arpg.Sandbox.Animation
{
    // One instance per actor. Only gates visual sampling, never the action clock or movement.
    internal sealed class PoseCadence
    {
        private readonly int _stride;
        private readonly int _slot;
        private readonly int _grace;
        private int _lastTick = -1;
        private int _lastVisible = -1;

        internal PoseCadence(int stride, int slot, int graceTicks)
        {
            if (stride < 1) throw new ArgumentOutOfRangeException(nameof(stride));
            if (slot < 0 || slot >= stride) throw new ArgumentOutOfRangeException(nameof(slot));
            if (graceTicks < 0) throw new ArgumentOutOfRangeException(nameof(graceTicks));
            _stride = stride;
            _slot = slot;
            _grace = graceTicks;
        }

        // On entry seek the current absolute pose once, without replaying skipped frames.
        internal bool ShouldSample(int tick, bool visible, bool poseChanged = false)
        {
            if (tick <= _lastTick) throw new InvalidOperationException("Expected a newer simulation tick.");
            _lastTick = tick;
            if (!visible)
                return _lastVisible >= 0 && tick - _lastVisible <= _grace && tick % _stride == _slot;

            bool entering = _lastVisible < 0 || tick - _lastVisible > 1;
            _lastVisible = tick;
            return entering || poseChanged || tick % _stride == _slot;
        }
    }
}

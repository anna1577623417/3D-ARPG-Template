using UnityEngine;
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
            _activeStride = _stride = stride;
            _slot = slot;
            _grace = graceTicks;
        }

        // Pass the active views for this actor. Closest visible bounds win.
        private readonly Plane[] _planes = new Plane[6];
        private int _activeStride;

        internal bool ShouldSampleViews(int tick, Camera[] cameras, Bounds bounds, float near,
            float far, bool melee, bool poseChanged = false)
        {
            if (cameras == null) throw new ArgumentNullException(nameof(cameras));
            if (!(near >= 0 && far > near && far < float.PositiveInfinity))
                throw new ArgumentOutOfRangeException(nameof(far));
            float closest = float.PositiveInfinity;
            foreach (var camera in cameras)
            {
                if (!camera || !camera.isActiveAndEnabled) continue;
                GeometryUtility.CalculateFrustumPlanes(camera, _planes);
                if (GeometryUtility.TestPlanesAABB(_planes, bounds))
                    closest = Mathf.Min(closest, bounds.SqrDistance(camera.transform.position));
            }
            bool visible = closest < float.PositiveInfinity;
            int stride = !visible ? _activeStride : melee || closest <= near * near ? 1 :
                closest <= far * far ? Math.Min(2, _stride) : _stride;
            return Decide(tick, visible, poseChanged || stride != _activeStride, stride);
        }

        // On entry seek the current absolute pose once, without replaying skipped frames.
        internal bool ShouldSample(int tick, bool visible, bool poseChanged = false)
        {
            return Decide(tick, visible, poseChanged, _stride);
        }

        private bool Decide(int tick, bool visible, bool poseChanged, int stride)
        {
            if (tick <= _lastTick) throw new InvalidOperationException("Expected a newer simulation tick.");
            _lastTick = tick;
            _activeStride = stride;
            if (!visible)
                return _lastVisible >= 0 && tick - _lastVisible <= _grace && tick % stride == _slot % stride;

            bool entering = _lastVisible < 0 || tick - _lastVisible > 1;
            _lastVisible = tick;
            return entering || poseChanged || tick % stride == _slot % stride;
        }
    }
}

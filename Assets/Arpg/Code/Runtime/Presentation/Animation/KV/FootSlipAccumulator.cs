using System;

namespace Arpg.Presentation.Animation
{
    /// <summary>Measures planar world-space displacement over consecutive support samples.</summary>
    public struct FootSlipAccumulator
    {
        private bool _wasSupporting;
        private double _lastX;
        private double _lastZ;

        public double DistanceMetres { get; private set; }

        public void Observe(double worldX, double worldZ, bool isSupporting)
        {
            if (double.IsNaN(worldX) || double.IsInfinity(worldX) ||
                double.IsNaN(worldZ) || double.IsInfinity(worldZ))
                throw new ArgumentOutOfRangeException(nameof(worldX), "World coordinates must be finite.");

            if (isSupporting && _wasSupporting)
            {
                double dx = worldX - _lastX;
                double dz = worldZ - _lastZ;
                DistanceMetres += Math.Sqrt(dx * dx + dz * dz);
            }

            _lastX = worldX;
            _lastZ = worldZ;
            _wasSupporting = isSupporting;
        }
    }
}

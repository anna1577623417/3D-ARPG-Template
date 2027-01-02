using System;

namespace Arpg.Presentation.Animation
{
    // Only these endpoints reach KV. All source coordinates are fractions of the full clip.
    public readonly struct CmvpPlaybackRange
    {
        public readonly double From, To;

        public CmvpPlaybackRange(double from, double to)
        {
            if (!(0 <= from && from < to && to <= 1))
                throw new ArgumentException("Expected a nonempty interval inside the clip.");
            From = from;
            To = to;
        }

        // The action's local interval is relative to the ACD source segment.
        public CmvpPlaybackRange Resolve(double localFrom, double localTo)
        {
            var local = new CmvpPlaybackRange(localFrom, localTo);
            return new CmvpPlaybackRange(At(local.From), At(local.To));
        }

        private double At(double p) => p == 1 ? To : From + (To - From) * p;

        // Old definitions store absolute clip fractions. Never clamp or trim on migration.
        public CmvpPlaybackRange Localize(double from, double to)
        {
            if (from < From || to > To) throw new ArgumentException("Action exceeds source segment.");
            return new CmvpPlaybackRange((from - From) / (To - From), (to - From) / (To - From));
        }
    }
}

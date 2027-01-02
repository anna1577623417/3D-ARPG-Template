using System;
using UnityEngine;

namespace Arpg.Presentation.Animation
{
    public sealed class CmvpActionDraft : ScriptableObject
    {
        [Serializable]
        public struct Point
        {
            public float Progress, Rate;
            public Point(float progress, float rate) { Progress = progress; Rate = rate; }
        }

        public string StableId;
        public CmvpClipSource Source;
        public float Duration = 1;
        public bool Fit = true;
        public double PlaybackFrom, PlaybackTo = 1; // Relative to Source, not the raw clip.
        public Point[] Rates = { new Point(0, 1), new Point(1, 1) };
        public float TrackProgress = .5f;

        // Read-only bridge. Old Cue semantics require separate review.
        public static CmvpFitPlan ReadSettings(ActionClipDefinition old)
        {
            if (!old) throw new ArgumentNullException(nameof(old));
            old.CreatePreviewMap();
            return new CmvpFitPlan(old.Clip, old.Duration, old.From, old.To, null, old.ReadRates());
        }

        public void ImportTiming(ActionClipDefinition old, CmvpClipSource source)
        {
            RequireFit();
            var plan = ReadSettings(old);
            if (!source || source.Clip != plan.Clip)
                throw new ArgumentException("Incompatible source clip.");
            var local = new CmvpPlaybackRange(source.From, source.To).Localize(plan.From, plan.To);
            var rates = Array.ConvertAll(plan.CopyRates(), r => new Point((float)r.Progress, (float)r.Rate));
            Source = source;
            Duration = old.Duration;
            PlaybackFrom = local.From;
            PlaybackTo = local.To;
            Rates = rates;
        }

        // Validate both drafts before exposing either plan. IDs are scoped to this rehearsal pair.
        public static (CmvpFitPlan First, CmvpFitPlan Second) CompilePair(CmvpActionDraft a, CmvpActionDraft b)
        {
            if (!a || !b) throw new ArgumentException("Missing action.", !a ? "First" : "Second");
            if (!a.Source || !b.Source || a.Source != b.Source)
                throw new ArgumentException("Expected one shared source.", !a.Source ? "First.Source" : "Second.Source");
            if (string.IsNullOrWhiteSpace(a.Source.StableId))
                throw new ArgumentException("Missing source identity.", "Source.StableId");
            if (string.IsNullOrWhiteSpace(a.StableId) || string.IsNullOrWhiteSpace(b.StableId) ||
                a.StableId == b.StableId)
                throw new ArgumentException("Expected distinct action IDs.",
                    string.IsNullOrWhiteSpace(a.StableId) ? "First.StableId" : "Second.StableId");
            return (a.Compile("First."), b.Compile("Second."));
        }

        private void RequireFit()
        {
            if (!Fit) throw new NotSupportedException("Unlocked timing requires a separate decision.");
        }

        public CmvpFitPlan Compile() => Compile("");

        private CmvpFitPlan Compile(string path)
        {
            RequireFit();
            if (!Source) throw new ArgumentException("Missing source.", path + nameof(Source));
            if (!Source.Clip || Source.Clip.empty || Source.Clip.isLooping ||
                Source.Clip.legacy || Source.Clip.events.Length != 0)
                throw new ArgumentException("Expected a bound, non-looping action without native events.", path + "Source.Clip");
            if (!(Duration > 0 && Duration < float.PositiveInfinity))
                throw new ArgumentException("Expected finite positive seconds.", path + nameof(Duration));
            if (!(TrackProgress >= 0 && TrackProgress <= 1))
                throw new ArgumentException("Expected normalized progress.", path + nameof(TrackProgress));
            CmvpPlaybackRange source, segment;
            try { source = new CmvpPlaybackRange(Source.From, Source.To); }
            catch (ArgumentException e) { throw new ArgumentException(e.Message, path + "Source.From/To", e); }
            try { segment = source.Resolve(PlaybackFrom, PlaybackTo); }
            catch (ArgumentException e) { throw new ArgumentException(e.Message, path + "PlaybackFrom/PlaybackTo", e); }
            if (Rates == null) throw new ArgumentException("Missing rates.", path + nameof(Rates));
            try
            {
                return new CmvpFitPlan(Source.Clip, Duration, segment.From, segment.To, TrackProgress,
                    Array.ConvertAll(Rates, p => ((double)p.Progress, (double)p.Rate)));
            }
            catch (ArgumentException e) { throw new ArgumentException(e.Message, path + nameof(Rates), e); }
        }
    }

    public sealed class CmvpFitPlan
    {
        public readonly AnimationClip Clip;
        public readonly double Duration, From, To;
        public readonly double? TrackSeconds;
        private readonly (double Progress, double Rate)[] _rates;
        private readonly ActionClipTimeMap _map;

        internal CmvpFitPlan(AnimationClip clip, double duration, double from, double to,
            double? track, (double Progress, double Rate)[] rates)
        {
            if (!(duration > 0 && duration < double.PositiveInfinity && (!track.HasValue || track >= 0 && track <= 1)))
                throw new ArgumentException("Invalid duration or normalized track.");
            _map = new ActionClipTimeMap(clip.length, from, to, rates);
            Clip = clip;
            Duration = duration;
            From = from;
            To = to;
            TrackSeconds = duration * track;
            _rates = rates;
        }

        public double Sample(double elapsed) => _map.SampleSeconds(elapsed / Duration);
        public (double Progress, double Rate)[] CopyRates() => ((double, double)[])_rates.Clone();
    }
}

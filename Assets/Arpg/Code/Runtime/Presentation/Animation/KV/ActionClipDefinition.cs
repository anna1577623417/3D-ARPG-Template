using System;
using UnityEngine;

namespace Arpg.Presentation.Animation
{
    [CreateAssetMenu(menuName = "ARPG/Animation/Action Clip")]
    public sealed class ActionClipDefinition : ScriptableObject
    {
        [Serializable]
        private struct Knot
        {
            public float Progress;
            public float Rate;
        }

        [Serializable]
        private struct Cue
        {
            public float Progress;
            public string Id;
        }

        [SerializeField] private AnimationClip _clip;
        [SerializeField, Min(0)] private float _duration = 1f;
        [SerializeField, Range(0, 1)] private float _from;
        [SerializeField, Range(0, 1)] private float _to = 1f;
        [SerializeField] private Knot[] _rates = { new Knot { Rate = 1 }, new Knot { Progress = 1, Rate = 1 } };
        [SerializeField] private Cue[] _markers = Array.Empty<Cue>();

        public AnimationClip Clip => _clip;
        public float Duration => _duration;
        public float From => _from;
        public float To => _to;
        public (double Progress, double Rate)[] ReadRates() =>
            Array.ConvertAll(_rates, point => ((double)point.Progress, (double)point.Rate));
        public (double Progress, string Id)[] ReadMarkers() =>
            Array.ConvertAll(_markers, point => ((double)point.Progress, point.Id));

        public ActionClipTimeMap CreatePreviewMap()
        {
            if (!_clip || _clip.empty || _clip.isLooping || _clip.legacy || _clip.events.Length != 0)
                throw new ArgumentException("Select a non-looping action clip without native events.");
            if (!(_duration > 0) || float.IsInfinity(_duration))
                throw new ArgumentException("Action duration must be finite and positive.");
            _ = new ActionMarkerCursor(ReadMarkers());
            return new ActionClipTimeMap(_clip.length, _from, _to, ReadRates());
        }
    }
}

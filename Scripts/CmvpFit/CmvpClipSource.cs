using UnityEngine;

namespace Arpg.Presentation.Animation
{
    // Isolated experiment. Source settings have no action duration or clock.
    public sealed class CmvpClipSource : ScriptableObject
    {
        public string StableId;
        public AnimationClip Clip;
        public float From, To = 1;
    }
}

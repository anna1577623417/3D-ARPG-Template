#if UNITY_EDITOR
using System;
using System.Linq;
using Arpg.Presentation.Animation;
using UnityEditor;
using UnityEngine;

namespace Arpg.Sandbox.Animation
{
    // Editor-only. A Humanoid source and a disposable Generic copy of the same prefab.
    public static class RigLayerSampler
    {
        public static AnimationClip UpperBody(Animator source, AnimationClip action, AvatarMask mask)
        {
            if (!source.isHuman || !action.humanMotion) throw new ArgumentException("Expected a Humanoid source");
            var root = source.transform;
            var spine = source.GetBoneTransform(HumanBodyBones.Spine);
            var neck = source.GetBoneTransform(HumanBodyBones.Neck);
            if (!spine || !neck) throw new ArgumentException("Missing spine/neck");
            var bones = spine.GetComponentsInChildren<Transform>()
                .Where(t => !t.IsChildOf(neck) && t.GetComponent<Renderer>() == null).ToArray();
            var paths = bones.Select(t => AnimationUtility.CalculateTransformPath(t, root)).ToArray();
            mask.AddTransformPath(root, true);
            for (int j = 0; j < mask.transformCount; j++)
                mask.SetTransformActive(j, Array.IndexOf(paths, mask.GetTransformPath(j)) >= 0);

            var curves = Enumerable.Range(0, bones.Length * 4).Select(_ => new AnimationCurve()).ToArray();
            var previous = new Quaternion[bones.Length];
            using (var player = new ClipPlayback(source))
            {
                player.Play(action);
                for (int i = 0; i <= Mathf.CeilToInt(action.length * 60); i++)
                {
                    float t = Mathf.Min(action.length, i / 60f);
                    player.Seek(t);
                    for (int j = 0; j < bones.Length; j++)
                    {
                        var q = bones[j].localRotation;
                        if (Quaternion.Dot(q, previous[j]) < 0) q = new Quaternion(-q.x,-q.y,-q.z,-q.w);
                        previous[j] = q;
                        for (int axis = 0; axis < 4; axis++) curves[4*j+axis].AddKey(t, q[axis]);
                    }
                }
            }
            var clip = new AnimationClip { frameRate = 60, name = action.name + "_Upper" };
            var bindings = curves.Select((_,i) => EditorCurveBinding.FloatCurve(paths[i/4], typeof(Transform),
                "m_LocalRotation." + "xyzw"[i%4])).ToArray();
            AnimationUtility.SetEditorCurves(clip, bindings, curves);
            clip.EnsureQuaternionContinuity();
            return clip;
        }

        static float PoseError(Transform[] legs, Quaternion[] outgoing)
        {
            float error = 0;
            for (int j = 0; j < legs.Length; j++)
            {
                float angle = Quaternion.Angle(legs[j].localRotation, outgoing[j]);
                error += angle * angle;
            }
            return error;
        }

        public static AnimationClip ClosestStart(GameObject sample, Transform[] legs, Quaternion[] outgoing,
            params AnimationClip[] variants)
        {
            if (sample.GetComponent<Animator>() || legs.Length != outgoing.Length || legs.Length == 0 ||
                variants.Length == 0 || variants.Any(c => !c || c.humanMotion))
                throw new ArgumentException("Expected Generic variants and a separate Transform-only sampler");
            return variants.OrderBy(c =>
            {
                c.SampleAnimation(sample, 0);
                return PoseError(legs, outgoing);
            }).First();
        }

        // Compare local joint rotations, independent of the actor's world position.
        public static float MatchEntry(GameObject sample, Transform[] legs, Quaternion[] outgoing, AnimationClip loop)
        {
            if (sample.GetComponent<Animator>() || loop.humanMotion || legs.Length != outgoing.Length || legs.Length == 0)
                throw new ArgumentException("Expected a separate Transform-only sampler and matching leg arrays");
            float best = float.PositiveInfinity, time = 0;
            for (int frame = 0; frame < loop.length * loop.frameRate; frame++)
            {
                float t = frame / loop.frameRate;
                loop.SampleAnimation(sample, t);
                float error = PoseError(legs, outgoing);
                if (error < best) { best = error; time = t; }
            }
            return time;
        }
    }
}
#endif

using UnityEngine;

namespace Arpg.Sandbox.Animation
{
    public enum MaskMode { Original = 1, KeepHead, ArmsOnly, Stabilize }

    public static class HumanoidMaskPreview
    {
        public static AvatarMask Create(MaskMode mode = MaskMode.KeepHead)
        {
            var mask = new AvatarMask();
            for (var part = AvatarMaskBodyPart.Root; part < AvatarMaskBodyPart.LastBodyPart; part++)
                mask.SetHumanoidBodyPartActive(part,
                    part == AvatarMaskBodyPart.LeftArm || part == AvatarMaskBodyPart.RightArm ||
                    part == AvatarMaskBodyPart.LeftFingers || part == AvatarMaskBodyPart.RightFingers ||
                    (part == AvatarMaskBodyPart.Body && mode != MaskMode.ArmsOnly) ||
                    (part == AvatarMaskBodyPart.Head && mode == MaskMode.Original));
            return mask;
        }

        // Preview-only after graph evaluation. Share the correction across neck and head.
        public static void Stabilize(Animator actor, Quaternion target)
        {
            var head = actor.GetBoneTransform(HumanBodyBones.Head);
            var neck = actor.GetBoneTransform(HumanBodyBones.Neck);
            var delta = target * Quaternion.Inverse(head.rotation);
            if (neck) neck.rotation = Quaternion.Slerp(Quaternion.identity, delta, .5f) * neck.rotation;
            head.rotation = target;
        }
    }
}

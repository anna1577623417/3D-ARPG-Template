#if UNITY_EDITOR
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Arpg.Tests.Animation
{
    public sealed class SuperheroRigTests
    {
        internal const string Folder = "Assets/Arpg/Content/Characters/SuperheroMale/";
        internal const string Player = Folder + "PF_SuperheroPlayer.prefab";
        private const string Source = "Assets/ThirdParty/Quaternius/SuperheroMale/Superhero_Male_FullBody.fbx";

        [TestCase("Player")]
        [TestCase("Ally")]
        [TestCase("Enemy")]
        [TestCase("White")]
        public void VariantSharesHumanoidAndSkin(string role)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(Source);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + $"PF_Superhero{role}.prefab");
            var material = AssetDatabase.LoadAssetAtPath<Material>(Folder + $"MAT_Superhero{role}.mat");
            Assert.That(material && material.shader && material.shader.name == "Standard");
            var instance = Object.Instantiate(prefab);
            try
            {
                var animator = instance.GetComponent<Animator>();
                Assert.That(animator.avatar, Is.EqualTo(source.GetComponent<Animator>().avatar));
                Assert.That(animator.isHuman && animator.avatar.isValid && !animator.applyRootMotion);
                Assert.That(animator.runtimeAnimatorController, Is.Null);
                var skins = instance.GetComponentsInChildren<SkinnedMeshRenderer>();
                Assert.That(skins.Length, Is.EqualTo(3));
                CollectionAssert.AreEquivalent(source.GetComponentsInChildren<SkinnedMeshRenderer>().Select(r => r.sharedMesh),
                    skins.Select(r => r.sharedMesh));
                foreach (var skin in skins)
                {
                    Assert.That(skin.bones.All(b => b && b.IsChildOf(instance.transform)));
                    Assert.That(skin.bones.Length, Is.EqualTo(skin.sharedMesh.bindposes.Length));
                    var weights = skin.sharedMesh.boneWeights;
                    Assert.That(weights.Length, Is.EqualTo(skin.sharedMesh.vertexCount));
                    var maxError = weights.Max(w => Mathf.Abs(1 - (w.weight0 + w.weight1 + w.weight2 + w.weight3)));
                    Debug.Log($"Skin audit {skin.name} vertices={weights.Length} maxWeightError={maxError}");
                    Assert.That(maxError, Is.LessThan(0.001f));
                    Assert.That(skin.sharedMaterials.All(m => m == material));
                }
                for (int i = 0; i < (int)HumanBodyBones.LastBone; i++)
                {
                    var bone = (HumanBodyBones)i;
                    if (bone == HumanBodyBones.Jaw || bone == HumanBodyBones.LeftEye || bone == HumanBodyBones.RightEye)
                        continue;
                    Assert.That(animator.GetBoneTransform(bone), Is.Not.Null, bone.ToString());
                }
            }
            finally { Object.DestroyImmediate(instance); }
        }
    }
}
#endif

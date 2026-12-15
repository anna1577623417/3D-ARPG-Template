#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Arpg.Sandbox.Animation
{
    // Generated assets stay with the licensed local inputs.
    public static class PreviewPropBuilder
    {
        const string Folder = "Assets/KvLocalHumanoid/";
        public const string Prefab = Folder + "PF_KnightPreview.prefab";
        public const string DefaultAttack = "straight_sword_main_light_attack_01";
        public const string Release = "straight_sword_main_charged_attack_01_release";

        // Run before creating the live graph. Sample once, then keep a rigid local socket.
        public static PreviewHandProp MountRelease(Animator actor, AnimationClip release)
        {
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(Prefab))
                throw new System.IO.FileNotFoundException(Prefab);
            using var calibration = new Arpg.Presentation.Animation.ClipPlayback(actor);
            calibration.Play(release);
            calibration.Seek(0);
            var grip = actor.gameObject.AddComponent<PreviewHandProp>();
            grip.Mount();
            grip.FitClosedPose();
            return grip;
        }

        [MenuItem("Tools/ARPG/Build local Knight preview")]
        public static void Build()
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "Longsword_Knight.fbx");
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "T_Longsword_Knight.png");
            if (!model || !texture) throw new System.IO.FileNotFoundException("Missing local Knight FBX or texture");
            if (AssetDatabase.LoadMainAssetAtPath(Prefab)) return;
            var root = new GameObject("PF_KnightPreview");
            try
            {
                var child = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                var renderer = child.GetComponentInChildren<MeshRenderer>();
                var b = renderer.bounds;
                Debug.Log($"Knight source {b} pivot={child.transform.position}");
                var axis = b.size.x > b.size.y ? Vector3.right : Vector3.up;
                if (b.size.z > Mathf.Max(b.size.x, b.size.y)) axis = Vector3.forward;
                if (Vector3.Dot(b.center, axis) < 0) axis = -axis;
                child.transform.rotation = Quaternion.FromToRotation(axis, Vector3.up) * child.transform.rotation;
                child.transform.localScale *= 1.06f / b.size.magnitude;
                const string path = Folder + "MAT_KnightPreview.mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!material)
                {
                    material = new Material(Shader.Find("Standard")) { mainTexture = texture };
                    AssetDatabase.CreateAsset(material, path);
                }
                renderer.sharedMaterial = material;
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                Debug.Log($"Knight final {renderer.bounds}");
                if (!PrefabUtility.SaveAsPrefabAsset(root, Prefab)) throw new System.IO.IOException(Prefab);
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
#endif

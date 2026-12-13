using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arpg.Sandbox.Animation
{
    // Visual-only socket. The Animator owns the pose; this component never writes bones.
    [DisallowMultipleComponent, RequireComponent(typeof(Animator))]
    public sealed class PreviewHandProp : MonoBehaviour
    {
        [SerializeField] private GameObject _visualPrefab;
        [SerializeField] private Vector3 _offset;
        [SerializeField] private Vector3 _rotation;
        [SerializeField, Min(.01f)] private float _size = 1;
        private Mesh _mesh;
        private Material[] _materials;
        public Transform Socket { get; private set; }
        public Transform Visual { get; private set; }

        private void Start()
        {
            if (!Socket) Mount();
        }

        public void Mount()
        {
            if (Socket) return;
            var animator = GetComponent<Animator>();
            if (!animator.isHuman)
                throw new InvalidOperationException("A Humanoid avatar is required.");
            var hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            var index = animator.GetBoneTransform(HumanBodyBones.RightIndexProximal);
            var little = animator.GetBoneTransform(HumanBodyBones.RightLittleProximal);
            if (!hand || !index || !little)
                throw new InvalidOperationException("Missing right hand or finger references.");
            Vector3 across = index.position - little.position;
            Vector3 palm = (index.position + little.position) * .5f - hand.position;
            Vector3 normal = Vector3.Cross(across, palm);
            if (normal.sqrMagnitude < 1e-10f)
                throw new InvalidOperationException("Invalid palm frame.");
            Socket = new GameObject("PreviewRightHand").transform;
            Socket.SetParent(hand, false);
            Socket.SetPositionAndRotation(hand.position + palm * .88f, Quaternion.LookRotation(normal, across));
            float scale = animator.humanScale / Mathf.Abs(hand.lossyScale.x);
            Socket.localScale = Vector3.one * scale;
            var visual = _visualPrefab;
#if UNITY_EDITOR
            if (!visual) visual = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(PreviewPropBuilder.Prefab);
#endif
            Replace(visual);
        }

        // Calibrate once on a closed reference pose, never follow transient finger motion.
        public void FitClosedPose()
        {
            if (!Socket) throw new InvalidOperationException("Mount before calibration.");
            var animator = GetComponent<Animator>();
            Vector3 Position(HumanBodyBones bone)
            {
                var t = animator.GetBoneTransform(bone);
                if (!t) throw new InvalidOperationException($"Missing finger bone {bone}");
                return t.position;
            }
            var center = Vector3.zero;
            var line = Vector3.zero;
            var fingers = new[] { HumanBodyBones.RightIndexProximal, HumanBodyBones.RightMiddleProximal,
                HumanBodyBones.RightRingProximal, HumanBodyBones.RightLittleProximal };
            for (int i = 0; i < fingers.Length; i++)
            {
                var start = Position(fingers[i]);
                var end = Position(fingers[i] + 2);
                center += (start + end) * .125f;
                line += (3 - 2 * i) * start;
            }
            var normal = Vector3.Cross(line, center - Socket.parent.position);
            if (normal.sqrMagnitude < 1e-10f) throw new InvalidOperationException("Invalid finger frame.");
            // Starter Armature: move off the distal joints toward the palm.
            var inset = Vector3.ProjectOnPlane(Socket.parent.position - center, line).normalized;
            Socket.SetPositionAndRotation(center + inset * (.006f * animator.humanScale),
                Quaternion.LookRotation(normal, line));
        }

        // Supply a visual-only prefab with its pivot at the socket. Null restores the crystal.
        public void Replace(GameObject prefab)
        {
            if (!Socket) throw new InvalidOperationException("Mount before replacing the visual.");
            var next = prefab ? Instantiate(prefab, Socket, false) : Crystal();
            next.transform.localPosition = _offset;
            next.transform.localRotation = Quaternion.Euler(_rotation);
            next.transform.localScale *= _size;
#if UNITY_EDITOR
            if (prefab && UnityEditor.AssetDatabase.GetAssetPath(prefab) == PreviewPropBuilder.Prefab)
                next.transform.localScale = Vector3.Scale(next.transform.localScale, new Vector3(.8f, 1, .8f));
#endif
            if (Visual)
            {
                Visual.gameObject.SetActive(false);
                Destroy(Visual.gameObject);
            }
            Visual = next.transform;
        }

        private GameObject Crystal()
        {
            if (!_mesh)
            {
                var shader = Shader.Find("Unlit/Color");
                if (!shader) throw new InvalidOperationException("Preview needs the built-in Unlit/Color shader.");
                _materials = new Material[3];
                var colors = new[] { new Color32(43, 68, 111, 255), new Color32(255, 197, 79, 255),
                    new Color32(64, 255, 211, 255) };
                for (int i = 0; i < colors.Length; i++)
                    _materials[i] = new Material(shader) { color = colors[i] };
                _mesh = CreateCrystal();
            }
            var obj = new GameObject("CrystalFocus");
            obj.transform.SetParent(Socket, false);
            obj.AddComponent<MeshFilter>().sharedMesh = _mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterials = _materials;
            return obj;
        }

        private static Mesh CreateCrystal()
        {
            var points = new List<Vector3>();
            var faces = new[] { new List<int>(), new List<int>(), new List<int>() };
            void Band(int material, float y, float radius, float top, float upper)
            {
                int first = points.Count;
                var tris = faces[material];
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4;
                    var radial = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    points.Add(Vector3.up * y + radial * radius);
                    points.Add(Vector3.up * top + radial * upper);
                    int p = first + i * 2, q = first + (i + 1) % 8 * 2;
                    tris.AddRange(new[] { p, p + 1, q, q, p + 1, q + 1 });
                }
            }
            Band(1, -.15f, 0, -.11f, .035f);
            Band(1, -.11f, .035f, -.08f, .018f);
            Band(0, -.08f, .018f, .34f, .025f);
            Band(1, .1f, .025f, .135f, .025f);
            Band(1, .32f, .024f, .40f, .08f);
            Band(1, .40f, .08f, .425f, .045f);
            Band(2, .425f, .045f, .51f, .085f);
            Band(2, .51f, .085f, .65f, 0);
            var mesh = new Mesh { name = "PreviewCrystal", subMeshCount = 3 };
            mesh.SetVertices(points);
            for (int i = 0; i < faces.Length; i++) mesh.SetTriangles(faces[i], i);
            mesh.RecalculateNormals();
            return mesh;
        }

        private void OnDisable()
        {
            if (Socket) Socket.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            if (Socket) Socket.gameObject.SetActive(true);
        }

        private void OnDestroy()
        {
            if (Socket) Destroy(Socket.gameObject);
            if (_mesh) Destroy(_mesh);
            if (_materials != null)
                foreach (var material in _materials) Destroy(material);
        }
    }
}

#if UNITY_EDITOR
using System;
using Arpg.Presentation.Animation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Arpg.Tests.Animation
{
    public sealed class CmvpFitEditModeTests
    {
        private CmvpActionDraft _a, _b;
        private CmvpClipSource _source;

        [SetUp]
        public void SetUp()
        {
            _source = ScriptableObject.CreateInstance<CmvpClipSource>();
            _source.StableId = "sample.clip";
            _source.Clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(
                "Assets/Arpg/Sandbox/AnimationLab/ANIM_MarkerRise.anim");
            _a = ScriptableObject.CreateInstance<CmvpActionDraft>();
            _b = ScriptableObject.CreateInstance<CmvpActionDraft>();
            _a.Source = _b.Source = _source;
            _a.StableId = "sample.a";
            _b.StableId = "sample.b";
            _a.Duration = 2;
        }

        [TearDown]
        public void Release()
        {
            foreach (var obj in new Object[] { _a, _b, _source })
                if (obj && !EditorUtility.IsPersistent(obj)) Object.DestroyImmediate(obj);
        }

        [TestCase("Punch")]
        [TestCase("QuickJab")]
        public void ReadExistingSettings(string name)
        {
            var old = AssetDatabase.LoadAssetAtPath<ActionClipDefinition>(
                "Assets/Arpg/Content/Characters/RobotExpressive/SO_" + name + ".asset");
            string before = EditorJsonUtility.ToJson(old);
            var plan = CmvpActionDraft.ReadSettings(old);
            Assert.That(plan.TrackSeconds, Is.Null);
            Assert.That(plan.Clip, Is.EqualTo(old.Clip));
            Assert.That(plan.Duration, Is.EqualTo(old.Duration));
            var map = old.CreatePreviewMap();
            for (int i = 0; i <= 100; i++)
                Assert.That(plan.Sample(plan.Duration * (i / 100d)),
                    Is.EqualTo(map.SampleSeconds(i / 100d)).Within(1e-7));
            Assert.That(EditorJsonUtility.ToJson(old), Is.EqualTo(before));
            Assert.That(EditorUtility.IsDirty(old), Is.False);
        }

        [Test]
        public void FitPreservesTrackAndDoesNotAccumulate()
        {
            Assert.That(_a.Fit && _b.Fit, Is.True);
            var initial = _a.Compile();
            Assert.That(initial.TrackSeconds, Is.EqualTo(1));
            double speed = initial.Sample(.5) / .5;
            for (int i = 0; i < 100; i++)
            {
                _a.Duration = 1;
                var fast = _a.Compile();
                Assert.That(fast.TrackSeconds, Is.EqualTo(.5));
                Assert.That(fast.Sample(.25) / .25, Is.EqualTo(2 * speed).Within(1e-7));
                _a.Duration = 2;
                Assert.That(_a.Compile().Sample(1), Is.EqualTo(.5).Within(1e-7));
            }
            _a.Rates[0].Rate = 0;
            Assert.That(initial.Sample(1), Is.EqualTo(.5).Within(1e-7));
            Assert.That(_b.Compile().Sample(.5), Is.EqualTo(.5).Within(1e-7));
            Assert.That(_a.Compile().Sample(1), Is.EqualTo(.25).Within(1e-7));
        }

        [Test]
        public void CroppedRampWithDwell()
        {
            _source.From = .25f;
            _source.To = .75f;
            _a.Rates = new[] { new CmvpActionDraft.Point(0, 0), new CmvpActionDraft.Point(.5f, 0),
                new CmvpActionDraft.Point(1, 2) };
            var plan = _a.Compile();
            // Normalized integral after the dwell is (2p-1)^2.
            for (int i = 0; i <= 100; i++)
            {
                double p = i / 100d;
                double expected = .25 + .5 * Math.Pow(Math.Max(0, 2 * p - 1), 2);
                Assert.That(plan.Sample(2 * p), Is.EqualTo(expected).Within(1e-7));
            }
        }

        [Test]
        public void InvalidEditsCannotReplacePublishedPlan()
        {
            var published = _a.Compile();
            var original = published;
            void Reject()
            {
                Assert.Catch<ArgumentException>(() => published = _a.Compile());
                Assert.That(published, Is.SameAs(original));
                Assert.That(published.Sample(1), Is.EqualTo(.5).Within(1e-7));
            }
            _a.Duration = 0; Reject();
            _a.Duration = float.NaN; Reject();
            _a.Duration = 2;
            _source.From = 1; Reject();
            _source.From = 0;
            _a.Rates[0].Rate = -1; Reject();
            _a.Rates[0].Rate = 0;
            _a.Rates[1].Rate = 0; Reject();
            _a.Rates[1].Rate = 1;
            _a.Source = null; Reject();
            _a.Source = _source;
            _source.Clip = null; Reject();
        }

        [Test]
        public void SaveUnloadAndResolveSharedSource()
        {
            string path = "Assets/Cmvp" + Guid.NewGuid().ToString("N");
            AssetDatabase.CreateFolder("Assets", path.Substring(7));
            try
            {
                AssetDatabase.CreateAsset(_source, path + "/Clip.asset");
                AssetDatabase.CreateAsset(_a, path + "/A.asset");
                AssetDatabase.CreateAsset(_b, path + "/B.asset");
                AssetDatabase.SaveAssets();
                string guid = AssetDatabase.AssetPathToGUID(path + "/Clip.asset");
                Resources.UnloadAsset(_a);
                Resources.UnloadAsset(_b);
                Resources.UnloadAsset(_source);
                Assert.That(!_a && !_b && !_source, Is.True);
                _a = AssetDatabase.LoadAssetAtPath<CmvpActionDraft>(path + "/A.asset");
                _b = AssetDatabase.LoadAssetAtPath<CmvpActionDraft>(path + "/B.asset");
                Assert.That(_a.StableId, Is.EqualTo("sample.a"));
                Assert.That(_b.StableId, Is.EqualTo("sample.b"));
                Assert.That(_a.Source, Is.SameAs(_b.Source));
                Assert.That(_a.Source.StableId, Is.EqualTo("sample.clip"));
                Assert.That(AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(_a.Source)), Is.EqualTo(guid));
                Assert.That(_a.Compile().Duration, Is.EqualTo(2));
                Assert.That(_b.Compile().Duration, Is.EqualTo(1));
            }
            finally { AssetDatabase.DeleteAsset(path); }
        }
    }
}
#endif

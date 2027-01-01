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

        private static ActionClipDefinition Old(string name) =>
            AssetDatabase.LoadAssetAtPath<ActionClipDefinition>(
                "Assets/Arpg/Content/Characters/RobotExpressive/SO_" + name + ".asset");

        private void ShareOriginalClip()
        {
            var punch = Old("Punch");
            var jab = Old("QuickJab");
            Assert.That(punch.Clip, Is.SameAs(jab.Clip));
            Assert.That((punch.From, punch.To), Is.Not.EqualTo((jab.From, jab.To)));
            _source.Clip = punch.Clip;
            _a.ImportTiming(punch, _source);
            _b.ImportTiming(jab, _source);
        }

        [Test]
        public void SourceAndActionIntervalsComposeOnce()
        {
            // ACI02 uses absolute seconds. Express the 0.4–1.6 s action inside 0.2–2 s.
            var source = new CmvpPlaybackRange(.2 / 2.4, 2 / 2.4);
            var local = source.Localize(.4 / 2.4, 1.6 / 2.4);
            var span = source.Resolve(local.From, local.To);
            Assert.That(span.From * 2.4, Is.EqualTo(.4).Within(1e-12));
            Assert.That(span.To * 2.4, Is.EqualTo(1.6).Within(1e-12));
            Assert.That((span.To - span.From) * 2.4 / .9, Is.EqualTo(4d / 3).Within(1e-12));
            _source.From = .125f;
            _source.To = .875f;
            _a.PlaybackFrom = .25;
            _a.PlaybackTo = .75;
            var plan = _a.Compile();
            Assert.That(plan.From, Is.EqualTo(.3125));
            Assert.That(plan.To, Is.EqualTo(.6875));
            Assert.Throws<ArgumentException>(() => source.Localize(0, 1));
            Assert.Throws<ArgumentException>(() => source.Resolve(double.NaN, 1));
            Assert.Throws<ArgumentException>(() => source.Resolve(.9, .9));
            Assert.Throws<ArgumentException>(() => source.Resolve(-.01, .8));
            Assert.Throws<ArgumentException>(() => source.Resolve(0, 1.01));
            Assert.Throws<ArgumentException>(() => source.Resolve(0, double.Epsilon));
        }

        [Test]
        public void SharedSourcePreservesBothOldMaps()
        {
            ShareOriginalClip();
            var pair = CmvpActionDraft.CompilePair(_a, _b);
            void Compare(ActionClipDefinition old, CmvpFitPlan plan)
            {
                var reference = old.CreatePreviewMap();
                Assert.That(plan.Duration, Is.EqualTo(old.Duration));
                for (int i = 0; i <= 256; i++)
                    Assert.That(plan.Sample(plan.Duration * i / 256),
                        Is.EqualTo(reference.SampleSeconds(i / 256d)).Within(1e-7));
            }
            Compare(Old("Punch"), pair.First);
            Compare(Old("QuickJab"), pair.Second);
            var snapshot = pair.Second.Sample(pair.Second.Duration / 2);
            for (int i = 0; i < 50; i++)
            {
                _a.PlaybackFrom = i / 100d;
                var current = _a.Compile();
                Assert.That(current.From, Is.EqualTo(i / 100d));
                _b.Rates[0].Rate = 1 + i;
                Assert.That(_b.Compile().CopyRates()[0].Rate, Is.EqualTo(1 + i));
                Assert.That(_a.Compile().CopyRates()[0].Rate, Is.EqualTo(1));
                Assert.That(pair.Second.Sample(pair.Second.Duration / 2), Is.EqualTo(snapshot));
                Assert.That(pair.First.From, Is.Zero);
            }
            _source.From = .2f;
            double prior = _b.PlaybackFrom;
            Assert.Throws<ArgumentException>(() => _b.ImportTiming(Old("QuickJab"), _source));
            Assert.That(_b.PlaybackFrom, Is.EqualTo(prior));
        }

        [Test]
        public void UnlockedTimingNeverFallsBackToFit()
        {
            var initial = _a.Compile();
            _a.Fit = false;
            Assert.Throws<NotSupportedException>(() => _a.Compile());
            Assert.Throws<NotSupportedException>(() => _a.ImportTiming(Old("Punch"), _source));
            Assert.That(_a.Fit, Is.False);
            Assert.Throws<NotSupportedException>(() => CmvpActionDraft.CompilePair(_a, _b));
            Assert.That(initial.Sample(1), Is.EqualTo(.5).Within(1e-7));
            Assert.That(_b.Fit, Is.True);
        }

        [Test]
        public void RecoverBrokenPairAfterReload()
        {
            ShareOriginalClip();
            string path = "Assets/Cmvp" + Guid.NewGuid().ToString("N");
            AssetDatabase.CreateFolder("Assets", path.Substring(7));
            try
            {
                string sourcePath = path + "/Source.asset";
                string aPath = path + "/A.asset", bPath = path + "/B.asset";
                AssetDatabase.CreateAsset(_source, sourcePath);
                AssetDatabase.CreateAsset(_a, aPath);
                AssetDatabase.CreateAsset(_b, bPath);
                string stable = _b.StableId;
                string guid = AssetDatabase.AssetPathToGUID(sourcePath);
                void Reload()
                {
                    EditorUtility.SetDirty(_b);
                    AssetDatabase.SaveAssets();
                    Resources.UnloadAsset(_a);
                    Resources.UnloadAsset(_b);
                    Resources.UnloadAsset(_source);
                    _source = AssetDatabase.LoadAssetAtPath<CmvpClipSource>(sourcePath);
                    _a = AssetDatabase.LoadAssetAtPath<CmvpActionDraft>(aPath);
                    _b = AssetDatabase.LoadAssetAtPath<CmvpActionDraft>(bPath);
                }
                _b.StableId = _a.StableId;
                Reload();
                Assert.That(_b.StableId, Is.EqualTo(_a.StableId));
                Assert.Throws<ArgumentException>(() => CmvpActionDraft.CompilePair(_a, _b));
                _b.StableId = stable;
                _b.Source = null;
                Reload();
                Assert.That(!_b.Source, Is.True);
                Assert.Throws<ArgumentException>(() => CmvpActionDraft.CompilePair(_a, _b));
                _b.Source = AssetDatabase.LoadAssetAtPath<CmvpClipSource>(AssetDatabase.GUIDToAssetPath(guid));
                Reload();
                var restored = CmvpActionDraft.CompilePair(_a, _b);
                Assert.That(restored.Second.From, Is.EqualTo(Old("QuickJab").From).Within(1e-7));
                Assert.That(restored.Second.To, Is.EqualTo(Old("QuickJab").To).Within(1e-7));
                Assert.That(restored.First.Clip, Is.SameAs(restored.Second.Clip));
                Assert.That(_b.StableId, Is.EqualTo(stable));
            }
            finally { AssetDatabase.DeleteAsset(path); }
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

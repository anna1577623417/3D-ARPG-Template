#if UNITY_EDITOR
using System;
using System.IO;
using Arpg.Presentation.Animation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Arpg.Tests.Animation
{
    public sealed class CmvpEditEditModeTests
    {
        private const string Folder = "Assets/CmvpAuthorProbe/";
        private const string Path = Folder + "Adjusted.asset";

        [Test]
        public void EmptyInputsReportFields()
        {
            var id = Assert.Throws<ArgumentException>(() => CmvpDraftEditor.Create(" ", null));
            Assert.That(id.ParamName, Is.EqualTo("StableId"));
            var source = Assert.Throws<ArgumentException>(() => CmvpDraftEditor.Create("test", null));
            Assert.That(source.ParamName, Is.EqualTo("Source"));
        }

        [Test]
        public void UndoRedoSaveAndSample()
        {
            Assert.That(Environment.GetEnvironmentVariable("CMVP_AUTHOR_EXPORT"), Is.EqualTo("1"));
            Assert.That(AssetDatabase.LoadMainAssetAtPath(Path), Is.Null);
            var source = AssetDatabase.LoadAssetAtPath<CmvpClipSource>(Folder + "Source.asset");
            var sibling = AssetDatabase.LoadAssetAtPath<CmvpActionDraft>(Folder + "Full.asset");
            Assert.That(sibling.Source, Is.SameAs(source));
            string before = EditorJsonUtility.ToJson(sibling);
            string originalSource = EditorJsonUtility.ToJson(source);
            var draft = CmvpDraftEditor.Create("adjusted", source);
            Assert.That(draft.Fit, Is.True);
            Assert.That(draft.Duration, Is.EqualTo(1));
            Assert.That(draft.TrackProgress, Is.EqualTo(.5f));
            draft.TrackProgress = .25f;
            draft.Rates[0].Rate = 0;
            draft.Duration = 2;
            AssetDatabase.CreateAsset(draft, Path);
            AssetDatabase.SaveAssets();
            var guid = AssetDatabase.AssetPathToGUID(Path);
            Assert.That(guid, Is.Not.Empty);
            var snapshot = draft.Compile();
            void Verify(float seconds)
            {
                Assert.That(draft.Fit, Is.True);
                Assert.That(draft.Duration, Is.EqualTo(seconds));
                Assert.That(draft.TrackProgress, Is.EqualTo(.25f));
                Assert.That(draft.Source, Is.SameAs(source));
                var plan = draft.Compile();
                Assert.That(plan.TrackSeconds, Is.EqualTo(seconds / 4d));
                CollectionAssert.AreEqual(snapshot.CopyRates(), plan.CopyRates());
                for (int i = 0; i <= 64; i++)
                {
                    double progress = i / 64d;
                    Assert.That(plan.Sample(progress * seconds),
                        Is.EqualTo(snapshot.Sample(progress * 2)).Within(1e-7));
                }
            }

            Verify(2);
            var shorter = CmvpDraftEditor.SetDuration(draft, 1);
            Assert.That(shorter.TrackSeconds, Is.EqualTo(.25));
            Verify(1);
            CmvpDraftEditor.SetDuration(draft, 2);
            Verify(2);
            Undo.PerformUndo();
            Verify(1);
            Undo.PerformUndo();
            Verify(2);
            foreach (float value in new[] { 0f, -1f, float.NaN, float.PositiveInfinity })
            {
                var ex = Assert.Throws<ArgumentException>(() => CmvpDraftEditor.SetDuration(draft, value));
                Assert.That(ex.ParamName, Is.EqualTo("Duration"));
                Verify(2);
            }
            CmvpDraftEditor.SetDuration(draft, 2);
            Undo.PerformRedo();
            Verify(1);
            Undo.PerformRedo();
            Verify(2);
            Undo.PerformUndo();
            Verify(1);
            EditorUtility.SetDirty(draft);
            AssetDatabase.SaveAssets();
            Undo.ClearUndo(draft);
            Resources.UnloadAsset(draft);
            draft = AssetDatabase.LoadAssetAtPath<CmvpActionDraft>(Path);
            Assert.That(AssetDatabase.AssetPathToGUID(Path), Is.EqualTo(guid));
            Verify(1);
            Assert.That(EditorJsonUtility.ToJson(sibling), Is.EqualTo(before));
            Assert.That(EditorJsonUtility.ToJson(source), Is.EqualTo(originalSource));

            var root = new GameObject("Preview");
            try
            {
                var marker = new GameObject("Marker").transform;
                marker.SetParent(root.transform, false);
                var plan = draft.Compile();
                using var log = File.CreateText(Environment.GetEnvironmentVariable("CMVP_PREVIEW"));
                log.WriteLine("step,elapsed_s,source_s,height");
                for (int i = 0; i <= 64; i++)
                {
                    double time = i / 64d;
                    double raw = plan.Sample(time);
                    plan.Clip.SampleAnimation(root, (float)raw);
                    float height = marker.localPosition.y;
                    Assert.That(height, Is.EqualTo(.5 + time * time).Within(.001));
                    log.WriteLine(FormattableString.Invariant($"{i},{time:R},{raw:R},{height:R}"));
                }
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
#endif

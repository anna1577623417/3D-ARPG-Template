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
    public sealed class CmvpTimingEditModeTests
    {
        private const string Folder = "Assets/CmvpAuthorProbe/";
        private static CmvpActionDraft Read(string id) =>
            AssetDatabase.LoadAssetAtPath<CmvpActionDraft>(Folder + id + ".asset");

        [SetUp]
        public void RequireExport() =>
            Assert.That(Environment.GetEnvironmentVariable("CMVP_AUTHOR_EXPORT"), Is.EqualTo("1"));

        [Test]
        public void ReportAllFieldsAndRecoverLostSource()
        {
            var full = Read("Full");
            var tail = Read("Tail");
            var damaged = Object.Instantiate(tail);
            damaged.Source = null;
            string path = Folder + "Damaged.asset";
            Assert.That(AssetDatabase.LoadMainAssetAtPath(path), Is.Null);
            AssetDatabase.CreateAsset(damaged, path);
            AssetDatabase.SaveAssets();
            Resources.UnloadAsset(damaged);
            damaged = Read("Damaged");
            Assert.That(!damaged.Source, Is.True);
            damaged.StableId = full.StableId;
            damaged.Rates[0].Rate = -1;
            string before = EditorJsonUtility.ToJson(damaged);
            var fields = CmvpDraftEditor.Inspect(damaged, full, float.NaN, .8, .2);
            CollectionAssert.AreEquivalent(new[] { "StableId", "Source", "Rates", "Duration",
                "PlaybackFrom/PlaybackTo" }, fields.Keys);
            Assert.Throws<ArgumentException>(() => CmvpDraftEditor.SetTiming(damaged, full, 0, .8, .2));
            Assert.That(EditorJsonUtility.ToJson(damaged), Is.EqualTo(before));

            damaged.Source = full.Source;
            damaged.StableId = "Recovered";
            damaged.Rates[0].Rate = 1;
            EditorUtility.SetDirty(damaged);
            AssetDatabase.SaveAssets();
            Resources.UnloadAsset(damaged);
            damaged = Read("Damaged");
            Assert.That(damaged.Source, Is.SameAs(full.Source));
            var pair = CmvpActionDraft.CompilePair(damaged, full);
            Assert.That(pair.First.From, Is.EqualTo(.5));
            Assert.That(pair.First.To, Is.EqualTo(.75));
        }

        [Test]
        public void SelectOnlyOneTargetAndRejectInvalidSibling()
        {
            var first = Object.Instantiate(Read("Full"));
            var second = Object.Instantiate(Read("Tail"));
            try
            {
                Assert.Throws<ArgumentException>(() => CmvpDraftEditor.SetTiming(first, first, 4, .2, .8));
                string before = EditorJsonUtility.ToJson(first);
                second.TrackProgress = -1;
                var ex = Assert.Throws<ArgumentException>(() => CmvpDraftEditor.SetTiming(first, second, 4, .2, .8));
                Assert.That(ex.ParamName, Is.EqualTo("Second.TrackProgress"));
                Assert.That(EditorJsonUtility.ToJson(first), Is.EqualTo(before));
                second.TrackProgress = .25f;
                var updated = CmvpDraftEditor.SetTiming(second, first, 3, .25, .5);
                Assert.That(updated.Duration, Is.EqualTo(3));
                Assert.That(updated.From, Is.EqualTo(.375));
                Assert.That(updated.To, Is.EqualTo(.5));
                Assert.That(EditorJsonUtility.ToJson(first), Is.EqualTo(before));
            }
            finally
            {
                Undo.ClearUndo(second);
                Object.DestroyImmediate(first);
                Object.DestroyImmediate(second);
            }
        }

        [Test]
        public void CommitUndoRedoAndScrub()
        {
            var draft = Read("Adjusted");
            var sibling = Read("Full");
            string unchanged = EditorJsonUtility.ToJson(sibling);
            string source = EditorJsonUtility.ToJson(draft.Source);
            var prior = draft.Compile();
            Assert.That((draft.Duration, draft.PlaybackFrom, draft.PlaybackTo), Is.EqualTo((1f, 0d, 1d)));
            var plan = CmvpDraftEditor.SetTiming(draft, sibling, 2, .25, .75);
            Assert.That((draft.Duration, draft.PlaybackFrom, draft.PlaybackTo), Is.EqualTo((2f, .25, .75)));
            Undo.PerformUndo();
            Assert.That((draft.Duration, draft.PlaybackFrom, draft.PlaybackTo), Is.EqualTo((1f, 0d, 1d)));
            Assert.Throws<ArgumentException>(() => CmvpDraftEditor.SetTiming(draft, sibling, 4, .75, .25));
            Assert.That((draft.Duration, draft.PlaybackFrom, draft.PlaybackTo), Is.EqualTo((1f, 0d, 1d)));
            Undo.PerformRedo();
            Assert.That((draft.Duration, draft.PlaybackFrom, draft.PlaybackTo), Is.EqualTo((2f, .25, .75)));
            EditorUtility.SetDirty(draft);
            AssetDatabase.SaveAssets();
            Undo.ClearUndo(draft);
            Resources.UnloadAsset(draft);
            draft = Read("Adjusted");
            var reopened = draft.Compile();
            Assert.That(EditorJsonUtility.ToJson(sibling), Is.EqualTo(unchanged));
            Assert.That(EditorJsonUtility.ToJson(draft.Source), Is.EqualTo(source));
            Assert.That(prior.Sample(.5), Is.EqualTo(.375));
            Assert.That(reopened.TrackSeconds, Is.EqualTo(.5));
            var point = CmvpDraftEditor.Locate(reopened, draft.TrackProgress);
            Assert.That(point.Elapsed, Is.EqualTo(.5));
            Assert.That(point.Source, Is.EqualTo(.390625));
            foreach (var bad in new[] { -.01, 1.01, double.NaN, double.PositiveInfinity })
                Assert.Throws<ArgumentOutOfRangeException>(() => CmvpDraftEditor.Locate(reopened, bad));

            var root = new GameObject("Scrub");
            try
            {
                var marker = new GameObject("Marker").transform;
                marker.SetParent(root.transform, false);
                using var output = File.CreateText(Environment.GetEnvironmentVariable("CMVP_SCRUB"));
                output.WriteLine("step,elapsed_s,source_s,height");
                for (int n = 0; n < 68; n++)
                {
                    int i = n < 65 ? (n * 37 + 32) % 65 : n == 65 ? 64 : n == 66 ? 0 : 32;
                    double p = i / 64d;
                    var value = CmvpDraftEditor.Locate(reopened, p);
                    Assert.That(value.Source, Is.EqualTo(plan.Sample(2 * p)).Within(1e-7));
                    reopened.Clip.SampleAnimation(root, (float)value.Source);
                    float y = marker.localPosition.y;
                    Assert.That(y, Is.EqualTo(.75 + .5 * p * p).Within(.001));
                    output.WriteLine(FormattableString.Invariant(
                        $"{i},{value.Elapsed:R},{value.Source:R},{y:R}"));
                }
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
#endif

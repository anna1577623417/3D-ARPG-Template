#if UNITY_EDITOR
using System;
using Arpg.Presentation.Animation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Arpg.Tests.Animation
{
    public sealed class CmvpAuthorEditModeTests
    {
        private const string Folder = "Assets/CmvpAuthorProbe";

        [Test]
        public void PersistTwoActionsForNextEditorProcess()
        {
            Assert.That(Environment.GetEnvironmentVariable("CMVP_AUTHOR_EXPORT"), Is.EqualTo("1"));
            Assert.That(AssetDatabase.IsValidFolder(Folder), Is.False);
            var guid = AssetDatabase.CreateFolder("Assets", "CmvpAuthorProbe");
            Assert.That(AssetDatabase.GUIDToAssetPath(guid), Is.EqualTo(Folder));
            var source = ScriptableObject.CreateInstance<CmvpClipSource>();
            source.StableId = "source.rise";
            source.Clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(
                "Assets/Arpg/Sandbox/AnimationLab/ANIM_MarkerRise.anim");
            source.From = .25f;
            source.To = .75f;
            AssetDatabase.CreateAsset(source, Folder + "/Source.asset");

            CmvpActionDraft Make(string id, float duration, double start)
            {
                var draft = ScriptableObject.CreateInstance<CmvpActionDraft>();
                draft.StableId = id;
                draft.Duration = duration;
                draft.Source = source;
                draft.PlaybackFrom = start;
                draft.TrackProgress = .25f;
                AssetDatabase.CreateAsset(draft, Folder + "/" + id + ".asset");
                return draft;
            }
            var a = Make("Full", 2, 0);
            var b = Make("Tail", 1, .5);
            AssetDatabase.SaveAssets();
            Resources.UnloadAsset(a);
            Resources.UnloadAsset(b);
            Resources.UnloadAsset(source);
            a = AssetDatabase.LoadAssetAtPath<CmvpActionDraft>(Folder + "/Full.asset");
            b = AssetDatabase.LoadAssetAtPath<CmvpActionDraft>(Folder + "/Tail.asset");
            var plans = CmvpActionDraft.CompilePair(a, b);
            Assert.That(a.Source, Is.SameAs(b.Source));
            Assert.That(plans.First.TrackSeconds, Is.EqualTo(.5));
            Assert.That(plans.Second.TrackSeconds, Is.EqualTo(.25));
            Assert.That((plans.First.From, plans.First.To), Is.EqualTo((.25, .75)));
            Assert.That((plans.Second.From, plans.Second.To), Is.EqualTo((.5, .75)));
        }

        [Test]
        public void IdentifyInvalidFieldsBeforePublication()
        {
            var a = ScriptableObject.CreateInstance<CmvpActionDraft>();
            var b = ScriptableObject.CreateInstance<CmvpActionDraft>();
            var source = ScriptableObject.CreateInstance<CmvpClipSource>();
            try
            {
                source.StableId = "shared";
                source.Clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(
                    "Assets/Arpg/Sandbox/AnimationLab/ANIM_MarkerRise.anim");
                a.StableId = "a";
                b.StableId = "b";
                a.Source = b.Source = source;
                var published = CmvpActionDraft.CompilePair(a, b);
                var first = published.First;
                var second = published.Second;
                void Reject(string field)
                {
                    var error = Assert.Throws<ArgumentException>(() => published = CmvpActionDraft.CompilePair(a, b));
                    Assert.That(error.ParamName, Is.EqualTo(field));
                    Assert.That(published.First, Is.SameAs(first));
                    Assert.That(published.Second, Is.SameAs(second));
                }
                b.Source = null; Reject("Second.Source"); b.Source = source;
                b.StableId = "a"; Reject("Second.StableId"); b.StableId = "b";
                a.PlaybackTo = 0; Reject("First.PlaybackFrom/PlaybackTo"); a.PlaybackTo = 1;
                source.From = 1; Reject("First.Source.From/To"); source.From = 0;
                b.Duration = float.NaN; Reject("Second.Duration"); b.Duration = 1;
                b.TrackProgress = 2; Reject("Second.TrackProgress"); b.TrackProgress = .5f;
                b.Rates = null; Reject("Second.Rates"); b.Rates = a.Rates;
                source.Clip = null; Reject("First.Source.Clip");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(a);
                UnityEngine.Object.DestroyImmediate(b);
                UnityEngine.Object.DestroyImmediate(source);
            }
        }
    }
}
#endif

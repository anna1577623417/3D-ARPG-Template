#if UNITY_EDITOR
using System;
using Arpg.Presentation.Animation;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Arpg.Tests.Animation
{
    // Editor-only draft commands. The caller owns creation and persistence of the asset.
    internal static class CmvpDraftEditor
    {
        public static CmvpActionDraft Create(string id, CmvpClipSource source)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("请填写动作标识。", nameof(CmvpActionDraft.StableId));
            if (!source || string.IsNullOrWhiteSpace(source.StableId))
                throw new ArgumentException("请选择带有标识的动画源。", nameof(CmvpActionDraft.Source));

            var draft = ScriptableObject.CreateInstance<CmvpActionDraft>();
            try
            {
                draft.StableId = id;
                draft.Source = source;
                draft.Compile();
                return draft;
            }
            catch
            {
                Object.DestroyImmediate(draft);
                throw;
            }
        }

        // Compile a proposed value first. Failed edits must not consume the user's Redo.
        public static CmvpFitPlan SetDuration(CmvpActionDraft draft, float seconds)
        {
            if (!draft) throw new ArgumentNullException(nameof(draft));
            if (!(seconds > 0 && seconds < float.PositiveInfinity))
                throw new ArgumentException("动作时长必须是大于零的有限秒数。", nameof(draft.Duration));
            if (seconds == draft.Duration) return draft.Compile();

            var candidate = Object.Instantiate(draft);
            CmvpFitPlan plan;
            try
            {
                candidate.Duration = seconds;
                plan = candidate.Compile();
            }
            finally { Object.DestroyImmediate(candidate); }

            Undo.IncrementCurrentGroup();
            Undo.RegisterCompleteObjectUndo(draft, "调整动作时长");
            draft.Duration = seconds;
            EditorUtility.SetDirty(draft);
            Undo.IncrementCurrentGroup();
            return plan;
        }
    }
}
#endif

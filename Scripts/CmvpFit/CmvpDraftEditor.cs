#if UNITY_EDITOR
using System;
using System.Collections.Generic;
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
            return Commit(draft, seconds, draft.PlaybackFrom, draft.PlaybackTo, null);
        }

        // Only the selected asset is writable. The other draft supplies the pair constraint.
        public static Dictionary<string, string> Inspect(CmvpActionDraft selected, CmvpActionDraft other,
            float seconds, double from, double to)
        {
            var errors = new Dictionary<string, string>();
            if (!selected || !other || selected == other)
            {
                errors["Selection"] = "请选择两个不同的动作。";
                return errors;
            }
            if (string.IsNullOrWhiteSpace(selected.StableId) || selected.StableId == other.StableId)
                errors["StableId"] = "动作标识为空或与另一动作重复。";
            if (string.IsNullOrWhiteSpace(other.StableId))
                errors["Other.StableId"] = "另一动作缺少标识。";
            var shared = selected.Source;
            if (!shared || shared != other.Source)
                errors["Source"] = "两个动作必须引用同一个动画源。";
            if (shared)
            {
                if (string.IsNullOrWhiteSpace(shared.StableId))
                    errors["Source.StableId"] = "动画源缺少标识。";
                var clip = shared.Clip;
                if (!clip || clip.empty || clip.legacy || clip.isLooping || clip.events.Length != 0)
                    errors["Source.Clip"] = "请选择无原生事件、非循环的有效动作片段。";
                try { _ = new CmvpPlaybackRange(shared.From, shared.To); }
                catch (ArgumentException) { errors["Source.From/To"] = "素材区间无效。"; }
            }
            if (!(seconds > 0 && seconds < float.PositiveInfinity))
                errors["Duration"] = "时长必须是正的有限秒数。";
            if (!selected.Fit) errors["Fit"] = "本实验只支持锁定时长适配。";
            if (!(selected.TrackProgress >= 0 && selected.TrackProgress <= 1))
                errors["TrackProgress"] = "轨道位置必须介于 0 和 1。";
            try { _ = new CmvpPlaybackRange(from, to); }
            catch (ArgumentException) { errors["PlaybackFrom/PlaybackTo"] = "动作区间必须在素材内且起点早于终点。"; }
            // Use KV's own knot rules even if no source is currently bound.
            try
            {
                var rates = Array.ConvertAll(selected.Rates, p => ((double)p.Progress, (double)p.Rate));
                _ = new ActionClipTimeMap(1, 0, 1, rates);
            }
            catch (ArgumentException) { errors["Rates"] = "速率曲线须覆盖全程、按时间递增且有有效面积。"; }
            return errors;
        }

        public static CmvpFitPlan SetTiming(CmvpActionDraft selected, CmvpActionDraft other,
            float seconds, double from, double to)
        {
            var errors = Inspect(selected, other, seconds, from, to);
            if (errors.Count > 0)
                throw new ArgumentException(string.Join(" ", errors.Values), string.Join(",", errors.Keys));
            return Commit(selected, seconds, from, to, other);
        }

        private static CmvpFitPlan Commit(CmvpActionDraft draft, float seconds, double from,
            double to, CmvpActionDraft other)
        {
            var candidate = Object.Instantiate(draft);
            CmvpFitPlan plan;
            try
            {
                candidate.Duration = seconds;
                candidate.PlaybackFrom = from;
                candidate.PlaybackTo = to;
                plan = other ? CmvpActionDraft.CompilePair(candidate, other).First : candidate.Compile();
            }
            finally { Object.DestroyImmediate(candidate); }

            if (seconds == draft.Duration && from == draft.PlaybackFrom && to == draft.PlaybackTo)
                return plan;
            Undo.IncrementCurrentGroup();
            Undo.RegisterCompleteObjectUndo(draft, "编辑动作时长与裁剪");
            draft.Duration = seconds;
            draft.PlaybackFrom = from;
            draft.PlaybackTo = to;
            EditorUtility.SetDirty(draft);
            Undo.IncrementCurrentGroup();
            return plan;
        }

        public static (double Elapsed, double Source) Locate(CmvpFitPlan plan, double progress)
        {
            if (plan == null) throw new ArgumentNullException(nameof(plan));
            if (!(progress >= 0 && progress <= 1)) throw new ArgumentOutOfRangeException(nameof(progress));
            double elapsed = progress * plan.Duration;
            return (elapsed, plan.Sample(elapsed));
        }
    }
}
#endif

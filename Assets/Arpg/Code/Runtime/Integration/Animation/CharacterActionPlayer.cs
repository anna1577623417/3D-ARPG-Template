using System;
using System.Collections.Generic;
using Arpg.Gameplay.Action;
using UnityEngine;

namespace Arpg.Integration.ActionAnimation
{
    /// <summary>Character-facing owner for a single active action. Drive Advance from the gameplay clock.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ActionKineVanceBinding))]
    public sealed class CharacterActionPlayer : MonoBehaviour
    {
        private ActionKineVanceBinding _binding;
        private long _activeId;
        private bool _deliveringCompletion;

        public event Action<long, string> Marker;
        public event Action<ActionClock.Snapshot> Finished;

        private void OnEnable()
        {
            _binding = GetComponent<ActionKineVanceBinding>();
            _binding.BindingDisabled += HandleShutdown;
        }

        public long StartClip(AnimationClip clip, double duration, double from, double to,
            IReadOnlyList<(double Progress, double Rate)> rate,
            IReadOnlyList<(double Progress, string Id)> markers)
        {
            if (!isActiveAndEnabled || _activeId != 0)
                throw new InvalidOperationException("A new action requires an enabled, idle character player.");
            var result = _binding.StartOrReplace(clip, duration, from, to, rate, markers);
            _activeId = result.Snapshot.Id;
            PublishMarkers(result);
            return result.Snapshot.Id;
        }

        public bool Advance(long id, double seconds)
        {
            if (id == 0 || id != _activeId || !_binding.TryAdvance(id, seconds, out var result))
                return false;
            if (result.Snapshot.Status != ActionClock.State.Completed)
            {
                PublishMarkers(result);
                return true;
            }

            _deliveringCompletion = true;
            try { PublishMarkers(result); }
            finally
            {
                _deliveringCompletion = false;
                Finish(result.Snapshot);
            }
            return true;
        }

        public bool Cancel(long id)
        {
            if (id == 0 || id != _activeId || !_binding.TryCancel(id, out var snapshot))
                return false;
            Finish(snapshot);
            return true;
        }

        private void PublishMarkers(ActionKineVanceBinding.Update result)
        {
            foreach (var marker in result.Markers)
            {
                if (_activeId != result.Snapshot.Id)
                    break;
                Marker?.Invoke(result.Snapshot.Id, marker.Id);
            }
        }

        private void Finish(ActionClock.Snapshot snapshot)
        {
            _activeId = 0;
            try { Finished?.Invoke(snapshot); }
            finally
            {
                // A subscriber can start another clip or destroy the actor during delivery.
                if (_binding)
                    _binding.ReleaseCompleted(snapshot.Id);
            }
        }

        private void HandleShutdown()
        {
            if (_activeId == 0 || _deliveringCompletion)
                return;
            if (!Cancel(_activeId) && _binding.Current.Id == _activeId)
                Finish(_binding.Current);
        }

        private void OnDisable()
        {
            if (_binding)
            {
                _binding.BindingDisabled -= HandleShutdown;
                HandleShutdown();
            }
        }
    }
}

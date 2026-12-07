using System;
using System.Collections.Generic;
using Arpg.Gameplay.Action;
using Arpg.Integration.ActionAnimation;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Arpg.Sandbox.Animation
{
    public sealed class ActionBindingLab : IDisposable
    {
        private static readonly (double, double)[] Rate = { (0d, 1d), (1d, 1d) };
        private static readonly (double, string)[] Markers = { (0d, "start"), (0.5d, "cue"), (1d, "end") };
        private readonly List<string> _receipts = new List<string>();
        private readonly GameObject _rig;
        private readonly ActionKineVanceBinding _binding;
        private readonly Transform _marker;
        private readonly AnimationClip _rise;
        private readonly AnimationClip _drop;
        private long _lastOldId;
        private bool _disposed;

        internal ActionBindingLab(Transform owner, Transform source, AnimationClip rise, AnimationClip drop)
        {
            if (!source || !source.TryGetComponent<MeshFilter>(out var mesh) ||
                !source.TryGetComponent<MeshRenderer>(out var renderer))
                throw new ArgumentException("The lab needs an existing visual Marker.", nameof(source));

            _rise = rise;
            _drop = drop;
            _rig = new GameObject("Action Binding Lab Rig", typeof(Animator), typeof(ActionKineVanceBinding));
            _rig.transform.SetParent(owner, false);
            _rig.transform.localPosition = new Vector3(2f, 0f, 0f);
            _binding = _rig.GetComponent<ActionKineVanceBinding>();

            var marker = new GameObject("Marker", typeof(MeshFilter), typeof(MeshRenderer));
            _marker = marker.transform;
            _marker.SetParent(_rig.transform, false);
            marker.GetComponent<MeshFilter>().sharedMesh = mesh.sharedMesh;
            marker.GetComponent<MeshRenderer>().sharedMaterials = renderer.sharedMaterials;
        }

        public ActionClock.Snapshot Current => _binding.Current;
        public float MarkerY => _marker.localPosition.y;
        public bool IsBound => !_disposed && _rig.GetComponent<Animator>().hasBoundPlayables;
        public IReadOnlyList<string> Receipts => _receipts;

        public void StartRise() => Start(_rise);
        public void StartDrop() => Start(_drop);

        private void Start(AnimationClip clip)
        {
            var result = _binding.StartOrReplace(clip, 1d, 0d, 1d, Rate, Markers);
            if (result.Replaced.Id != 0)
            {
                _lastOldId = result.Replaced.Id;
                Record($"{result.Replaced.Id}: cancel");
            }

            Record($"{result.Snapshot.Id}: start");
            RecordMarkers(result);
        }

        public bool Step(long id, double seconds)
        {
            if (!_binding.TryAdvance(id, seconds, out var result))
            {
                Record($"{id}: rejected");
                return false;
            }

            RecordMarkers(result);
            if (result.Snapshot.Status == ActionClock.State.Completed)
            {
                _lastOldId = id;
                Record($"{id}: complete");
            }
            return true;
        }

        public bool SetPaused(bool paused)
        {
            if (!_binding.TrySetPaused(Current.Id, paused, out var snapshot))
                return false;
            Record($"{snapshot.Id}: {snapshot.Status}");
            return true;
        }

        public void Cancel()
        {
            if (!_binding.TryCancel(Current.Id, out var snapshot))
                return;
            _lastOldId = snapshot.Id;
            Record($"{snapshot.Id}: cancel");
        }

        public void SetEnabled(bool enabled)
        {
            if (enabled == _binding.enabled)
                return;

            if (!enabled)
                Cancel();
            _binding.enabled = enabled;
            Record(enabled ? "binding enabled" : "binding disabled");
        }

        public void TryClipWithAnimationEvent()
        {
            var clip = Object.Instantiate(_rise);
            try
            {
                clip.AddEvent(new AnimationEvent { time = 0.25f, functionName = "LegacyCue" });
                Start(clip);
                Cancel();
                Record("native AnimationEvent unexpectedly accepted");
            }
            catch (ArgumentException error) when (error.ParamName == nameof(clip))
            {
                Record("native AnimationEvent rejected");
            }
            finally
            {
                Object.Destroy(clip);
            }
        }

        internal void Draw()
        {
            GUILayout.Label("Action × KV Runtime Lab");
            GUILayout.Label($"Action {Current.Id} · {Current.Status} · {Current.Progress:P0}");
            GUILayout.Label($"Marker Y: {MarkerY:F2}");
            using (new GUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Start Rise") && _binding.enabled)
                    StartRise();
                if (GUILayout.Button("Start Drop") && _binding.enabled)
                    StartDrop();
            }
            using (new GUILayout.HorizontalScope())
            {
                bool paused = Current.Status == ActionClock.State.Paused;
                if (GUILayout.Button(paused ? "Resume" : "Pause"))
                    SetPaused(!paused);
                if (GUILayout.Button("Step 0.25 s"))
                    Step(Current.Id, 0.25d);
                if (GUILayout.Button("Cancel"))
                    Cancel();
            }
            if (GUILayout.Button(_binding.enabled ? "Disable binding" : "Enable binding"))
                SetEnabled(!_binding.enabled);
            if (GUILayout.Button("Send last old tick") && _lastOldId != 0)
                Step(_lastOldId, 0.25d);
            if (GUILayout.Button("Try native AnimationEvent") && _binding.enabled)
                TryClipWithAnimationEvent();

            foreach (string receipt in _receipts)
                GUILayout.Label(receipt);
        }

        private void RecordMarkers(ActionKineVanceBinding.Update update)
        {
            foreach (var marker in update.Markers)
                Record($"{update.Snapshot.Id}: marker {marker.Id}");
        }

        private void Record(string line)
        {
            if (_receipts.Count == 14)
                _receipts.RemoveAt(0);
            _receipts.Add(line);
        }

        public void Dispose()
        {
            if (_disposed)
                return;
            _disposed = true;
            _rig.SetActive(false);
            Object.Destroy(_rig);
        }
    }
}

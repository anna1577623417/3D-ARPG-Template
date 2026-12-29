using System;
using Arpg.Gameplay.Action;
using Arpg.Integration.ActionAnimation;

namespace Arpg.Tests.Animation
{
    // Experiment only. One observer per player, with explicit cue IDs for the two test channels.
    internal sealed class ActionWindowProbe : IDisposable
    {
        private readonly CharacterActionPlayer _player;
        private readonly ActionKineVanceBinding _binding;
        private long _owner;

        public bool Attack { get; private set; }
        public bool Input { get; private set; }

        public bool Pending { get; private set; }
        public event Action<long> FollowUp;

        // Sample after Advance. Closing the input window stops admission, not consumption.
        public bool TryPress(long id)
        {
            var current = _binding.Current;
            if (id != _owner || current.Id != id || current.Status != ActionClock.State.Running ||
                !Input || Pending)
                return false;

            Pending = true;
            return true;
        }

        public ActionWindowProbe(CharacterActionPlayer player)
        {
            _player = player;
            _binding = player.GetComponent<ActionKineVanceBinding>();
            player.Marker += OnMarker;
            player.Finished += OnFinished;
        }

        private void OnMarker(long id, string cue)
        {
            // An earlier subscriber can cancel and start another action inside this multicast.
            var current = _binding.Current;
            if (current.Id != id || current.Status == ActionClock.State.Cancelled)
                return;
            if (_owner != id)
            {
                Attack = Input = Pending = false;
                _owner = id;
            }
            switch (cue)
            {
                case "attack+": Attack = true; break;
                case "attack-": Attack = false; break;
                case "input+": Input = true; break;
                case "input-": Input = false; break;
            }
        }

        private void OnFinished(ActionClock.Snapshot terminal)
        {
            if (terminal.Id != _owner)
                return;
            bool consume = Pending && terminal.Status == ActionClock.State.Completed &&
                _binding.Current.Id == terminal.Id && _player.isActiveAndEnabled && _binding.isActiveAndEnabled;
            Attack = Input = Pending = false;
            _owner = 0;
            // A listener may synchronously start a new run and deliver its first markers.
            if (consume)
                FollowUp?.Invoke(terminal.Id);
        }

        // Intersect one accepted, monotonic action step with one authored [enter, exit) range.
        // Callers supply the actual progress, not wall time or the state at the end of the step.
        internal static double CoveredSeconds(double before, double after, double enter, double exit, double duration)
        {
            if (!(0 <= before && before <= after && after <= 1 && 0 <= enter && enter < exit &&
                  exit <= 1 && duration > 0 && !double.IsInfinity(duration)))
                throw new ArgumentException("Invalid interval or action duration.");
            return Math.Max(0, Math.Min(after, exit) - Math.Max(before, enter)) * duration;
        }

        public void Dispose()
        {
            _player.Marker -= OnMarker;
            _player.Finished -= OnFinished;
            Attack = Input = Pending = false;
        }
    }
}

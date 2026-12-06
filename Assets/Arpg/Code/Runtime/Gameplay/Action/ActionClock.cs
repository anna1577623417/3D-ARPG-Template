using System;

namespace Arpg.Gameplay.Action
{
    /// <summary>Owns the logical time and terminal state of one actor's current action.</summary>
    public sealed class ActionClock
    {
        public enum State
        {
            None,
            Running,
            Paused,
            Completed,
            Cancelled
        }

        public readonly struct Snapshot
        {
            public long Id { get; }
            public double DurationSeconds { get; }
            public double ElapsedSeconds { get; }
            public State Status { get; }
            public double Progress => Id == 0 ? 0d : ElapsedSeconds / DurationSeconds;

            internal Snapshot(long id, double durationSeconds, double elapsedSeconds, State status)
            {
                Id = id;
                DurationSeconds = durationSeconds;
                ElapsedSeconds = elapsedSeconds;
                Status = status;
            }
        }

        public Snapshot Current { get; private set; }

        public Snapshot Start(double durationSeconds)
        {
            if (IsActive(Current.Id))
                throw new InvalidOperationException("Use Replace to end an active action.");
            return StartNext(durationSeconds);
        }

        public Snapshot Replace(long expectedId, double durationSeconds, out Snapshot cancelled)
        {
            if (!IsActive(expectedId))
                throw new InvalidOperationException("Replacement requires the current active action ID.");

            // Validate and create the new action before publishing either result.
            var previous = Current;
            var next = StartNext(durationSeconds);
            cancelled = new Snapshot(previous.Id, previous.DurationSeconds, previous.ElapsedSeconds, State.Cancelled);
            return next;
        }

        public bool TryAdvance(long id, double elapsedSeconds, out Snapshot result)
        {
            result = default;
            if (!IsActive(id))
                return false;
            if (double.IsNaN(elapsedSeconds) || double.IsInfinity(elapsedSeconds) || elapsedSeconds < 0d)
                throw new ArgumentOutOfRangeException(nameof(elapsedSeconds));

            if (Current.Status == State.Running)
            {
                double remaining = Current.DurationSeconds - Current.ElapsedSeconds;
                double elapsed = elapsedSeconds >= remaining
                    ? Current.DurationSeconds
                    : Current.ElapsedSeconds + elapsedSeconds;
                State status = elapsed >= Current.DurationSeconds ? State.Completed : State.Running;
                Current = new Snapshot(id, Current.DurationSeconds, elapsed, status);
            }

            result = Current;
            return true;
        }

        public bool TrySetPaused(long id, bool paused, out Snapshot result) =>
            TrySetState(id, paused ? State.Paused : State.Running, out result);

        public bool TryCancel(long id, out Snapshot result) =>
            TrySetState(id, State.Cancelled, out result);

        private Snapshot StartNext(double durationSeconds)
        {
            if (!(durationSeconds > 0d) || double.IsInfinity(durationSeconds))
                throw new ArgumentOutOfRangeException(nameof(durationSeconds));

            Current = new Snapshot(checked(Current.Id + 1), durationSeconds, 0d, State.Running);
            return Current;
        }

        private bool TrySetState(long id, State status, out Snapshot result)
        {
            result = default;
            if (!IsActive(id))
                return false;

            Current = new Snapshot(id, Current.DurationSeconds, Current.ElapsedSeconds, status);
            result = Current;
            return true;
        }

        private bool IsActive(long id) =>
            id != 0 && id == Current.Id && (Current.Status == State.Running || Current.Status == State.Paused);
    }
}

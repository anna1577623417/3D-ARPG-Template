using System;
using Arpg.Gameplay.Action;
using NUnit.Framework;

namespace Arpg.Gameplay.Action.Tests
{
    public class ActionClockTests
    {
        [Test]
        public void Advance_PausesAndClampsExactlyAtCompletion()
        {
            var clock = new ActionClock();
            long id = clock.Start(2d).Id;
            Assert.That(clock.TryAdvance(id, 0.5d, out var first), Is.True);
            Assert.That(first.Progress, Is.EqualTo(0.25d));
            Assert.That(clock.TrySetPaused(id, true, out var paused), Is.True);
            Assert.That(paused.Status, Is.EqualTo(ActionClock.State.Paused));
            Assert.That(clock.TryAdvance(id, 9d, out var same), Is.True);
            Assert.That(same.ElapsedSeconds, Is.EqualTo(first.ElapsedSeconds));
            Assert.That(clock.TrySetPaused(id, false, out _), Is.True);
            Assert.That(clock.TryAdvance(id, 5d, out var end), Is.True);
            Assert.That(end.Status, Is.EqualTo(ActionClock.State.Completed));
            Assert.That(end.Progress, Is.EqualTo(1d));
            Assert.That(clock.TryAdvance(id, 0d, out _), Is.False);
            Assert.That(clock.TryCancel(id, out _), Is.False);
        }

        [Test]
        public void Cancel_WhilePaused_PreservesTimeAndRejectsLateCompletion()
        {
            var clock = new ActionClock();
            long id = clock.Start(2d).Id;
            clock.TryAdvance(id, 0.5d, out _);
            clock.TrySetPaused(id, true, out _);
            Assert.That(clock.TryCancel(id, out var cancelled), Is.True);
            Assert.That(cancelled.Status, Is.EqualTo(ActionClock.State.Cancelled));
            Assert.That(cancelled.ElapsedSeconds, Is.EqualTo(0.5d));
            Assert.That(clock.TryAdvance(id, 4d, out _), Is.False);
            Assert.That(clock.TrySetPaused(id, false, out _), Is.False);
            Assert.That(clock.Current.Status, Is.EqualTo(ActionClock.State.Cancelled));
            Assert.That(clock.Start(1d).Id, Is.GreaterThan(id));
        }

        [Test]
        public void Replace_ReturnsOldAndNewSnapshotsAndRejectsStaleRequests()
        {
            var clock = new ActionClock();
            var old = clock.Start(1d);
            clock.TryAdvance(old.Id, 0.25d, out _);
            var next = clock.Replace(old.Id, 2d, out var cancelled);

            Assert.That(cancelled.Id, Is.EqualTo(old.Id));
            Assert.That(cancelled.Progress, Is.EqualTo(0.25d));
            Assert.That(cancelled.Status, Is.EqualTo(ActionClock.State.Cancelled));
            Assert.That(next.Id, Is.GreaterThan(old.Id));
            Assert.That(next.Progress, Is.Zero);
            Assert.That(next.Status, Is.EqualTo(ActionClock.State.Running));
            Assert.That(clock.TryCancel(old.Id, out _), Is.False);
            Assert.That(clock.TryAdvance(old.Id, 2d, out _), Is.False);
            Assert.That(clock.Current.Id, Is.EqualTo(next.Id));
        }

        [Test]
        public void InvalidRequests_LeaveTheActiveSnapshotUnchanged()
        {
            var clock = new ActionClock();
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Start(double.NaN));
            long id = clock.Start(1d).Id;
            clock.TryAdvance(id, 0.125d, out _);
            Assert.Throws<InvalidOperationException>(() => clock.Start(1d));
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Replace(id, 0d, out _));
            Assert.Throws<InvalidOperationException>(() => clock.Replace(id + 1, 1d, out _));
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.TryAdvance(id, -0.25d, out _));
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.TryAdvance(id, double.PositiveInfinity, out _));
            Assert.That(clock.Current.Id, Is.EqualTo(id));
            Assert.That(clock.Current.ElapsedSeconds, Is.EqualTo(0.125d));
            Assert.That(clock.Current.Status, Is.EqualTo(ActionClock.State.Running));
        }

        [Test]
        public void Advance_DifferentTickPartitions_ProduceTheSameProgress()
        {
            var clock = new ActionClock();
            var other = new ActionClock();
            long a = clock.Start(1d).Id;
            long b = other.Start(1d).Id;
            foreach (double tick in new[] { 0d, 0.125d, 0.25d, 0.125d })
                clock.TryAdvance(a, tick, out _);
            other.TryAdvance(b, 0.5d, out _);
            Assert.That(clock.Current.Progress, Is.EqualTo(other.Current.Progress));
        }
    }
}

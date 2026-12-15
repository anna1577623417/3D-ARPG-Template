using System;
using NUnit.Framework;

namespace Arpg.Tests
{
    public class HealthTests
    {
        [Test]
        public void StartsFull()
        {
            Assert.That(new Health(100).Current, Is.EqualTo(100));
        }

        [Test]
        [Category("Regression")]
        public void DamageFloorsAtZeroAndHealingCapsWithoutOverflow()
        {
            var health = new Health(100);
            health.Damage(int.MaxValue);
            Assert.That(health.Current, Is.Zero);
            health.Heal(1);
            Assert.That(health.Current, Is.EqualTo(1));
            health.Heal(int.MaxValue);
            Assert.That(health.Current, Is.EqualTo(100));
        }

        [Test]
        public void RejectsInvalidValuesWithoutChangingState()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new Health(0));
            var health = new Health(100);
            health.Damage(25);
            Assert.Throws<ArgumentOutOfRangeException>(() => health.Damage(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => health.Heal(-1));
            Assert.That(health.Current, Is.EqualTo(75));
        }
    }
}

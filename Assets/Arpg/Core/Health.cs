using System;

namespace Arpg
{
    public sealed class Health
    {
        public Health(int maximum)
        {
            if (maximum <= 0)
                throw new ArgumentOutOfRangeException(nameof(maximum));

            Maximum = maximum;
            Current = maximum;
        }

        public int Maximum { get; }
        public int Current { get; private set; }

        public void Damage(int amount)
        {
            if (amount < 0)
                throw new ArgumentOutOfRangeException(nameof(amount));

            Current -= Math.Min(Current, amount);
        }

        public void Heal(int amount)
        {
            if (amount < 0)
                throw new ArgumentOutOfRangeException(nameof(amount));

            Current += Math.Min(Maximum - Current, amount);
        }
    }
}

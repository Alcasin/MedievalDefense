using System;

namespace MedievalDefense.Domain
{
    public sealed class CastleHealth
    {
        public int Maximum { get; }
        public int Current { get; private set; }
        public bool IsDepleted => Current == 0;
        public event Action<int, int> Changed;
        public event Action Depleted;

        public CastleHealth(int maximum)
        {
            if (maximum <= 0) throw new ArgumentOutOfRangeException(nameof(maximum));
            Maximum = maximum;
            Current = maximum;
        }

        public bool ApplyDamage(int amount)
        {
            if (amount <= 0 || Current == 0) return false;
            int old = Current;
            Current = (int)Math.Max(0L, (long)Current - amount);
            if (old == Current) return false;
            Changed?.Invoke(Current, Maximum);
            if (Current == 0) Depleted?.Invoke();
            return true;
        }

        public void Reset()
        {
            Current = Maximum;
            Changed?.Invoke(Current, Maximum);
        }
    }
}

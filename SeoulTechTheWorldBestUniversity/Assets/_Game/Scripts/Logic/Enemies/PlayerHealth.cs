using System;

namespace Game.Enemies
{
    public sealed class PlayerHealth
    {
        public int Max { get; private set; }
        public int Current { get; private set; }
        public bool IsDead => Current == 0;
        public event Action<int, int> Changed;
        public event Action Died;
        public PlayerHealth(int max) { Check(max); Max = Current = max; }
        private static void Check(int value) { if (value <= 0) throw new ArgumentException("Amount must be positive."); }
        public bool TryDamage(int amount)
        {
            Check(amount); if (IsDead) return false;
            Current = Math.Max(0, Current - amount);
            bool died = IsDead;
            Changed?.Invoke(Current, Max);
            if (died) Died?.Invoke();
            return true;
        }
        public int Heal(int amount)
        {
            Check(amount); if (IsDead) return 0;
            int actual = Math.Min(amount, Max - Current);
            if (actual > 0) { Current += actual; Changed?.Invoke(Current, Max); }
            return actual;
        }
        public void Reset(int max) { Check(max); Max = Current = max; Changed?.Invoke(Current, Max); }
    }
}

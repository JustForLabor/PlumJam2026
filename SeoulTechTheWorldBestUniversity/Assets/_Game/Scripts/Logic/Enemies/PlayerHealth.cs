using System;

namespace Game.Enemies
{
    /// <summary>Player HP rules. Death is terminal until Reset starts another round.</summary>
    public sealed class PlayerHealth
    {
        public PlayerHealth(int max) { ValidatePositive(max, nameof(max)); Max = Current = max; }
        public int Max { get; private set; }
        public int Current { get; private set; }
        public bool IsDead => Current == 0;
        public event Action<int, int> Changed;
        public event Action Died;

        public bool TryDamage(int amount)
        {
            ValidatePositive(amount, nameof(amount));
            if (IsDead) return false;
            Current = amount >= Current ? 0 : Current - amount;
            bool died = IsDead;
            Changed?.Invoke(Current, Max);
            if (died) Died?.Invoke();
            return true;
        }
        public int Heal(int amount)
        {
            ValidatePositive(amount, nameof(amount));
            if (IsDead) return 0;
            int restored = Math.Min(amount, Max - Current);
            if (restored == 0) return 0;
            Current += restored;
            Changed?.Invoke(Current, Max);
            return restored;
        }
        public void Reset(int max)
        {
            ValidatePositive(max, nameof(max));
            Max = Current = max;
            Changed?.Invoke(Current, Max);
        }
        private static void ValidatePositive(int value, string name)
        {
            if (value <= 0) throw new ArgumentOutOfRangeException(name, "Value must be positive.");
        }
    }
}

using System;

namespace Game.Enemies
{
    public static class FallRule
    {
        public static float Advance(float progress, float speedRatioPerSec, float dt)
        {
            Finite(progress, nameof(progress)); NonNegative(speedRatioPerSec, nameof(speedRatioPerSec));
            NonNegative(dt, nameof(dt));
            return progress + speedRatioPerSec * dt;
        }
        public static float ToWorldY(float progress, float spawnY, float defenseLineY)
        {
            Finite(progress, nameof(progress)); Finite(spawnY, nameof(spawnY)); Finite(defenseLineY, nameof(defenseLineY));
            return spawnY + (defenseLineY - spawnY) * progress;
        }
        internal static void Finite(float value, string name)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) throw new ArgumentOutOfRangeException(name);
        }
        internal static void NonNegative(float value, string name)
        {
            Finite(value, name); if (value < 0f) throw new ArgumentOutOfRangeException(name);
        }
    }
}

using System;
using UnityEngine;

namespace Game.Enemies
{
    [CreateAssetMenu(menuName = "Game/Enemies/Player Health Data")]
    public sealed class PlayerHealthData : ScriptableObject
    {
        [Min(1)] public int BaseMax = 5;
        [Min(0)] public int MaxPerUpgradeLevel = 1;
        public int MaxAt(int level)
        {
            if (BaseMax <= 0) throw new ArgumentOutOfRangeException(nameof(BaseMax), "BaseMax must be positive.");
            if (MaxPerUpgradeLevel < 0) throw new ArgumentOutOfRangeException(nameof(MaxPerUpgradeLevel), "MaxPerUpgradeLevel must be nonnegative.");
            if (level < 0) throw new ArgumentOutOfRangeException(nameof(level));
            return (int)Math.Min(int.MaxValue, (long)BaseMax + (long)level * MaxPerUpgradeLevel);
        }
    }
}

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
            if (BaseMax <= 0 || MaxPerUpgradeLevel < 0)
                throw new ArgumentException("Invalid PlayerHealthData: " + name);
            if (level < 0) throw new ArgumentOutOfRangeException(nameof(level));
            return (int)Math.Min(int.MaxValue, (long)BaseMax + (long)level * MaxPerUpgradeLevel);
        }
    }
}

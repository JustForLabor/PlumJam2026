using System;
using UnityEngine;

namespace Game.Enemies
{
    [CreateAssetMenu(menuName = "Game/Enemies/Player Health")]
    public sealed class PlayerHealthData : ScriptableObject
    {
        public int BaseMax = 5, MaxPerUpgradeLevel = 1;
        public int MaxAt(int level)
        {
            long max = BaseMax + (long)Math.Max(0, level) * MaxPerUpgradeLevel;
            if (BaseMax < 1 || MaxPerUpgradeLevel < 0 || max > int.MaxValue) throw new ArgumentException("Invalid player health configuration.");
            return (int)max;
        }
    }
}

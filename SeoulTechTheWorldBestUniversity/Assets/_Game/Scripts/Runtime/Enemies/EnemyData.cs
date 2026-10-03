using System;
using UnityEngine;

namespace Game.Enemies
{
    [CreateAssetMenu(menuName = "Game/Enemies/Enemy")]
    public sealed class EnemyData : ScriptableObject
    {
        public int Hp = 4;
        public float SpeedRatioPerSec = .08f;
        public int LineDamage = 1, Reward = 1;
        public bool IsBoss;
        public Enemy Prefab;
        public int Prewarm = 6;
        public void Validate()
        {
            if (Hp < 1 || !WaveRules.NonNegative(SpeedRatioPerSec) || LineDamage < 1 || Reward < 0
                || Prefab == null || Prewarm < 0 || Prewarm > 256) throw new ArgumentException("Invalid enemy data: " + name);
        }
    }
}

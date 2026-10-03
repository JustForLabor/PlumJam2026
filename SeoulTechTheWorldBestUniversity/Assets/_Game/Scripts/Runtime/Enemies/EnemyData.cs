using System;
using UnityEngine;

namespace Game.Enemies
{
    [CreateAssetMenu(menuName = "Game/Enemies/Enemy Data")]
    public sealed class EnemyData : ScriptableObject
    {
        [Min(1)] public int Hp = 4;
        [Min(0)] public float SpeedRatioPerSec = 0.08f;
        [Min(1)] public int LineDamage = 1;
        [Min(0)] public int Reward = 1;
        public bool IsBoss;
        public Enemy Prefab;
        [Range(0, 256)] public int Prewarm = 6;
        public void Validate()
        {
            if (Hp < 1 || LineDamage < 1 || Reward < 0 || Prewarm < 0 || Prewarm > 256 || Prefab == null ||
                float.IsNaN(SpeedRatioPerSec) || float.IsInfinity(SpeedRatioPerSec) || SpeedRatioPerSec < 0f)
                throw new ArgumentException("Invalid EnemyData: " + name);
        }
    }
}

using System;
using UnityEngine;

namespace Game.Enemies
{
    [CreateAssetMenu(menuName = "Game/Enemies/Wave Data")]
    public sealed class WaveData : ScriptableObject
    {
        [Min(0.01f)] public float StartSpawnInterval = 2f;
        [Range(0f, 0.49f)] public float XMargin01 = 0.08f;
        public EnemyData[] Normals = Array.Empty<EnemyData>();
        public void Validate()
        {
            if (StartSpawnInterval <= 0f || float.IsNaN(StartSpawnInterval) || float.IsInfinity(StartSpawnInterval) ||
                XMargin01 < 0f || XMargin01 >= 0.5f || float.IsNaN(XMargin01) || Normals == null || Normals.Length == 0)
                throw new ArgumentException("Invalid WaveData: " + name);
            foreach (var data in Normals) { if (data == null || data.IsBoss) throw new ArgumentException("Normal enemy data required."); data.Validate(); }
        }
    }
}

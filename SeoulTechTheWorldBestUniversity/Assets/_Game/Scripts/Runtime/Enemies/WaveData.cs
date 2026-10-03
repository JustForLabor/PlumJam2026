using System;
using UnityEngine;

namespace Game.Enemies
{
    [CreateAssetMenu(menuName = "Game/Enemies/Wave")]
    public sealed class WaveData : ScriptableObject
    {
        [Serializable] public struct NormalEntry { public EnemyData Enemy; public int FromWave, Weight; }
        public float WaveSeconds = 30, StartSpawnInterval = 2, SpawnIntervalFactor = .92f, MinSpawnInterval = .4f;
        public float SpeedScaleStep = .06f, MaxSpeedScale = 2.5f, HpScaleStep, XMargin01 = .08f;
        public int BossEvery = 5;
        public NormalEntry[] Normals = Array.Empty<NormalEntry>();
        public EnemyData[] Bosses = Array.Empty<EnemyData>();
        public WaveRules ToRules()
        {
            if (Normals == null || Bosses == null) throw new ArgumentException("Enemy lists are required.");
            var entries = new SpawnEntry[Normals.Length];
            for (int i = 0; i < entries.Length; i++)
            {
                if (Normals[i].Enemy == null) throw new ArgumentException("Missing normal enemy.");
                Normals[i].Enemy.Validate();
                if (Normals[i].Enemy.IsBoss) throw new ArgumentException("Normal enemy cannot be a boss.");
                entries[i] = new SpawnEntry(Normals[i].FromWave, Normals[i].Weight);
            }
            foreach (var boss in Bosses)
            {
                if (boss == null) throw new ArgumentException("Missing boss.");
                boss.Validate(); if (!boss.IsBoss) throw new ArgumentException("Boss needs IsBoss.");
            }
            var rules = new WaveRules { WaveSeconds = WaveSeconds, StartSpawnInterval = StartSpawnInterval,
                SpawnIntervalFactor = SpawnIntervalFactor, MinSpawnInterval = MinSpawnInterval,
                SpeedScaleStep = SpeedScaleStep, MaxSpeedScale = MaxSpeedScale, HpScaleStep = HpScaleStep,
                XMargin01 = XMargin01, BossEvery = BossEvery, BossTypeCount = Bosses.Length, Normals = entries };
            rules.Validate(); return rules;
        }
    }
}

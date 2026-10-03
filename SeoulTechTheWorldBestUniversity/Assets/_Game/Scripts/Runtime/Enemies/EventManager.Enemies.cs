using System;
using UnityEngine;

namespace Game.Core
{
    // 소유: C(Enemies). 발행은 Enemy·EnemySpawner·HealthController만.
    public static partial class EventManager
    {
        /// <summary>적이 맞음(처치 타격 포함, 이때 hpLeft = 0).</summary>
        public static event Action<Vector3, int, int> EnemyHit;
        public static void RaiseEnemyHit(Vector3 position, int damage, int hpLeft) => Invoke(EnemyHit, position, damage, hpLeft);

        /// <summary>적 처치. reward = 재화 보상.</summary>
        public static event Action<Vector3, int, bool> EnemyKilled;
        public static void RaiseEnemyKilled(Vector3 position, int reward, bool isBoss) => Invoke(EnemyKilled, position, reward, isBoss);

        /// <summary>적이 방어선에 도달. damage = 플레이어 피해.</summary>
        public static event Action<int> EnemyReachedLine;
        public static void RaiseEnemyReachedLine(int damage) => Invoke(EnemyReachedLine, damage);

        /// <summary>웨이브 시작.</summary>
        public static event Action<int, bool> WaveStarted;
        public static void RaiseWaveStarted(int wave, bool isBoss) => Invoke(WaveStarted, wave, isBoss);

        /// <summary>플레이어 HP 변경. RoundStarted 직후 초기값도 발행.</summary>
        public static event Action<int, int> HealthChanged;
        public static void RaiseHealthChanged(int current, int max) => Invoke(HealthChanged, current, max);

        /// <summary>플레이어 HP 0. 한 판에 한 번.</summary>
        public static event Action PlayerDefeated;
        public static void RaisePlayerDefeated() => Invoke(PlayerDefeated);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetEnemies()
        {
            EnemyHit = null;
            EnemyKilled = null;
            EnemyReachedLine = null;
            WaveStarted = null;
            HealthChanged = null;
            PlayerDefeated = null;
        }
    }
}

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

        /// <summary>
        /// 웨이브 소탕(10/5 T44): 예정 스폰이 다 나왔고 필드에 적이 없다. (소탕한 웨이브, 다음 웨이브가 보스인가, 쉬는 시간 초).
        /// 순서: WaveCleared → (쉬는 시간 동안 남은 시간이 정수 초를 지날 때마다) WaveCountdown → 쉬는 시간이 끝나면 WaveStarted(다음 웨이브).
        /// 시간 초과로 넘어갈 때는 WaveCleared·WaveCountdown 없이 바로 WaveStarted.
        /// </summary>
        public static event Action<int, bool, float> WaveCleared;
        public static void RaiseWaveCleared(int clearedWave, bool nextIsBoss, float intermissionSeconds) => Invoke(WaveCleared, clearedWave, nextIsBoss, intermissionSeconds);

        /// <summary>쉬는 시간 카운트다운(10/5 T44). (다음 웨이브, 보스인가, 남은 초(올림)). 소탕 순간에는 내지 않는다(3초면 2·1).</summary>
        public static event Action<int, bool, int> WaveCountdown;
        public static void RaiseWaveCountdown(int nextWave, bool nextIsBoss, int secondsLeft) => Invoke(WaveCountdown, nextWave, nextIsBoss, secondsLeft);

        /// <summary>빠른 진행 상태(10/5 T44). RoundStarted 처리 중 현재 값을 한 번 발행(HUD 초기값), 토글이 받아들여질 때마다 발행.</summary>
        public static event Action<bool> FastSpawnChanged;
        public static void RaiseFastSpawnChanged(bool on) => Invoke(FastSpawnChanged, on);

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
            WaveCleared = null;
            WaveCountdown = null;
            FastSpawnChanged = null;
            HealthChanged = null;
            PlayerDefeated = null;
        }
    }
}

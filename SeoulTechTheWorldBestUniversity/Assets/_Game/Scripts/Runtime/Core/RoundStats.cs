using System;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// 라운드 결과 집계. GameManager가 생성·소유하는 일반 C# 클래스(Awake 생성, OnEnable 구독, Playing일 때 Tick).
    /// Wave = WaveStarted 최댓값, Kills = EnemyKilled 수, Currency = EnemyKilled.reward 합(표시용, 지급은 Meta), Seconds = Playing 시간.
    /// </summary>
    public sealed class RoundStats
    {
        public int Wave { get; private set; }
        public int Kills { get; private set; }
        public int Currency { get; private set; }
        public float Seconds { get; private set; }

        /// <summary>EnemyKilled·WaveStarted 구독. GameManager의 OnEnable에서 호출(두 번 불려도 한 번만 구독).</summary>
        public void Subscribe()
        {
            Unsubscribe();
            EventManager.EnemyKilled += OnEnemyKilled;
            EventManager.WaveStarted += OnWaveStarted;
        }

        /// <summary>GameManager의 OnDisable에서 호출.</summary>
        public void Unsubscribe()
        {
            EventManager.EnemyKilled -= OnEnemyKilled;
            EventManager.WaveStarted -= OnWaveStarted;
        }

        /// <summary>0으로 리셋. GameManager가 RaiseRoundStarted 직전에 직접 호출한다(WaveStarted(1)을 놓치지 않게).</summary>
        public void Begin()
        {
            Wave = 0;
            Kills = 0;
            Currency = 0;
            Seconds = 0f;
        }

        /// <summary>Playing일 때만 GameManager가 scaled dt로 호출(일시정지·히트스톱 중에는 늘지 않음).</summary>
        /// <exception cref="ArgumentOutOfRangeException">dt가 0 미만이거나 NaN</exception>
        public void Tick(float dt)
        {
            if (!(dt >= 0f))
                throw new ArgumentOutOfRangeException(nameof(dt), dt, "0 이상이어야 합니다.");
            Seconds += dt;
        }

        public RoundResult Build() => new RoundResult(Wave, Kills, Currency, Seconds);

        private void OnEnemyKilled(Vector3 position, int reward, bool isBoss)
        {
            if (Kills < int.MaxValue) Kills++;
            if (reward > 0) Currency = (int)Math.Min((long)Currency + reward, int.MaxValue);
        }

        private void OnWaveStarted(int wave, bool isBoss)
        {
            if (wave > Wave) Wave = wave;
        }
    }
}

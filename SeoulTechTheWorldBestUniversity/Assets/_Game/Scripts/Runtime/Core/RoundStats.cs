using System;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// 라운드 결과 집계. GameManager가 생성·소유하는 일반 C# 클래스(Awake 생성, OnEnable 구독, Playing일 때 Tick).
    /// Wave = WaveStarted 최댓값, Kills = EnemyKilled 수, Currency = EnemyKilled.reward 합(표시용, 지급은 Meta), Seconds = Playing 시간.
    /// 이벤트 인자가 잘못되면(reward 음수, wave 1 미만) 무시하지 않고 ArgumentOutOfRangeException을 던진다.
    /// EventManager.Invoke가 핸들러별로 예외를 격리해 Debug.LogException으로 남기므로
    /// 게임은 멈추지 않고(다른 구독자도 그대로 받음) 원인이 콘솔에 남는다. 잘못된 이벤트는 집계에 반영하지 않는다.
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

        /// <summary>처치 1회 집계. reward 0은 정상(보상 없는 적). 검사를 먼저 해서 잘못된 이벤트는 Kills에도 세지 않는다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">reward가 음수</exception>
        private void OnEnemyKilled(Vector3 position, int reward, bool isBoss)
        {
            if (reward < 0)
                throw new ArgumentOutOfRangeException(nameof(reward), reward,
                    "처치 보상(reward)은 0 이상이어야 합니다. RaiseEnemyKilled를 발행한 쪽(Enemies 모듈의 적 보상 값)을 확인하세요.");
            if (Kills < int.MaxValue) Kills++;
            Currency = (int)Math.Min((long)Currency + reward, int.MaxValue);
        }

        /// <summary>웨이브 번호는 1부터. 지금까지의 최댓값을 Wave로 둔다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">wave가 1 미만</exception>
        private void OnWaveStarted(int wave, bool isBoss)
        {
            if (wave < 1)
                throw new ArgumentOutOfRangeException(nameof(wave), wave,
                    "웨이브 번호는 1 이상이어야 합니다(첫 웨이브 = 1). RaiseWaveStarted를 발행한 쪽(Enemies 모듈의 EnemySpawner 웨이브 번호)을 확인하세요.");
            if (wave > Wave) Wave = wave;
        }
    }
}

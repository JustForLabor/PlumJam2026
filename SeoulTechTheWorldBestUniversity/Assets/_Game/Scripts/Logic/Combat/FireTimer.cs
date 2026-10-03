using System;

namespace Game.Combat
{
    /// <summary>
    /// 자동 발사 주기와 즉시 발사 최소 간격. 시간은 호출자가 scaled dt로 넘긴다(일시정지·히트스톱 때 같이 멈춤).
    /// 발사·불발 뒤에는 Reset, 라운드 시작에는 Restart(이전 발사가 없으므로 바로 즉시 발사 가능, 10/3 결정).
    /// </summary>
    public sealed class FireTimer
    {
        private float interval;
        private float minManualInterval;
        private float sinceReset;
        private bool restarted;

        /// <summary>생성 직후 = Restart() 상태.</summary>
        /// <exception cref="ArgumentOutOfRangeException">interval이 0 이하, minManualInterval이 0 미만, 또는 NaN</exception>
        public FireTimer(float interval, float minManualInterval)
        {
            Interval = interval;
            MinManualInterval = minManualInterval;
            Restart();
        }

        /// <summary>자동 발사 주기(초). 줄이면 Remaining도 새 값 이하로 깎고, 늘리면 다음 주기부터 적용된다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 이하 또는 NaN</exception>
        public float Interval
        {
            get => interval;
            set
            {
                if (!(value > 0f))
                    throw new ArgumentOutOfRangeException(nameof(value), value, "0보다 커야 합니다.");
                interval = value;
                if (Remaining > interval) Remaining = interval;
            }
        }

        /// <summary>즉시 발사 최소 간격(초). Interval보다 길면 Interval이 쓰인다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 미만 또는 NaN</exception>
        public float MinManualInterval
        {
            get => minManualInterval;
            set
            {
                if (!(value >= 0f))
                    throw new ArgumentOutOfRangeException(nameof(value), value, "0 이상이어야 합니다.");
                minManualInterval = value;
            }
        }

        /// <summary>다음 자동 발사까지 남은 시간. (0, Interval].</summary>
        public float Remaining { get; private set; }

        /// <summary>마지막 Reset 뒤 min(MinManualInterval, Interval)이 지났으면 true. Restart 직후에도 true.</summary>
        public bool CanFireNow => restarted || sinceReset >= Math.Min(minManualInterval, interval);

        /// <summary>시간을 흘린다. 이번 Tick에 만료되면 true를 돌려주고 바로 Reset(초과분은 버림, Tick 1회에 최대 1번).</summary>
        /// <exception cref="ArgumentOutOfRangeException">dt가 0 미만이거나 NaN</exception>
        public bool Tick(float dt)
        {
            if (!(dt >= 0f))
                throw new ArgumentOutOfRangeException(nameof(dt), dt, "0 이상이어야 합니다.");
            sinceReset += dt;
            Remaining -= dt;
            if (Remaining > 0f) return false;
            Reset();
            return true;
        }

        /// <summary>CanFireNow면 Reset 후 true. 아니면 false이고 상태는 그대로.</summary>
        public bool TryFireNow()
        {
            if (!CanFireNow) return false;
            Reset();
            return true;
        }

        /// <summary>발사·불발 뒤: Remaining = Interval, 경과 0(최소 간격이 지날 때까지 CanFireNow false).</summary>
        public void Reset()
        {
            Remaining = interval;
            sinceReset = 0f;
            restarted = false;
        }

        /// <summary>라운드 시작: Remaining = Interval, CanFireNow = true.</summary>
        public void Restart()
        {
            Reset();
            restarted = true;
        }
    }
}

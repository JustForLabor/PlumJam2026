using System;

namespace Game.Combat
{
    /// <summary>
    /// 발사 버튼 최소 간격(연타 방지). 자동 발사는 없다(10/4 T42: 발사는 플레이어의 발사 버튼으로만).
    /// 시간은 호출자가 scaled dt로 넘긴다(일시정지·히트스톱 때 같이 멈춤).
    /// 발사·불발 뒤에는 Reset, 라운드 시작에는 Restart(이전 발사가 없으므로 바로 발사 가능, 10/3 결정).
    /// </summary>
    public sealed class FireCooldown
    {
        private float minManualInterval;
        private float sinceReset;
        private bool restarted;

        /// <summary>생성 직후 = Restart() 상태.</summary>
        /// <exception cref="ArgumentOutOfRangeException">minManualInterval이 0 미만이거나 NaN</exception>
        public FireCooldown(float minManualInterval)
        {
            MinManualInterval = minManualInterval;
            Restart();
        }

        /// <summary>발사 버튼 최소 간격(초). 0이면 연타 제한 없음.</summary>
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

        /// <summary>마지막 Reset 뒤 MinManualInterval이 지났으면 true. Restart 직후에도 true.</summary>
        public bool CanFireNow => restarted || sinceReset >= minManualInterval;

        /// <summary>경과 시간을 누적한다. 발사는 하지 않는다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">dt가 0 미만이거나 NaN</exception>
        public void Tick(float dt)
        {
            if (!(dt >= 0f))
                throw new ArgumentOutOfRangeException(nameof(dt), dt, "0 이상이어야 합니다.");
            sinceReset += dt;
        }

        /// <summary>CanFireNow면 Reset 후 true. 아니면 false이고 상태는 그대로.</summary>
        public bool TryFireNow()
        {
            if (!CanFireNow) return false;
            Reset();
            return true;
        }

        /// <summary>발사·불발 뒤: 경과 0(최소 간격이 지날 때까지 CanFireNow false).</summary>
        public void Reset()
        {
            sinceReset = 0f;
            restarted = false;
        }

        /// <summary>라운드 시작: CanFireNow = true.</summary>
        public void Restart()
        {
            Reset();
            restarted = true;
        }
    }
}

using System;
using UnityEngine;

namespace Game.Core
{
    // 소유: A(Combat). 발행은 FireController만.
    public static partial class EventManager
    {
        /// <summary>발사 타이머가 처음부터 다시 시작됨(발사·불발·라운드 시작). interval초 동안 scaled 시간으로 흐른다.</summary>
        public static event Action<float> FireTimerReset;
        public static void RaiseFireTimerReset(float interval) => Invoke(FireTimerReset, interval);

        /// <summary>즉시 발사 가능 여부가 바뀜. 라운드 시작 때는 변화가 없어도 재발행.</summary>
        public static event Action<bool> FireNowAvailabilityChanged;
        public static void RaiseFireNowAvailabilityChanged(bool canFire) => Invoke(FireNowAvailabilityChanged, canFire);

        /// <summary>탄약 소모 성공. power = IPowerFormula.PowerOf(level), level = 소모한 블록 레벨.</summary>
        public static event Action<int, int> Fired;
        public static void RaiseFired(int power, int level) => Invoke(Fired, power, level);

        /// <summary>대기열이 가득 차 위력이 작은 미사일이 사라짐(블록은 이미 소모됨). 소멸 효과는 CombatVfxDirector(T25)가 구독.</summary>
        public static event Action<int> MissileDiscarded;
        public static void RaiseMissileDiscarded(int power) => Invoke(MissileDiscarded, power);

        /// <summary>빈 그리드라 불발. 흔들림·효과음은 Feedback(B)이 구독.</summary>
        public static event Action Misfired;
        public static void RaiseMisfired() => Invoke(Misfired);

        /// <summary>포대 위 대기 미사일 수가 바뀜. 라운드 시작 때 0으로 재발행.</summary>
        public static event Action<int> MissileQueueChanged;
        public static void RaiseMissileQueueChanged(int waiting) => Invoke(MissileQueueChanged, waiting);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCombat()
        {
            FireTimerReset = null;
            FireNowAvailabilityChanged = null;
            Fired = null;
            MissileDiscarded = null;
            Misfired = null;
            MissileQueueChanged = null;
        }
    }
}

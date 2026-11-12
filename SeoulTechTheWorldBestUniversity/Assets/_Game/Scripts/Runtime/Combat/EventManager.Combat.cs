using System;
using UnityEngine;

namespace Game.Core
{
    // 소유: A(Combat). 발행은 FireController만.
    public static partial class EventManager
    {
        /// <summary>발사 버튼 가능 여부가 바뀜(발사·불발 뒤 최소 간격 동안 false). 라운드 시작 때는 변화가 없어도 재발행.</summary>
        public static event Action<bool> FireNowAvailabilityChanged;
        public static void RaiseFireNowAvailabilityChanged(bool canFire) => Invoke(FireNowAvailabilityChanged, canFire);

        /// <summary>탄약 소모 성공. power = IPowerFormula.PowerOf(level)(치명타면 × CombatConfig.critMultiplier), level = 소모한 블록 레벨.</summary>
        public static event Action<int, int> Fired;
        public static void RaiseFired(int power, int level) => Invoke(Fired, power, level);

        /// <summary>
        /// 치명타 발사(10/4 T38). 발사 때 미사일 1발마다 판정해 치명타면 Fired 바로 다음에 발행한다(명중 시점이 아님).
        /// position = 출격 대기 위치(FireController.WaitingPosition), damage = 배율을 곱한 미사일 위력(= 같은 발사의 Fired power).
        /// </summary>
        public static event Action<Vector3, int> CriticalHit;
        public static void RaiseCriticalHit(Vector3 position, int damage) => Invoke(CriticalHit, position, damage);

        /// <summary>대기열이 가득 차 위력이 작은 미사일이 사라짐(블록은 이미 소모됨). 소멸 효과는 CombatVfxDirector(T25)가 구독.</summary>
        public static event Action<int> MissileDiscarded;
        public static void RaiseMissileDiscarded(int power) => Invoke(MissileDiscarded, power);

        /// <summary>빈 그리드라 불발. 흔들림·효과음은 Feedback(B)이 구독.</summary>
        public static event Action Misfired;
        public static void RaiseMisfired() => Invoke(Misfired);

        /// <summary>포대 위 대기 미사일 수가 바뀜. 라운드 시작 때 0으로 재발행.</summary>
        public static event Action<int> MissileQueueChanged;
        public static void RaiseMissileQueueChanged(int waiting) => Invoke(MissileQueueChanged, waiting);

        /// <summary>
        /// 패배 연출(10/29 피드백) 중 포대가 조각나는 순간. 발행은 TurretDefeatEffect만. position = 포대 위치.
        /// 소리·셰이크는 Feedback(B)이 구독.
        /// </summary>
        public static event Action<Vector3> DefeatShattered;
        public static void RaiseDefeatShattered(Vector3 position) => Invoke(DefeatShattered, position);

        /// <summary>
        /// 패배 연출이 끝남(GameOver 상태에서 1번). 발행은 TurretDefeatEffect만. UIScreenRouter가 이때 결과 화면을 띄운다
        /// (연출이 없는 씬을 위해 라우터에는 대기 상한이 있다).
        /// </summary>
        public static event Action DefeatPresentationFinished;
        public static void RaiseDefeatPresentationFinished() => Invoke(DefeatPresentationFinished);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCombat()
        {
            DefeatShattered = null;
            DefeatPresentationFinished = null;
            FireNowAvailabilityChanged = null;
            Fired = null;
            CriticalHit = null;
            MissileDiscarded = null;
            Misfired = null;
            MissileQueueChanged = null;
        }
    }
}

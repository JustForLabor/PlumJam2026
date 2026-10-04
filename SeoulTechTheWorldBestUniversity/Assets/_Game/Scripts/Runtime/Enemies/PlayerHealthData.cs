using System;
using UnityEngine;

namespace Game.Enemies
{
    [CreateAssetMenu(menuName = "Game/Enemies/Player Health Data")]
    public sealed class PlayerHealthData : ScriptableObject
    {
        [Header("플레이어 HP (하트)")]
        [Tooltip("강화 0레벨의 최대 HP(하트 수, 예 5). 라운드 시작 때 읽음(HP가 가득 찬 상태로 시작).")]
        [Min(1)] public int BaseMax = 5;
        [Tooltip("최대 HP 강화(MaxHp) 1레벨당 늘어나는 하트 수(예 1). 최대 HP = BaseMax + 레벨 × 이 값(상한 = max(BaseMax, 99)). 라운드 시작 때 읽음.")]
        [Min(0)] public int MaxPerUpgradeLevel = 1;

        /// <summary>
        /// 강화로 늘어나는 최대 HP의 안전 상한(10/4 상점 무제한). 하트 1개 = HUD 오브젝트 1개라 저장 데이터의 레벨이 아주 크면
        /// 오브젝트를 수없이 만들게 되므로 여기서 멈춘다. 구매로는 닿지 않는다(비용이 레벨 약 48에서 int 상한). BaseMax가 더 크면 BaseMax.
        /// </summary>
        public const int UpgradedMaxCap = 99;

        public int MaxAt(int level)
        {
            if (BaseMax <= 0) throw new ArgumentOutOfRangeException(nameof(BaseMax), "BaseMax must be positive.");
            if (MaxPerUpgradeLevel < 0) throw new ArgumentOutOfRangeException(nameof(MaxPerUpgradeLevel), "MaxPerUpgradeLevel must be nonnegative.");
            if (level < 0) throw new ArgumentOutOfRangeException(nameof(level));
            long upgraded = (long)BaseMax + (long)level * MaxPerUpgradeLevel;
            return (int)Math.Min(upgraded, Math.Max(BaseMax, UpgradedMaxCap));
        }
    }
}

using System;

namespace Game.Combat
{
    /// <summary>
    /// 포대 위 대기 슬롯을 몇 개까지 그릴지 정하는 규칙. 슬롯 0 = 대기 위치(FireController.WaitingPosition),
    /// 슬롯 i는 그 위로 spacing × i(월드 유닛)에 놓인다. 위 여유 높이(방어선 y − 슬롯 0의 y) 안에 놓이는 슬롯만 그리고,
    /// 대기 미사일이 더 많으면 포대가 "+N"으로 표시한다(10/3 결정).
    /// </summary>
    public static class WaitingSlots
    {
        /// <summary>
        /// 대기 미사일 상한(LaunchQueue.Capacity) = baseCapacity + level × perLevel(10/4 T38 대기 미사일 칸 업그레이드).
        /// baseCapacity 0 = 상한 없음이라 레벨과 관계없이 0. int 범위를 넘으면 int.MaxValue로 포화.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">baseCapacity·level·perLevel 중 하나라도 0 미만</exception>
        public static int CapacityAt(int baseCapacity, int level, int perLevel)
        {
            if (baseCapacity < 0)
                throw new ArgumentOutOfRangeException(nameof(baseCapacity), baseCapacity, "기본 대기 미사일 수는 0 이상이어야 합니다(0 = 상한 없음). CombatConfig.maxWaiting을 확인하세요.");
            if (level < 0)
                throw new ArgumentOutOfRangeException(nameof(level), level, "대기 미사일 칸 업그레이드 레벨은 0 이상이어야 합니다.");
            if (perLevel < 0)
                throw new ArgumentOutOfRangeException(nameof(perLevel), perLevel, "레벨당 대기 미사일 칸은 0 이상이어야 합니다. CombatConfig.waitingSlotsPerLevel을 확인하세요.");
            if (baseCapacity == 0) return 0;
            return (int)Math.Min(int.MaxValue, baseCapacity + (long)level * perLevel);
        }

        /// <summary>
        /// 그릴 수 있는 슬롯 수(0..capacityOfViews).
        /// availableHeight = 방어선 y − 슬롯 0의 y. 0 미만이면 슬롯 0부터 방어선 위라 공간이 없으므로 0(정상).
        /// spacing = 0이면 슬롯이 모두 같은 자리에 겹치므로 1(정상).
        /// 그 밖에는 i × spacing ≤ availableHeight인 슬롯 i의 수 = floor(availableHeight / spacing) + 1.
        /// capacityOfViews = 준비된 슬롯 오브젝트 수. 결과는 이 값을 넘지 않는다.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">
        /// availableHeight가 NaN·무한대, spacing이 음수·NaN·무한대, 또는 capacityOfViews가 0 미만
        /// </exception>
        public static int VisibleCount(float availableHeight, float spacing, int capacityOfViews)
        {
            if (float.IsNaN(availableHeight) || float.IsInfinity(availableHeight))
                throw new ArgumentOutOfRangeException(nameof(availableHeight), availableHeight,
                    "[Combat] 대기 슬롯 여유 높이(방어선 y − 슬롯 0의 y)는 유한한 값이어야 합니다. IPlayfield.DefenseLineY·TurretPosition(Layout)을 확인하세요.");
            if (!(spacing >= 0f) || float.IsInfinity(spacing))
                throw new ArgumentOutOfRangeException(nameof(spacing), spacing,
                    "[Combat] 대기 슬롯 간격은 0 이상의 유한한 값이어야 합니다. CombatConfig.WaitingSlotSpacing을 확인하세요.");
            if (capacityOfViews < 0)
                throw new ArgumentOutOfRangeException(nameof(capacityOfViews), capacityOfViews, "0 이상이어야 합니다.");
            if (availableHeight < 0f) return 0;
            if (spacing == 0f) return Math.Min(1, capacityOfViews);
            // spacing이 아주 작으면 int를 넘을 수 있으므로 double로 센 뒤 상한으로 자른다.
            double fitting = Math.Floor((double)availableHeight / spacing) + 1d;
            return fitting >= capacityOfViews ? capacityOfViews : (int)fitting;
        }
    }
}

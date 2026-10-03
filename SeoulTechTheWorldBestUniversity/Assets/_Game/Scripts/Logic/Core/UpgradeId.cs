namespace Game.Core
{
    /// <summary>
    /// 상점 업그레이드 항목(S3에서 내용 확정). 값은 저장 데이터에 쓰이므로 이미 있는 값의 숫자·이름을 바꾸지 않는다.
    /// </summary>
    public enum UpgradeId
    {
        BaseDamage = 0,
        CarryOver = 1,
        MaxHp = 2,
        SkillArea = 3,
        SkillPierce = 4,
        /// <summary>그리드 크기(Craft, B). 10/4 T32 상점.</summary>
        GridSize = 5,
        /// <summary>빈 그리드 보충 수(Craft, B). 10/4 T32 상점.</summary>
        RefillCount = 6,
        /// <summary>치명타 확률(Combat, A). 레벨 × CombatConfig.critChancePerLevel. 10/4 T32 상점.</summary>
        CritChance = 7,
        /// <summary>대기 미사일 칸(Combat, A). 상한 = maxWaiting + 레벨 × CombatConfig.waitingSlotsPerLevel. 10/4 T38.</summary>
        WaitingSlots = 8
    }
}

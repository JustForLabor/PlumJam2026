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
        SkillPierce = 4
    }
}

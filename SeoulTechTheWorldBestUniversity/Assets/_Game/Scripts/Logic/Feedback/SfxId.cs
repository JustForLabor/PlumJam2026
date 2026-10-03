namespace Game.Feedback
{
    /// <summary>
    /// 효과음 식별자. SfxLibrary 에셋에 숫자로 저장되므로 번호를 바꾸거나 재사용하지 않고, 새 값은 끝에 새 번호로 추가한다(10/4 결정).
    /// </summary>
    public enum SfxId
    {
        None = 0,
        UiClick = 1,
        UiBack = 2,
        GameStart = 3,
        GameOver = 4,
        Merge = 5,
        MergeBig = 6,
        Fire = 7,
        Misfire = 8,
        Hit = 9,
        EnemyKill = 10,
        BossKill = 11,
        LineHit = 12,
        WaveStart = 13,
        BossWarning = 14
    }

    /// <summary>배경음 식별자. 번호 규칙은 SfxId와 같다.</summary>
    public enum BgmId
    {
        None = 0,
        Menu = 1,
        Battle = 2
    }
}

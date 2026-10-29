namespace Game.Core
{
    /// <summary>
    /// 새 라운드의 시작 웨이브(10/29 피드백: 세이브포인트). Meta(MetaService)가 구현하고 Enemies(EnemySpawner)가 RoundStarted 때 읽는다.
    /// 해금한 세이브포인트(1, 11, 21, …) 중 메뉴에서 고른 값.
    /// </summary>
    public interface IStartWaveSource
    {
        /// <summary>1 이상. 해금한 세이브포인트가 없으면 1.</summary>
        int SelectedStartWave { get; }

        /// <summary>
        /// 고른 시작 웨이브에서 처음 놓이는 블록 레벨(1 이상, 1 = 보통 시작). Craft(CraftGridView)가 RoundStarted 때 읽는다(10/29).
        /// </summary>
        int StartBlockLevel { get; }

        /// <summary>
        /// 고른 시작 웨이브에서 그 판 동안 새 블록 레벨에 더할 값(0 이상, 0 = 보통). Craft(CraftGridView)가 RoundStarted 때 읽는다(10/30).
        /// </summary>
        int SpawnLevelBonus { get; }
    }
}

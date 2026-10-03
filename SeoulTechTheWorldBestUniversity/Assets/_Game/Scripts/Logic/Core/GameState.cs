namespace Game.Core
{
    /// <summary>게임 전체 상태. 전이는 GameManager만 수행한다.</summary>
    public enum GameState
    {
        Boot,
        Menu,
        Playing,
        Paused,
        GameOver
    }
}

namespace Game.Core
{
    /// <summary>업그레이드 레벨 조회. Meta(C)가 구현하고 A·C가 RoundStarted 때 읽는다.</summary>
    public interface IUpgradeQuery
    {
        /// <summary>구매하지 않았으면 0.</summary>
        int GetLevel(UpgradeId id);
    }
}

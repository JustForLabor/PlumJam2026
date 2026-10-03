namespace Game.Core
{
    /// <summary>
    /// 발사할 블록 공급원. Craft(B)가 구현하고 Combat(A)이 사용한다. 전투 쪽과 그리드의 유일한 접점.
    /// </summary>
    public interface IAmmoSource
    {
        /// <summary>
        /// 최고 레벨 블록 중 하나를 랜덤으로 골라 그리드에서 제거하고 그 레벨을 돌려준다.
        /// 그리드가 비어 있으면 false.
        /// </summary>
        bool TryConsume(out int level);
    }
}

namespace Game.Core
{
    /// <summary>조준 대상 공급. Enemies(C)의 EnemyRegistry가 구현한다.</summary>
    public interface ITargetProvider
    {
        /// <summary>방어선에 가장 가까운(가장 아래) 살아 있는 적. 없으면 false.</summary>
        bool TryGetFrontmost(out ITarget target);
    }
}

namespace Game.Core
{
    /// <summary>조준 대상 공급. Enemies(C)의 EnemyRegistry가 구현한다.</summary>
    public interface ITargetProvider
    {
        /// <summary>
        /// 전장(화면) 안에 들어온 살아 있는 적 중 방어선에 가장 가까운(가장 아래) 적. 없으면 false.
        /// 적은 전장 위 밖에서 출발하므로, 아직 들어오지 않은 적은 고르지 않는다(10/3 결정). 들어왔는지의 기준은 구현(C)이 정한다.
        /// true면 target은 null·파괴된 오브젝트·죽은 적(IsAlive false)이 아니어야 한다(Combat이 검사해 어기면 InvalidOperationException).
        /// </summary>
        bool TryGetFrontmost(out ITarget target);
    }
}

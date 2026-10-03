using Game.Core;

namespace Game.Enemies
{
    public enum EnemyExit { Killed = 0, ReachedLine = 1, Despawned = 2 }
    public interface IEnemyHook
    {
        void OnSpawned(Enemy enemy);
        void OnHit(Enemy enemy, HitResult result);
        /// <summary>Despawned(라운드 정리)에서는 추가 스폰을 하지 않는다. 분열 등 추가 스폰은 Killed에서만 수행한다.</summary>
        void OnExit(Enemy enemy, EnemyExit reason);
    }
}

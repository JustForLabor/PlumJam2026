using Game.Core;

namespace Game.Enemies
{
    public enum EnemyExit { Killed = 0, ReachedLine = 1, Despawned = 2 }
    public interface IEnemyHook
    {
        void OnSpawned(Enemy enemy);
        void OnHit(Enemy enemy, HitResult result);
        void OnExit(Enemy enemy, EnemyExit reason);
    }
}

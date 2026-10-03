using Game.Core;

namespace Game.Enemies
{
    public enum EnemyExit { Killed, ReachedLine, Despawned }
    public interface IEnemyHook
    {
        void OnSpawned(Enemy enemy);
        void OnHit(Enemy enemy, HitResult result);
        void OnExit(Enemy enemy, EnemyExit reason);
    }
}

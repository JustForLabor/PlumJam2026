using UnityEngine;

namespace Game.Enemies
{
    public interface IEnemySpawner
    {
        /// <summary>훅의 추가 스폰은 OnExit의 Killed에서만 수행하며 Despawned(라운드 정리)에서는 호출하지 않는다.</summary>
        /// <exception cref="System.InvalidOperationException">DespawnAll이 라운드를 정리하는 중에 호출됨.</exception>
        Enemy Spawn(EnemyData data, Vector3 position, float hpScale = 1f, float speedScale = 1f);
    }
}

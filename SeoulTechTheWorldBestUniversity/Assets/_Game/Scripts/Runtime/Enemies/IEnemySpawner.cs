using UnityEngine;

namespace Game.Enemies
{
    public interface IEnemySpawner
    {
        Enemy Spawn(EnemyData data, Vector3 position, float hpScale = 1f, float speedScale = 1f);
    }
}

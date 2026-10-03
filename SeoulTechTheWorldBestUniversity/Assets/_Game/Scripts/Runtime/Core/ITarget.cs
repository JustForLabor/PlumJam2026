using UnityEngine;

namespace Game.Core
{
    /// <summary>유도탄이 노리는 대상. Enemies(C)의 Enemy가 구현한다.</summary>
    public interface ITarget
    {
        Vector3 Position { get; }
        int Hp { get; }
        bool IsAlive { get; }

        /// <summary>내부에서 HitRule.Resolve로 처리한다. 이미 죽었으면 default.</summary>
        HitResult ReceiveHit(int power);
    }
}

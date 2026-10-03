using UnityEngine;

namespace Game.Core
{
    /// <summary>유도탄이 노리는 대상. Enemies(C)의 Enemy가 구현한다.</summary>
    public interface ITarget
    {
        Vector3 Position { get; }
        int Hp { get; }

        /// <summary>Hp가 0이 되는 바로 그 호출 안에서 false가 된다(풀 반환이 한 프레임 늦어도). 풀에서 꺼내 초기화하기 전에도 false.</summary>
        bool IsAlive { get; }

        /// <summary>
        /// 생애 번호(10/4 결정). 같은 오브젝트가 풀에서 다시 꺼내져 새 적으로 초기화될 때마다 바뀌고, 한 생애 동안은 그대로다.
        /// 유도탄은 목표를 잡을 때 이 값을 기억했다가 달라지면 '이미 죽은 목표'로 보고 다시 고른다
        /// (쫓던 적이 죽어 풀로 돌아갔다가 새 적으로 다시 나오면 그 새 적을 쫓지 않게). 구현은 초기화마다 1씩 늘리면 된다.
        /// </summary>
        int SpawnId { get; }

        /// <summary>
        /// 피격. 내부에서 HitRule.Resolve로 처리한다. 호출하는 쪽은 IsAlive(와 SpawnId)를 확인한 뒤에만 부른다.
        /// 살아 있으면 결과의 Damage는 1 이상이어야 한다(Missile이 검사해 아니면 InvalidOperationException).
        /// 이미 죽었으면 default(Damage 0). power &lt; 1 → ArgumentOutOfRangeException(HitRule).
        /// </summary>
        HitResult ReceiveHit(int power);
    }
}

using UnityEngine;

namespace Game.Craft
{
    /// <summary>
    /// 스와이프 입력(SwipeInput)이 판 영역과 칸 크기를 묻는 인터페이스(T04, 10/3 결정).
    /// CraftGridView(B, T13) 명세의 같은 이름 두 멤버를 그대로 옮긴 것이라, CraftGridView는 선언에 `, ISwipeArea`만 붙이면 된다
    /// (public sealed class CraftGridView : MonoBehaviour, IAmmoSource, ISwipeArea).
    /// SwipeInput은 CraftGridView를 직접 참조하지 않고 인스펙터의 InterfaceRef&lt;ISwipeArea&gt;로 같은 프리팹의 CraftGridView를 연결한다.
    /// 좌표는 월드(y 위쪽 +). 영역 맞춤 스케일이 해상도에 따라 바뀌므로 SwipeInput은 값을 캐시하지 않고 쓸 때마다 읽는다.
    /// </summary>
    public interface ISwipeArea
    {
        /// <summary>월드 좌표가 판 영역 안인지. SwipeInput은 제스처 시작점(누른 지점)에만 묻는다(누른 뒤 판 밖으로 나가도 제스처는 이어진다).</summary>
        bool ContainsWorldPoint(Vector2 world);

        /// <summary>
        /// 앵커 스케일을 반영한 칸 1개의 월드 크기. 최소 거리 = minDistanceCells × 이 값.
        /// SwipeInput이 읽을 때(제스처 추적 중 매 프레임) 항상 0보다 큰 유한한 값이어야 한다. 0 이하·NaN·무한대면 구현 오류로 보고 SwipeInput이 InvalidOperationException을 던진다.
        /// </summary>
        float CellWorldSize { get; }
    }
}

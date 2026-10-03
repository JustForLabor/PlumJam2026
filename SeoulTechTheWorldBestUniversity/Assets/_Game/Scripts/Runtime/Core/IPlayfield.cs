using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// 화면 배치에서 나온 월드 좌표. Layout(B)의 PlayfieldBounds가 구현한다.
    /// 값은 해상도·Safe Area가 바뀌면 달라지므로 Awake에서 캐시하지 말고 쓸 때 읽는다.
    /// </summary>
    public interface IPlayfield
    {
        /// <summary>전장 영역(월드). 적 스폰 X 범위. 적은 yMax 위 밖(전장 높이의 일정 비율, Enemies 설정)에서 출발한다(10/3 결정).</summary>
        Rect BattlefieldWorld { get; }

        /// <summary>
        /// 방어선 y(월드). 기본은 BattlefieldWorld.yMin(전장 아래 끝)이고 Layout의 방어선 위치 규칙으로 바꿀 수 있다.
        /// 적이 닿았는지는 Enemies의 닿음 판정 규칙이 정한다. 적 이동 거리 = 스폰 y − DefenseLineY.
        /// </summary>
        float DefenseLineY { get; }

        /// <summary>포대 위치. 미사일 대기 위치 = 포대 위 오프셋.</summary>
        Vector3 TurretPosition { get; }
    }
}

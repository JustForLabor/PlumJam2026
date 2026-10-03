using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// 화면 배치에서 나온 월드 좌표. Layout(B)의 PlayfieldBounds가 구현한다.
    /// 값은 해상도·Safe Area가 바뀌면 달라지므로 Awake에서 캐시하지 말고 쓸 때 읽는다.
    /// </summary>
    public interface IPlayfield
    {
        /// <summary>전장 영역(월드). 적 스폰 X 범위, 상단 y.</summary>
        Rect BattlefieldWorld { get; }

        /// <summary>= BattlefieldWorld.yMin. 이 y 아래로 내려오면 방어선 도달.</summary>
        float DefenseLineY { get; }

        /// <summary>포대 위치. 미사일 대기 위치 = 포대 위 오프셋.</summary>
        Vector3 TurretPosition { get; }
    }
}

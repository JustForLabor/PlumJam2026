using System;

namespace Game.Layout
{
    /// <summary>
    /// 화면 영역 이름. 위에서 아래 순서: Hud → Battlefield → TurretLine → Grid → ActionBar.
    /// 앵커(WorldRegionAnchor·UIRegionAnchor)가 씬·프리팹에 숫자로 저장하므로 기존 숫자는 바꾸지 말고 새 값은 끝에만 추가한다.
    /// </summary>
    public enum LayoutRegion
    {
        SafeArea = 0,
        Column = 1,
        Hud = 2,
        Battlefield = 3,
        TurretLine = 4,
        Grid = 5,
        ActionBar = 6
    }

    /// <summary>배경을 화면 끝까지 늘릴 변.</summary>
    [Flags]
    public enum EdgeBleed
    {
        None = 0,
        Top = 1,
        Bottom = 2,
        Left = 4,
        Right = 8,
        All = Top | Bottom | Left | Right
    }
}

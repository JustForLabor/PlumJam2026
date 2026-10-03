using System;

namespace Game.Layout
{
    /// <summary>화면 영역 이름. 위에서 아래 순서: Hud → Battlefield → TurretLine → Grid → ActionBar.</summary>
    public enum LayoutRegion
    {
        SafeArea,
        Column,
        Hud,
        Battlefield,
        TurretLine,
        Grid,
        ActionBar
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

using System;

namespace Game.Layout
{
    /// <summary>LayoutSolver.Solve 결과(불변). LayoutChanged 이벤트 페이로드. 사각형은 모두 픽셀, 좌하단 원점.</summary>
    public sealed class LayoutResult
    {
        public ScreenInfo Screen { get; }

        /// <summary>= Column.Width / ReferenceWidth. UI 배율.</summary>
        public float Scale { get; }

        /// <summary>전장 최소 높이를 맞추려고 Grid나 고정 영역을 줄였음(경고용).</summary>
        public bool IsCompressed { get; }

        public RectF SafeArea { get; }
        public RectF Column { get; }
        public RectF Hud { get; }
        public RectF Battlefield { get; }
        public RectF TurretLine { get; }
        public RectF Grid { get; }
        public RectF ActionBar { get; }

        /// <summary>TurretLine 안 포대 기준점(px).</summary>
        public (float x, float y) TurretPoint { get; }

        public WorldMapper Mapper { get; }

        internal LayoutResult(
            ScreenInfo screen, float scale, bool isCompressed,
            RectF column, RectF hud, RectF battlefield, RectF turretLine, RectF grid, RectF actionBar,
            (float x, float y) turretPoint, WorldMapper mapper)
        {
            Screen = screen;
            Scale = scale;
            IsCompressed = isCompressed;
            SafeArea = screen.SafeArea;
            Column = column;
            Hud = hud;
            Battlefield = battlefield;
            TurretLine = turretLine;
            Grid = grid;
            ActionBar = actionBar;
            TurretPoint = turretPoint;
            Mapper = mapper;
        }

        /// <exception cref="ArgumentOutOfRangeException">정의되지 않은 region</exception>
        public RectF Get(LayoutRegion region)
        {
            switch (region)
            {
                case LayoutRegion.SafeArea: return SafeArea;
                case LayoutRegion.Column: return Column;
                case LayoutRegion.Hud: return Hud;
                case LayoutRegion.Battlefield: return Battlefield;
                case LayoutRegion.TurretLine: return TurretLine;
                case LayoutRegion.Grid: return Grid;
                case LayoutRegion.ActionBar: return ActionBar;
                default: throw new ArgumentOutOfRangeException(nameof(region), region, "정의되지 않은 영역입니다.");
            }
        }

        /// <summary>지정한 변을 화면 끝까지 늘린 사각형(배경용).</summary>
        public RectF Get(LayoutRegion region, EdgeBleed bleed)
        {
            RectF r = Get(region);
            bool left = (bleed & EdgeBleed.Left) != 0;
            bool right = (bleed & EdgeBleed.Right) != 0;
            bool bottom = (bleed & EdgeBleed.Bottom) != 0;
            bool top = (bleed & EdgeBleed.Top) != 0;

            // 늘리지 않는 축은 원래 값을 그대로 써서 부동소수점 오차가 생기지 않게 한다.
            float x = r.X, width = r.Width;
            if (left || right)
            {
                x = left ? 0f : r.X;
                width = (right ? Screen.Width : r.XMax) - x;
            }

            float y = r.Y, height = r.Height;
            if (bottom || top)
            {
                y = bottom ? 0f : r.Y;
                height = (top ? Screen.Height : r.YMax) - y;
            }

            return new RectF(x, y, width, height);
        }

        public override string ToString() =>
            $"Layout {Screen} scale={Scale:0.###} compressed={IsCompressed} hud={Hud} bf={Battlefield} turret={TurretLine} grid={Grid} action={ActionBar}";
    }
}

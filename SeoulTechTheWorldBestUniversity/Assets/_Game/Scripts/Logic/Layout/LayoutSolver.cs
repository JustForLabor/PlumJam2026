using System;

namespace Game.Layout
{
    /// <summary>
    /// 화면 → 영역 계산(순수 함수).
    /// SafeArea → Column(가로 중앙, 최대 가로/세로 비) → 위에서 아래로 Hud · Battlefield · TurretLine · Grid · ActionBar.
    /// Battlefield가 남는 높이를 전부 흡수하고, 하한보다 작으면 ① Grid 축소 ② Hud·TurretLine·ActionBar 같은 비율 축소.
    /// </summary>
    public static class LayoutSolver
    {
        /// <exception cref="ArgumentNullException">spec이 null</exception>
        /// <exception cref="ArgumentException">크기 없는 screen, spec.Validate 실패</exception>
        public static LayoutResult Solve(ScreenInfo screen, LayoutSpec spec)
        {
            if (spec == null) throw new ArgumentNullException(nameof(spec));
            if (!screen.IsValid) throw new ArgumentException("화면 크기가 없습니다(default ScreenInfo).", nameof(screen));
            spec.Validate();

            RectF safe = screen.SafeArea;

            float columnHeight = safe.Height;
            float columnWidth = Math.Min(safe.Width, columnHeight * spec.MaxColumnAspect);
            float columnX = safe.X + (safe.Width - columnWidth) * 0.5f;
            var column = new RectF(columnX, safe.Y, columnWidth, columnHeight);

            float scale = columnWidth / spec.ReferenceWidth;

            float hud = ClampedHeight(spec.Hud, columnHeight, scale);
            float turret = ClampedHeight(spec.TurretLine, columnHeight, scale);
            float action = ClampedHeight(spec.ActionBar, columnHeight, scale);
            float gridSide = Math.Min(columnWidth * spec.GridWidthRatio, columnHeight * spec.GridMaxHeightRatio);

            float battlefieldMin = columnHeight * spec.BattlefieldMinHeightRatio;
            float battlefield = columnHeight - hud - turret - gridSide - action;
            bool compressed = false;

            if (battlefield < battlefieldMin)
            {
                compressed = true;

                // ① Grid를 하한까지 줄인다.
                float gridMinSide = columnWidth * spec.GridMinWidthRatio;
                float gridShrink = Math.Min(battlefieldMin - battlefield, Math.Max(0f, gridSide - gridMinSide));
                gridSide -= gridShrink;
                battlefield += gridShrink;

                // ② 그래도 부족하면 고정 영역 3개를 같은 비율로 줄인다.
                if (battlefield < battlefieldMin)
                {
                    float fixedSum = hud + turret + action;
                    if (fixedSum > 0f)
                    {
                        float factor = Math.Max(0f, (fixedSum - (battlefieldMin - battlefield)) / fixedSum);
                        hud *= factor;
                        turret *= factor;
                        action *= factor;
                    }
                }
            }

            // 위에서 아래로 쌓는다. Battlefield는 나머지라 높이 합이 항상 열 높이와 같다.
            battlefield = Math.Max(0f, columnHeight - hud - turret - gridSide - action);

            float top = column.YMax;
            var hudRect = new RectF(columnX, top - hud, columnWidth, hud);
            var battlefieldRect = new RectF(columnX, hudRect.Y - battlefield, columnWidth, battlefield);
            var turretRect = new RectF(columnX, battlefieldRect.Y - turret, columnWidth, turret);
            var gridRect = new RectF(columnX + (columnWidth - gridSide) * 0.5f, turretRect.Y - gridSide, gridSide, gridSide);
            var actionRect = new RectF(columnX, column.Y, columnWidth, action);

            (float x, float y) turretPoint = turretRect.PointAt(spec.TurretAnchorX, spec.TurretAnchorY);
            var mapper = new WorldMapper(screen, column, spec.ColumnWorldWidth);

            return new LayoutResult(screen, scale, compressed, column, hudRect, battlefieldRect, turretRect, gridRect, actionRect, turretPoint, mapper);
        }

        private static float ClampedHeight(RegionRule rule, float columnHeight, float scale)
        {
            float raw = columnHeight * rule.HeightRatio;
            return Math.Min(Math.Max(raw, rule.MinRef * scale), rule.MaxRef * scale);
        }
    }
}

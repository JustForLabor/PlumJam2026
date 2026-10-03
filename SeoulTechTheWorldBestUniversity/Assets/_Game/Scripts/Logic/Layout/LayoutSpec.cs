using System;

namespace Game.Layout
{
    /// <summary>고정 높이 영역(Hud·TurretLine·ActionBar) 규칙. 높이 = clamp(열 높이 × HeightRatio, MinRef × Scale, MaxRef × Scale).</summary>
    public readonly struct RegionRule
    {
        /// <summary>열 높이 대비 비율.</summary>
        public float HeightRatio { get; }

        /// <summary>기준 폭(ReferenceWidth) 열에서의 최소 높이(px).</summary>
        public float MinRef { get; }

        /// <summary>기준 폭(ReferenceWidth) 열에서의 최대 높이(px).</summary>
        public float MaxRef { get; }

        public RegionRule(float heightRatio, float minRef, float maxRef)
        {
            HeightRatio = heightRatio;
            MinRef = minRef;
            MaxRef = maxRef;
        }

        public override string ToString() => $"({HeightRatio}, {MinRef}~{MaxRef})";
    }

    /// <summary>배치 설정. 값은 LayoutSpecAsset에서 복사해 채운다. 잘못된 값은 Validate에서 ArgumentException.</summary>
    public sealed class LayoutSpec
    {
        /// <summary>열 최대 가로/세로 비. 태블릿에서 남는 좌우가 여백이 된다. 0.625 = 10:16.</summary>
        public float MaxColumnAspect = 0.625f;

        /// <summary>UI·최소/최대 높이의 기준 열 너비(px). Scale = Column.Width / ReferenceWidth.</summary>
        public float ReferenceWidth = 1080f;

        /// <summary>열의 월드 너비(유닛). 카메라는 이 폭을 기기와 무관하게 고정한다.</summary>
        public float ColumnWorldWidth = 9f;

        public RegionRule Hud = new RegionRule(0.07f, 120f, 180f);
        public RegionRule TurretLine = new RegionRule(0.09f, 160f, 240f);
        public RegionRule ActionBar = new RegionRule(0.09f, 150f, 220f);

        /// <summary>Grid 한 변 = min(열 너비 × GridWidthRatio, 열 높이 × GridMaxHeightRatio).</summary>
        public float GridWidthRatio = 0.92f;
        public float GridMaxHeightRatio = 0.40f;

        /// <summary>전장이 부족할 때 Grid를 줄일 수 있는 하한(열 너비 비).</summary>
        public float GridMinWidthRatio = 0.60f;

        /// <summary>전장 높이 하한(열 높이 비).</summary>
        public float BattlefieldMinHeightRatio = 0.30f;

        /// <summary>TurretLine 안 포대 기준점(정규화, 0,0 = 좌하단). 위쪽은 미사일 대기 공간.</summary>
        public float TurretAnchorX = 0.5f;
        public float TurretAnchorY = 0.35f;

        public static LayoutSpec CreateDefault() => new LayoutSpec();

        public LayoutSpec Clone() => (LayoutSpec)MemberwiseClone();

        /// <exception cref="ArgumentException">음수·NaN, min이 max 초과, 높이 비율 합 &gt; 1 등</exception>
        public void Validate()
        {
            RequirePositive(MaxColumnAspect, nameof(MaxColumnAspect));
            RequirePositive(ReferenceWidth, nameof(ReferenceWidth));
            RequirePositive(ColumnWorldWidth, nameof(ColumnWorldWidth));

            ValidateRule(Hud, nameof(Hud));
            ValidateRule(TurretLine, nameof(TurretLine));
            ValidateRule(ActionBar, nameof(ActionBar));

            RequireRatio(GridWidthRatio, nameof(GridWidthRatio));
            RequireRatio(GridMaxHeightRatio, nameof(GridMaxHeightRatio));
            RequireRatio(GridMinWidthRatio, nameof(GridMinWidthRatio));
            RequireRatio(BattlefieldMinHeightRatio, nameof(BattlefieldMinHeightRatio));

            if (GridMinWidthRatio > GridWidthRatio)
                throw new ArgumentException($"GridMinWidthRatio({GridMinWidthRatio})가 GridWidthRatio({GridWidthRatio})보다 큽니다.", nameof(GridMinWidthRatio));

            RequireUnit(TurretAnchorX, nameof(TurretAnchorX));
            RequireUnit(TurretAnchorY, nameof(TurretAnchorY));

            float ratioSum = Hud.HeightRatio + TurretLine.HeightRatio + ActionBar.HeightRatio + GridMaxHeightRatio + BattlefieldMinHeightRatio;
            if (ratioSum > 1f)
                throw new ArgumentException($"높이 비율 합(Hud+TurretLine+ActionBar+GridMaxHeight+BattlefieldMin = {ratioSum})이 1을 넘습니다.");
        }

        private static void ValidateRule(RegionRule rule, string name)
        {
            if (!RectF.IsFinite(rule.HeightRatio) || rule.HeightRatio < 0f || rule.HeightRatio > 1f)
                throw new ArgumentException($"{name}.HeightRatio는 0~1이어야 합니다: {rule.HeightRatio}", name);
            if (!RectF.IsFinite(rule.MinRef) || rule.MinRef < 0f)
                throw new ArgumentException($"{name}.MinRef는 0 이상이어야 합니다: {rule.MinRef}", name);
            if (!RectF.IsFinite(rule.MaxRef) || rule.MaxRef < 0f)
                throw new ArgumentException($"{name}.MaxRef는 0 이상이어야 합니다: {rule.MaxRef}", name);
            if (rule.MinRef > rule.MaxRef)
                throw new ArgumentException($"{name}.MinRef({rule.MinRef})가 MaxRef({rule.MaxRef})보다 큽니다.", name);
        }

        private static void RequirePositive(float value, string name)
        {
            if (!RectF.IsFinite(value) || value <= 0f)
                throw new ArgumentException($"{name}는 0보다 커야 합니다: {value}", name);
        }

        private static void RequireRatio(float value, string name)
        {
            if (!RectF.IsFinite(value) || value <= 0f || value > 1f)
                throw new ArgumentException($"{name}는 0 초과 1 이하여야 합니다: {value}", name);
        }

        private static void RequireUnit(float value, string name)
        {
            if (!RectF.IsFinite(value) || value < 0f || value > 1f)
                throw new ArgumentException($"{name}는 0~1이어야 합니다: {value}", name);
        }
    }
}

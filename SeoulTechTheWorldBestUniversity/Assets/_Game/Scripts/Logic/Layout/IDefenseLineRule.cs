using System;

namespace Game.Layout
{
    /// <summary>
    /// 방어선 위치 규칙. 레이아웃 결과에서 방어선 y(픽셀, 좌하단 원점)를 정한다.
    /// 순수 함수(상태·랜덤 없음). 새 규칙 = 이 인터페이스 구현 + DefenseLineRuleAsset 서브클래스 + 에셋 하나.
    /// </summary>
    public interface IDefenseLineRule
    {
        /// <exception cref="ArgumentNullException">layout이 null</exception>
        float ResolvePixelY(LayoutResult layout);
    }

    /// <summary>기본 규칙: 방어선 = 전장 아래 끝(= TurretLine 윗변).</summary>
    public sealed class BattlefieldBottomDefenseLineRule : IDefenseLineRule
    {
        public float ResolvePixelY(LayoutResult layout)
        {
            if (layout == null) throw new ArgumentNullException(nameof(layout));
            return layout.Battlefield.Y;
        }
    }
}

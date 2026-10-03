using System;

namespace Game.Layout
{
    /// <summary>
    /// 방어선 위치 규칙(교체 가능, 10/3 결정). 입력·출력은 월드 단위. 순수 함수(상태·랜덤 없음).
    /// 새 규칙 = 이 인터페이스 구현 + DefenseLineRuleAsset 서브클래스 + 에셋 하나.
    /// </summary>
    public interface IDefenseLineRule
    {
        float ResolveY(RectF battlefieldWorld, RectF turretLineWorld);
    }

    /// <summary>기본: 방어선 = 전장 아래 끝(= TurretLine 윗변).</summary>
    public sealed class BattlefieldBottomRule : IDefenseLineRule
    {
        public float ResolveY(RectF battlefieldWorld, RectF turretLineWorld) => battlefieldWorld.Y;
    }

    /// <summary>방어선 = 전장 아래 끝 + 전장 높이 × ratio. 음수면 포대선 쪽으로 내려간다.</summary>
    public sealed class OffsetDefenseLineRule : IDefenseLineRule
    {
        private readonly float _ratio;

        /// <exception cref="ArgumentException">NaN 또는 −1~1 밖</exception>
        public OffsetDefenseLineRule(float ratioOfBattlefieldHeight)
        {
            if (float.IsNaN(ratioOfBattlefieldHeight) || ratioOfBattlefieldHeight < -1f || ratioOfBattlefieldHeight > 1f)
                throw new ArgumentException($"ratioOfBattlefieldHeight는 −1~1이어야 합니다: {ratioOfBattlefieldHeight}", nameof(ratioOfBattlefieldHeight));
            _ratio = ratioOfBattlefieldHeight;
        }

        public float ResolveY(RectF battlefieldWorld, RectF turretLineWorld) => battlefieldWorld.Y + battlefieldWorld.Height * _ratio;
    }
}

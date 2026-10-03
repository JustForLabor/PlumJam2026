using System;

namespace Game.Core
{
    /// <summary>
    /// 블록 레벨 → 위력. Combat(A)이 구현하고 블록 숫자(B)·HUD(C)가 읽는다.
    /// 블록에 표시되는 숫자 = 실제 위력이다.
    /// </summary>
    public interface IPowerFormula
    {
        /// <summary>기본 데미지 × 배율표[level − 1]. level ≥ 1 (상한 없음).</summary>
        int PowerOf(int level);

        /// <summary>기본 데미지 강화 등으로 PowerOf 결과가 바뀌었을 때.</summary>
        event Action Changed;
    }
}

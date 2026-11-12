using System;

namespace Game.Enemies
{
    /// <summary>
    /// 적이 방어선에 닿았을 때 플레이어가 받는 피해(10/30 규칙). 일반 적 = EnemyData.LineDamage, 보스 = 남은 체력과 관계없이 즉사(게임 오버).
    /// 즉사는 int.MaxValue 피해로 나타낸다(PlayerHealth.TryDamage가 0에서 멈춤).
    /// </summary>
    public static class LineDamageRule
    {
        /// <summary>보스가 닿았을 때의 피해(어떤 최대 체력이든 0으로 만든다).</summary>
        public const int Lethal = int.MaxValue;

        /// <exception cref="ArgumentOutOfRangeException">lineDamage &lt; 1</exception>
        public static int For(bool isBoss, int lineDamage)
        {
            if (lineDamage < 1) throw new ArgumentOutOfRangeException(nameof(lineDamage), lineDamage, "방어선 피해는 1 이상이어야 합니다. EnemyData.LineDamage를 확인하세요.");
            return isBoss ? Lethal : lineDamage;
        }
    }
}

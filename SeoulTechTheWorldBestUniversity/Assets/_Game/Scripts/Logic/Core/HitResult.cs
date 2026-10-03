namespace Game.Core
{
    /// <summary>한 번의 피격 결과. HitRule.Resolve만 만든다.</summary>
    public readonly struct HitResult
    {
        /// <summary>HP에서 실제로 깎인 양. 처치 시 = 처치 전 HP.</summary>
        public readonly int Damage;

        public readonly bool Killed;

        /// <summary>처치 시 power − hp, 아니면 0. 이월이 켜졌을 때만 사용한다(CombatConfig 기본 켜짐 또는 CarryOver 강화).</summary>
        public readonly int Overflow;

        internal HitResult(int damage, bool killed, int overflow)
        {
            Damage = damage;
            Killed = killed;
            Overflow = overflow;
        }

        public override string ToString() => $"Damage={Damage}, Killed={Killed}, Overflow={Overflow}";
    }
}

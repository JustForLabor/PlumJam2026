using System;
using Game.Core;
using NUnit.Framework;

namespace Game.Meta.Tests
{
    public sealed class MetaRulesTests
    {
        private static UpgradeRule Rule() => new UpgradeRule(UpgradeId.BaseDamage, 2, new[] { 10, 20 });
        [Test] public void Constructor_DuplicateId_ThrowsArgumentException() => Assert.Throws<ArgumentException>(() => new MetaRules(new[] { Rule(), Rule() }));
        [Test] public void Constructor_CostsLengthDiffersFromMaxLevel_ThrowsArgumentException() => Assert.Throws<ArgumentException>(() => new UpgradeRule(UpgradeId.MaxHp, 2, new[] { 10 }));
        [Test] public void Constructor_NegativeCost_ThrowsArgumentException() => Assert.Throws<ArgumentException>(() => new UpgradeRule(UpgradeId.MaxHp, 1, new[] { -1 }));
        [Test] public void Constructor_NegativeMaxLevel_ThrowsArgumentException() => Assert.Throws<ArgumentException>(() => new UpgradeRule(UpgradeId.MaxHp, -1, Array.Empty<int>()));
        [Test] public void CostFor_LevelOutOfRange_ThrowsArgumentException() { var r = Rule(); Assert.Throws<ArgumentException>(() => r.CostFor(-1)); Assert.Throws<ArgumentException>(() => r.CostFor(2)); }
        [Test] public void TryGetRule_UnknownId_ReturnsFalse() => Assert.That(new MetaRules(new[] { Rule() }).TryGetRule(UpgradeId.MaxHp, out _), Is.False);
        [Test] public void GetMaxLevel_UnknownId_ReturnsZero() => Assert.That(new MetaRules(new[] { Rule() }).GetMaxLevel(UpgradeId.MaxHp), Is.Zero);
        [Test] public void Rules_AfterConstruct_KeepsInputOrder() { var hp = new UpgradeRule(UpgradeId.MaxHp, 0, Array.Empty<int>()); var damage = Rule(); var input = new[] { hp, damage }; var rules = new MetaRules(input); input[0] = damage; Assert.That(rules.Rules[0], Is.SameAs(hp)); Assert.That(rules.Rules[1], Is.SameAs(damage)); }
        [Test] public void Costs_AfterConstruct_AreCopied() { var input = new[] { 10 }; var r = new UpgradeRule(UpgradeId.MaxHp, 1, input); input[0] = 0; Assert.That(r.CostFor(0), Is.EqualTo(10)); }
        [Test] public void NullRulesAndNullCosts_AreRejected() { Assert.Throws<ArgumentException>(() => new MetaRules(null)); Assert.Throws<ArgumentException>(() => new MetaRules(new UpgradeRule[] { null })); Assert.Throws<ArgumentException>(() => new UpgradeRule(UpgradeId.MaxHp, 1, null)); }
        [Test] public void UnknownUpgradeRule_IsRejected() => Assert.Throws<ArgumentException>(() => new UpgradeRule((UpgradeId)99, 0, Array.Empty<int>()));
    }
}

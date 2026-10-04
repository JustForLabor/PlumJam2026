using System;
using System.Collections.Generic;
using Game.Core;
using NUnit.Framework;

namespace Game.Meta.Tests
{
    public sealed class SaveDataRulesTests
    {
        private static MetaRules Rules() => new MetaRules(new[] { new UpgradeRule(UpgradeId.BaseDamage, 2, new[] { 10, 20 }) });
        private static SaveData Data(params UpgradeEntry[] entries) => new SaveData { Upgrades = new List<UpgradeEntry>(entries) };
        private static UpgradeEntry Entry(string id, int level) => new UpgradeEntry { Id = id, Level = level };
        [Test] public void CreateDefault_ReturnsCurrentVersionAndEmptyState() { var d = SaveDataRules.CreateDefault(); Assert.That(d.Version, Is.EqualTo(SaveData.CurrentVersion)); Assert.That(d.Currency, Is.Zero); Assert.That(d.TutorialSeen, Is.False); Assert.That(d.Upgrades, Is.Empty); }
        [Test] public void IsSupportedVersion_ZeroOrFuture_ReturnsFalse() { Assert.That(SaveDataRules.IsSupportedVersion(0), Is.False); Assert.That(SaveDataRules.IsSupportedVersion(2), Is.False); Assert.That(SaveDataRules.IsSupportedVersion(-1), Is.False); }
        [Test] public void IsSupportedVersion_CurrentVersion_ReturnsTrue() => Assert.That(SaveDataRules.IsSupportedVersion(SaveData.CurrentVersion), Is.True);
        [Test] public void Sanitize_ValidData_ReturnsZeroFixes() { var d = Data(Entry("BaseDamage", 1)); d.Currency = 20; Assert.That(SaveDataRules.Sanitize(d, Rules()), Is.Zero); Assert.That(d.Currency, Is.EqualTo(20)); Assert.That(d.Upgrades[0].Level, Is.EqualTo(1)); }
        [Test] public void Sanitize_NegativeCurrency_ClampsToZero() { var d = Data(); d.Currency = -1; Assert.That(SaveDataRules.Sanitize(d, Rules()), Is.EqualTo(1)); Assert.That(d.Currency, Is.Zero); }
        [Test] public void Sanitize_UnknownUpgradeId_RemovesEntry() { var d = Data(Entry("Missing", 1), Entry("MaxHp", 1)); Assert.That(SaveDataRules.Sanitize(d, Rules()), Is.EqualTo(2)); Assert.That(d.Upgrades, Is.Empty); }
        [Test] public void Sanitize_DuplicateEntries_KeepsHighestLevel() { var d = Data(Entry("BaseDamage", 2), Entry("BaseDamage", 1)); Assert.That(SaveDataRules.Sanitize(d, Rules()), Is.EqualTo(1)); Assert.That(d.Upgrades.Count, Is.EqualTo(1)); Assert.That(d.Upgrades[0].Level, Is.EqualTo(2)); }
        [Test] public void Sanitize_NullUpgradeList_BecomesEmpty() { var d = new SaveData { Upgrades = null }; Assert.That(SaveDataRules.Sanitize(d, Rules()), Is.EqualTo(1)); Assert.That(d.Upgrades, Is.Empty); }
        [Test] public void Sanitize_LevelOutOfRange_ClampsToRange() { var d = Data(Entry("BaseDamage", 9)); SaveDataRules.Sanitize(d, Rules()); Assert.That(d.Upgrades[0].Level, Is.EqualTo(2)); d = Data(Entry("BaseDamage", -1)); SaveDataRules.Sanitize(d, Rules()); Assert.That(d.Upgrades[0].Level, Is.Zero); }
        [Test] public void Sanitize_UnlimitedHugeLevel_KeepsLevel() { var rules = new MetaRules(new[] { new UpgradeRule(UpgradeId.MaxHp, 1, new[] { 10 }, true) }); var d = Data(Entry("MaxHp", 1000000)); Assert.That(SaveDataRules.Sanitize(d, rules), Is.Zero); Assert.That(d.Upgrades[0].Level, Is.EqualTo(1000000)); }
        [Test] public void Sanitize_NullData_ThrowsArgumentException() => Assert.Throws<ArgumentException>(() => SaveDataRules.Sanitize(null, Rules()));
        [Test] public void Sanitize_NumericNameAndNullEntry_AreRejected() { var d = Data(Entry("0", 1), Entry("basedamage", 1), null); Assert.That(SaveDataRules.Sanitize(d, Rules()), Is.EqualTo(3)); Assert.That(d.Upgrades, Is.Empty); }
        [Test] public void Sanitize_KeepsVersionAndIsIdempotent() { var d = Data(Entry("BaseDamage", 4)); d.Version = 99; SaveDataRules.Sanitize(d, Rules()); Assert.That(d.Version, Is.EqualTo(99)); Assert.That(SaveDataRules.Sanitize(d, Rules()), Is.Zero); }
    }
}

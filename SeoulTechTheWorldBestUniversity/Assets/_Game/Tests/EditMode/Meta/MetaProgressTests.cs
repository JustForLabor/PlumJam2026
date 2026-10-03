using System;
using System.Collections.Generic;
using Game.Core;
using NUnit.Framework;

namespace Game.Meta.Tests
{
    public sealed class MetaProgressTests
    {
        private static MetaRules Rules() => new MetaRules(new[] { new UpgradeRule(UpgradeId.BaseDamage, 2, new[] { 10, 20 }) });
        private static SaveData Save(int currency = 50, int level = 1) => new SaveData { Currency = currency, TutorialSeen = true, Upgrades = new List<UpgradeEntry> { new UpgradeEntry { Id = "BaseDamage", Level = level } } };
        [Test] public void Constructor_NullRules_ThrowsArgumentException() => Assert.Throws<ArgumentException>(() => new MetaProgress(null));
        [Test] public void Constructor_NullSave_StartsEmpty() { var p = new MetaProgress(Rules()); Assert.That(p.Currency, Is.Zero); Assert.That(p.GetLevel(UpgradeId.BaseDamage), Is.Zero); Assert.That(p.TutorialSeen, Is.False); Assert.That(p.IsDirty, Is.False); }
        [Test] public void Constructor_SaveWithLevelsAndCurrency_RestoresThem() { var p = new MetaProgress(Rules(), Save()); Assert.That(p.Currency, Is.EqualTo(50)); Assert.That(p.GetLevel(UpgradeId.BaseDamage), Is.EqualTo(1)); Assert.That(p.TutorialSeen, Is.True); }
        [Test] public void Constructor_SaveLevelAboveMax_ClampsToMax() { var original = Save(50, 9); var p = new MetaProgress(Rules(), original); Assert.That(p.GetLevel(UpgradeId.BaseDamage), Is.EqualTo(2)); Assert.That(original.Upgrades[0].Level, Is.EqualTo(9)); Assert.That(p.IsDirty, Is.True); }
        [Test] public void GetLevel_UnknownId_ReturnsZero() => Assert.That(new MetaProgress(Rules()).GetLevel((UpgradeId)99), Is.Zero);
        [Test] public void AddCurrency_Positive_IncreasesAndRaisesCurrencyChanged() { var p = new MetaProgress(Rules()); int calls = 0; p.CurrencyChanged += total => { calls++; Assert.That(total, Is.EqualTo(3)); }; p.AddCurrency(3); Assert.That(p.Currency, Is.EqualTo(3)); Assert.That(calls, Is.EqualTo(1)); }
        [Test] public void AddCurrency_Zero_RaisesNoEvent() { var p = new MetaProgress(Rules()); int calls = 0; p.CurrencyChanged += _ => calls++; p.AddCurrency(0); Assert.That(calls, Is.Zero); Assert.That(p.IsDirty, Is.False); }
        [Test] public void AddCurrency_Negative_ThrowsArgumentException() => Assert.Throws<ArgumentException>(() => new MetaProgress(Rules()).AddCurrency(-1));
        [Test] public void AddCurrency_NearIntMax_ClampsAtIntMax() { var p = new MetaProgress(Rules(), Save(int.MaxValue - 1, 0)); p.AddCurrency(100); Assert.That(p.Currency, Is.EqualTo(int.MaxValue)); }
        [Test] public void TryPurchase_EnoughCurrency_DeductsCostAndRaisesLevel() { var p = new MetaProgress(Rules(), Save(30, 0)); Assert.That(p.TryPurchase(UpgradeId.BaseDamage, out var f), Is.True); Assert.That(f, Is.EqualTo(PurchaseFailure.None)); Assert.That(p.Currency, Is.EqualTo(20)); Assert.That(p.GetLevel(UpgradeId.BaseDamage), Is.EqualTo(1)); }
        [Test] public void TryPurchase_Success_RaisesCurrencyChangedThenUpgradesChanged() { var p = new MetaProgress(Rules(), Save(30, 0)); string order = ""; p.CurrencyChanged += _ => { order += "currency,"; Assert.That(p.GetLevel(UpgradeId.BaseDamage), Is.EqualTo(1)); }; p.UpgradesChanged += () => order += "upgrades"; p.TryPurchase(UpgradeId.BaseDamage, out _); Assert.That(order, Is.EqualTo("currency,upgrades")); }
        [Test] public void TryPurchase_NotEnoughCurrency_ReturnsFalseAndKeepsState() { var p = new MetaProgress(Rules()); Assert.That(p.TryPurchase(UpgradeId.BaseDamage, out var f), Is.False); Assert.That(f, Is.EqualTo(PurchaseFailure.NotEnoughCurrency)); Assert.That(p.Currency, Is.Zero); Assert.That(p.GetLevel(UpgradeId.BaseDamage), Is.Zero); Assert.That(p.IsDirty, Is.False); }
        [Test] public void TryPurchase_AtMaxLevel_ReturnsFalseWithMaxLevelFailure() { var p = new MetaProgress(Rules(), Save(50, 2)); Assert.That(p.TryPurchase(UpgradeId.BaseDamage, out var f), Is.False); Assert.That(f, Is.EqualTo(PurchaseFailure.MaxLevel)); }
        [Test] public void TryPurchase_UnknownId_ReturnsFalseWithUnknownFailure() { var p = new MetaProgress(Rules()); Assert.That(p.TryPurchase(UpgradeId.MaxHp, out var f), Is.False); Assert.That(f, Is.EqualTo(PurchaseFailure.UnknownUpgrade)); }
        [Test] public void TryPurchase_Failure_RaisesNoEvents() { var p = new MetaProgress(Rules()); int calls = 0; p.CurrencyChanged += _ => calls++; p.UpgradesChanged += () => calls++; p.TryPurchase(UpgradeId.BaseDamage, out _); p.TryPurchase(UpgradeId.MaxHp, out _); Assert.That(calls, Is.Zero); }
        [Test] public void TryPurchase_ConsecutiveToMax_UsesEachLevelCost() { var p = new MetaProgress(Rules(), Save(35, 0)); p.TryPurchase(UpgradeId.BaseDamage, out _); Assert.That(p.TryGetNextCost(UpgradeId.BaseDamage, out int cost), Is.True); Assert.That(cost, Is.EqualTo(20)); p.TryPurchase(UpgradeId.BaseDamage, out _); Assert.That(p.Currency, Is.EqualTo(5)); Assert.That(p.IsMaxLevel(UpgradeId.BaseDamage), Is.True); Assert.That(p.TryGetNextCost(UpgradeId.BaseDamage, out _), Is.False); }
        [Test] public void MarkTutorialSeen_CalledTwice_StaysTrue() { var p = new MetaProgress(Rules()); p.MarkTutorialSeen(); p.MarkSaved(); p.MarkTutorialSeen(); Assert.That(p.TutorialSeen, Is.True); Assert.That(p.IsDirty, Is.False); }
        [Test] public void IsDirty_AfterChange_TrueUntilMarkSaved() { var p = new MetaProgress(Rules()); p.AddCurrency(1); Assert.That(p.IsDirty, Is.True); p.MarkSaved(); Assert.That(p.IsDirty, Is.False); }
        [Test] public void ToSaveData_ThenConstruct_RestoresSameState() { var p = new MetaProgress(Rules(), Save(42)); var save = p.ToSaveData(); var q = new MetaProgress(Rules(), save); save.Currency = 0; save.Upgrades[0].Level = 0; Assert.That(q.Currency, Is.EqualTo(42)); Assert.That(q.GetLevel(UpgradeId.BaseDamage), Is.EqualTo(1)); Assert.That(q.TutorialSeen, Is.True); }
        [Test] public void ResetAll_AfterProgress_RestoresDefaultsAndRaisesEvents() { var p = new MetaProgress(Rules(), Save()); string events = ""; p.CurrencyChanged += _ => events += "currency,"; p.UpgradesChanged += () => events += "upgrades"; p.ResetAll(); Assert.That(p.Currency, Is.Zero); Assert.That(p.GetLevel(UpgradeId.BaseDamage), Is.Zero); Assert.That(p.TutorialSeen, Is.False); Assert.That(p.IsDirty, Is.True); Assert.That(events, Is.EqualTo("currency,upgrades")); }
        [Test] public void PurchaseFailure_NumbersAreFixed() { Assert.That((int)PurchaseFailure.None, Is.EqualTo(0)); Assert.That((int)PurchaseFailure.UnknownUpgrade, Is.EqualTo(1)); Assert.That((int)PurchaseFailure.MaxLevel, Is.EqualTo(2)); Assert.That((int)PurchaseFailure.NotEnoughCurrency, Is.EqualTo(3)); }
        [Test] public void Constructor_UnsupportedVersion_IsRejected() { var save = Save(); save.Version = 99; Assert.Throws<ArgumentException>(() => new MetaProgress(Rules(), save)); }
    }
}

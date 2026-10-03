using System;
using Game.Core;
using Game.UI;
using NUnit.Framework;

namespace Game.Tests.UI
{
    public sealed class UiScreenRulesTests
    {
        [Test]public void Resolve_Boot_ReturnsNone()=>Assert.That(UiScreenRules.Resolve(GameState.Boot),Is.EqualTo(UiScreen.None));
        [Test]public void Resolve_Menu_ReturnsMenuOnly()=>Assert.That(UiScreenRules.Resolve(GameState.Menu),Is.EqualTo(UiScreen.Menu));
        [Test]public void Resolve_Playing_ReturnsHudOnly()=>Assert.That(UiScreenRules.Resolve(GameState.Playing),Is.EqualTo(UiScreen.Hud));
        [Test]public void Resolve_Paused_ReturnsHudAndPause()=>Assert.That(UiScreenRules.Resolve(GameState.Paused),Is.EqualTo(UiScreen.Hud|UiScreen.Pause));
        [Test]public void Resolve_GameOver_ReturnsResultOnly()=>Assert.That(UiScreenRules.Resolve(GameState.GameOver),Is.EqualTo(UiScreen.Result));
        [Test]public void Resolve_UndefinedState_ThrowsArgumentException()=>Assert.Throws<ArgumentOutOfRangeException>(()=>UiScreenRules.Resolve((GameState)999));
    }
}

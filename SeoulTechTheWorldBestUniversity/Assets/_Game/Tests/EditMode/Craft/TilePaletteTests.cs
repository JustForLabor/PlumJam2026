using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Game.Craft.Tests
{
    public sealed class TilePaletteTests
    {
        [Test] public void ReferenceValues_HaveDifferentColors()
        {
            var colors=new HashSet<int>();
            for(int level=0;level<=30;level++)Assert.That(colors.Add(TilePalette.RgbFor(1<<level)),Is.True,"level "+level);
        }
        [Test] public void FourIsRedAndEightUsesDarkText()
        { Assert.That(TilePalette.RgbFor(4),Is.EqualTo(0xF22E29));Assert.That(TilePalette.UseDarkText(TilePalette.RgbFor(8)),Is.True);Assert.That(TilePalette.UseDarkText(TilePalette.RgbFor(16)),Is.False); }
        [Test] public void UpgradedValues_StillHaveStableDistinctColors()
        { var colors=new HashSet<int>();foreach(int value in new[]{1,2,3,4,6,8,12,16,24,32,48,64})Assert.That(colors.Add(TilePalette.RgbFor(value)),Is.True);Assert.That(TilePalette.RgbFor(6),Is.EqualTo(TilePalette.RgbFor(6))); }
        [Test] public void EmptyAndNegativeValues_AreRejected()
        { Assert.Throws<ArgumentOutOfRangeException>(()=>TilePalette.RgbFor(0));Assert.Throws<ArgumentOutOfRangeException>(()=>TilePalette.RgbFor(-1)); }
    }
}

using System;
using System.Collections.Generic;

namespace Game.Meta
{
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 1;
        public int Version = CurrentVersion;
        public int Currency;
        public bool TutorialSeen;
        public List<UpgradeEntry> Upgrades = new List<UpgradeEntry>();
    }

    [Serializable]
    public sealed class UpgradeEntry
    {
        public string Id;
        public int Level;
    }
}

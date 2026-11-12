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
        // 10/29 세이브포인트. 예전 저장(필드 없음)은 0으로 읽혀 Sanitize가 1로 고친다(버전은 그대로 1).
        public int UnlockedStartWave = 1;
        public int SelectedStartWave = 1;
    }

    [Serializable]
    public sealed class UpgradeEntry
    {
        public string Id;
        public int Level;
    }
}

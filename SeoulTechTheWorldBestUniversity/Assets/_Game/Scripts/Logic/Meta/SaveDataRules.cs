using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Meta
{
    public static class SaveDataRules
    {
        public static SaveData CreateDefault() => new SaveData();
        public static bool IsSupportedVersion(int version) => version >= 1 && version <= SaveData.CurrentVersion;

        public static int Sanitize(SaveData data, MetaRules rules)
        {
            if (data == null || rules == null) throw new ArgumentException("저장 데이터와 메타 규칙이 필요합니다.");
            int fixes = 0;
            if (data.Currency < 0) { data.Currency = 0; fixes++; }
            if (data.Upgrades == null) { data.Upgrades = new List<UpgradeEntry>(); return fixes + 1; }
            var clean = new List<UpgradeEntry>();
            var byId = new Dictionary<UpgradeId, UpgradeEntry>();
            foreach (var entry in data.Upgrades)
            {
                // 숫자 문자열이나 다른 대소문자는 이름 기반 저장 계약에 맞지 않는다.
                if (entry == null || !Enum.TryParse(entry.Id, out UpgradeId id) ||
                    !Enum.IsDefined(typeof(UpgradeId), id) || entry.Id != id.ToString() || !rules.TryGetRule(id, out var rule))
                { fixes++; continue; }
                int level = Math.Min(rule.MaxLevel, Math.Max(0, entry.Level));
                if (level != entry.Level) fixes++;
                if (byId.TryGetValue(id, out var existing))
                { existing.Level = Math.Max(existing.Level, level); fixes++; continue; }
                var copy = new UpgradeEntry { Id = entry.Id, Level = level };
                byId.Add(id, copy);
                clean.Add(copy);
            }
            data.Upgrades = clean;
            return fixes;
        }
    }
}

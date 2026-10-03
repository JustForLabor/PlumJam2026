using System;
using UnityEngine;

namespace Game.Meta
{
    /// <summary>메타 JSON과 PlayerPrefs 입출력의 유일한 소유자. 깨진 원문은 .Corrupt 키에 보존한다.</summary>
    public static class SaveSystem
    {
        public const string Key = "PlumJam.Meta.Save";
        public static bool HasSave() => PlayerPrefs.HasKey(Key);

        public static bool TryLoad(out SaveData data)
        {
            data = SaveDataRules.CreateDefault();
            string raw = null;
            try
            {
                if (!HasSave()) return false;
                raw = PlayerPrefs.GetString(Key);
                // FromJson의 필드 초기값에 기대지 않는다. 버전 필드가 없으면 반드시 0으로 판정한다.
                var loaded = new SaveData { Version = 0 };
                if (string.IsNullOrWhiteSpace(raw) || !raw.TrimStart().StartsWith("{"))
                    throw new ArgumentException("저장 JSON 객체가 없습니다.");
                JsonUtility.FromJsonOverwrite(raw, loaded);
                if (!SaveDataRules.IsSupportedVersion(loaded.Version))
                    throw new ArgumentException("지원하지 않는 저장 버전입니다: " + loaded.Version);
                data = loaded;
                return true;
            }
            catch (Exception error)
            {
                Debug.LogWarning("[Meta] 저장 데이터를 읽을 수 없어 기본값을 사용합니다. " + error.Message);
                if (raw != null)
                {
                    try { PlayerPrefs.SetString(Key + ".Corrupt", raw); PlayerPrefs.Save(); }
                    catch (Exception backupError) { Debug.LogException(backupError); }
                }
                return false;
            }
        }

        public static bool TrySave(SaveData data)
        {
            if (data == null || !SaveDataRules.IsSupportedVersion(data.Version))
            { Debug.LogError("[Meta] 저장 데이터가 없거나 버전이 지원되지 않습니다. 저장 호출을 확인하세요."); return false; }
            try
            {
                PlayerPrefs.SetString(Key, JsonUtility.ToJson(data));
                PlayerPrefs.Save();
                return true;
            }
            catch (Exception error) { Debug.LogException(error); return false; }
        }

        public static void Delete()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.DeleteKey(Key + ".Corrupt");
            PlayerPrefs.Save();
        }
    }
}

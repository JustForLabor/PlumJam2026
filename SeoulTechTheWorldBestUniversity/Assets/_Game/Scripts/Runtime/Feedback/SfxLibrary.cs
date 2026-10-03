using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Feedback
{
    /// <summary>효과음 1종 설정. clips가 여러 개면 AudioManager가 직전과 다른 것을 랜덤으로 고른다.</summary>
    [Serializable]
    public sealed class SfxEntry
    {
        [SerializeField] private SfxId id;
        [SerializeField] private AudioClip[] clips;
        [Range(0f, 1f)] [SerializeField] private float volume = 1f;
        [Tooltip("피치 흔들림(±비율). Merge는 음계를 지키려고 0")]
        [Range(0f, 0.5f)] [SerializeField] private float pitchJitter = 0.05f;
        [Tooltip("동시 재생 수 상한. 0 = 무제한")]
        [Min(0)] [SerializeField] private int maxVoices = 4;
        [Tooltip("같은 소리 최소 간격(초). 0 = 제한 없음")]
        [Min(0f)] [SerializeField] private float minInterval = 0.03f;

        public SfxId Id => id;
        public IReadOnlyList<AudioClip> Clips => clips ?? Array.Empty<AudioClip>();
        public float Volume => volume;
        public float PitchJitter => pitchJitter;
        public int MaxVoices => maxVoices;
        public float MinInterval => minInterval;
    }

    /// <summary>배경음 1곡 설정(루프 재생).</summary>
    [Serializable]
    public sealed class BgmEntry
    {
        [SerializeField] private BgmId id;
        [SerializeField] private AudioClip clip;
        [Range(0f, 1f)] [SerializeField] private float volume = 1f;

        public BgmId Id => id;
        public AudioClip Clip => clip;
        public float Volume => volume;
    }

    /// <summary>
    /// SfxId → 클립·볼륨·피치 흔들림·동시 재생 제한. 없는 id나 빈 clips는 AudioManager가 무음 + 경고 1회로 처리한다(개발 중 일부만 채워도 동작).
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Feedback/SfxLibrary", fileName = "SfxLibrary")]
    public sealed class SfxLibrary : ScriptableObject
    {
        [SerializeField] private SfxEntry[] entries = Array.Empty<SfxEntry>();

        private SfxEntry[] _byId;

        /// <summary>id 항목을 찾는다. 없으면 false(clips가 비어 있어도 항목이 있으면 true).</summary>
        public bool TryGet(SfxId id, out SfxEntry entry)
        {
            if (_byId == null)
                BuildLookup(false);

            int index = (int)id;
            entry = index >= 0 && index < _byId.Length ? _byId[index] : null;
            return entry != null;
        }

        private void OnEnable() => BuildLookup(false);

#if UNITY_EDITOR
        // 인스펙터 입력 경계: 중복 id는 앞 항목만 쓰므로 바로 알린다.
        private void OnValidate() => BuildLookup(true);
#endif

        private void BuildLookup(bool warn)
        {
            int max = 0;
            foreach (SfxId value in Enum.GetValues(typeof(SfxId)))
                max = Math.Max(max, (int)value);

            _byId = new SfxEntry[max + 1];
            if (entries == null)
                return;

            foreach (SfxEntry entry in entries)
            {
                if (entry == null)
                    continue;
                int index = (int)entry.Id;
                if (index < 0 || index >= _byId.Length)
                {
                    if (warn)
                        Debug.LogWarning($"[Feedback] {name}: 알 수 없는 SfxId 값 {index}입니다.", this);
                    continue;
                }
                if (_byId[index] != null)
                {
                    if (warn)
                        Debug.LogWarning($"[Feedback] {name}: SfxId.{entry.Id}가 중복입니다. 앞 항목만 씁니다.", this);
                    continue;
                }
                _byId[index] = entry;
            }
        }
    }
}

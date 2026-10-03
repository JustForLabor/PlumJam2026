using System;
using UnityEngine;
using UnityEngine.Audio;

namespace Game.Feedback
{
    /// <summary>
    /// 사운드 재생 싱글톤(허용된 싱글톤 2개 중 하나). 게임 이벤트를 모르고, 호출받은 소리만 낸다(이벤트 → 소리 변환은 FeedbackDirector).
    /// SFX: 보이스 풀(AudioSource voiceCount개)에서 보이스마다 Play한다. PlayOneShot은 소스 피치를 공유해 호출별 피치를 줄 수 없어 쓰지 않는다.
    ///   SfxLibrary 항목 → SfxThrottle(최소 간격·동시 수) → 클립 선택(직전과 다르게) → 빈 보이스(없으면 가장 오래된 보이스를 끊음) → 피치·볼륨 → Play.
    /// BGM: 보이스 2개로 교차 페이드·루프. 제한 시계와 페이드는 unscaled 시간이라 일시정지 중에도 UI음·BGM이 이어진다.
    /// 볼륨: mixer가 있으면 노출 파라미터에 dB로, 없으면 AudioSource.volume에 곱한다(믹서 에셋 없이도 동작).
    /// 씬 한 장 구성이라 DontDestroyOnLoad는 쓰지 않는다. Instance는 SubsystemRegistration에서 null로 되돌린다(도메인 리로드 꺼짐).
    /// </summary>
    public sealed class AudioManager : MonoBehaviour
    {
        [SerializeField] private SfxLibrary sfxLibrary;
        [SerializeField] private BgmEntry[] bgms = Array.Empty<BgmEntry>();
        [Tooltip("동시에 낼 수 있는 효과음 수. 다 차면 가장 오래된 보이스를 끊는다")]
        [Min(1)] [SerializeField] private int voiceCount = 12;

        [Header("믹서 (선택, 비우면 volume 곱셈)")]
        [SerializeField] private AudioMixer mixer;
        [SerializeField] private AudioMixerGroup sfxGroup;
        [SerializeField] private AudioMixerGroup bgmGroup;
        [SerializeField] private string masterParam = "MasterVol";
        [SerializeField] private string sfxParam = "SfxVol";
        [SerializeField] private string bgmParam = "BgmVol";

        [Header("기본 볼륨")]
        [Range(0f, 1f)] [SerializeField] private float masterVolume = 1f;
        [Range(0f, 1f)] [SerializeField] private float sfxVolume = 1f;
        [Range(0f, 1f)] [SerializeField] private float bgmVolume = 0.7f;

        private AudioSource[] _voices;
        private float[] _voiceStartedAt;
        private readonly AudioSource[] _bgmSources = new AudioSource[2];
        private readonly float[] _bgmEntryVolume = new float[2];
        private readonly float[] _bgmWeight = new float[2];
        private readonly float[] _bgmWeightFrom = new float[2];
        private readonly float[] _bgmWeightTo = new float[2];
        private int _bgmActive;
        private float _fadeElapsed;
        private float _fadeDuration;

        private SfxThrottle _throttle;
        private System.Random _rng;
        private int[] _lastClipIndex;
        private bool[] _warnedSfx;
        private bool[] _warnedBgm;
        private bool _useMixer;
        private bool _muted;

        /// <summary>씬의 AudioManager. 개인 씬 등에서는 null일 수 있어 static 재생 메서드는 null-safe다.</summary>
        public static AudioManager Instance { get; private set; }

        /// <summary>지금 재생 중(페이드 인 포함)인 배경음. 없으면 None.</summary>
        public BgmId CurrentBgm { get; private set; }

        public float MasterVolume
        {
            get => masterVolume;
            set { masterVolume = Clamp01Checked(value, nameof(MasterVolume)); ApplyVolumes(); }
        }

        public float SfxVolume
        {
            get => sfxVolume;
            set { sfxVolume = Clamp01Checked(value, nameof(SfxVolume)); ApplyVolumes(); }
        }

        public float BgmVolume
        {
            get => bgmVolume;
            set { bgmVolume = Clamp01Checked(value, nameof(BgmVolume)); ApplyVolumes(); }
        }

        /// <summary>전체 음소거(SFX·BGM 모두). Director의 sfxEnabled와 별개.</summary>
        public bool Muted
        {
            get => _muted;
            set
            {
                _muted = value;
                if (_voices == null)
                    return;
                foreach (AudioSource voice in _voices)
                    voice.mute = value;
                foreach (AudioSource source in _bgmSources)
                    source.mute = value;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        /// <summary>
        /// 효과음 재생. Instance가 없거나, id가 None·없는 항목·빈 clips이거나, 제한(최소 간격·동시 수)에 걸리면 false.
        /// pitch는 항목 피치(1 ± pitchJitter)에 곱하는 배율.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">volumeScale이 음수·NaN·무한대, pitch가 0 이하·NaN·무한대</exception>
        public static bool PlaySfx(SfxId id, float volumeScale = 1f, float pitch = 1f)
        {
            if (!(volumeScale >= 0f) || float.IsInfinity(volumeScale))
                throw new ArgumentOutOfRangeException(nameof(volumeScale), volumeScale, "volumeScale은 0 이상의 유한한 값이어야 합니다.");
            if (!(pitch > 0f) || float.IsInfinity(pitch))
                throw new ArgumentOutOfRangeException(nameof(pitch), pitch, "pitch는 0보다 큰 유한한 값이어야 합니다.");

            AudioManager manager = Instance;
            return manager != null && manager.isActiveAndEnabled && manager.PlaySfxInternal(id, volumeScale, pitch);
        }

        /// <summary>배경음 교차 페이드 재생(루프). 같은 곡이면 무시, None이면 페이드아웃 정지. Instance가 없으면 아무것도 하지 않는다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">fadeSeconds가 음수·NaN·무한대</exception>
        public static void PlayBgm(BgmId id, float fadeSeconds = 0.5f)
        {
            CheckFade(fadeSeconds);
            AudioManager manager = Instance;
            if (manager != null && manager.isActiveAndEnabled)
                manager.PlayBgmInternal(id, fadeSeconds);
        }

        /// <summary>배경음 페이드아웃 정지. Instance가 없으면 아무것도 하지 않는다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">fadeSeconds가 음수·NaN·무한대</exception>
        public static void StopBgm(float fadeSeconds = 0.5f)
        {
            CheckFade(fadeSeconds);
            AudioManager manager = Instance;
            if (manager != null && manager.isActiveAndEnabled)
                manager.StartBgmFade(-1, fadeSeconds);
        }

        /// <summary>재생 중인 효과음을 모두 멈추고 제한 기록을 지운다.</summary>
        public void StopAllSfx()
        {
            if (_voices == null)
                return;
            foreach (AudioSource voice in _voices)
                voice.Stop();
            _throttle.Reset();
        }

        // ── 초기화 ────────────────────────────────────────────

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogError("[Feedback] AudioManager가 둘 이상입니다. 나중에 생긴 것을 끕니다.", this);
                enabled = false;
                return;
            }
            if (sfxLibrary == null)
            {
                Debug.LogError("[Feedback] AudioManager: sfxLibrary가 비어 있습니다.", this);
                enabled = false;
                return;
            }

            Instance = this;

            int idCount = 0;
            foreach (SfxId value in Enum.GetValues(typeof(SfxId)))
                idCount = Math.Max(idCount, (int)value + 1);
            _throttle = new SfxThrottle(idCount);
            _lastClipIndex = new int[idCount];
            _warnedSfx = new bool[idCount];
            int bgmCount = 0;
            foreach (BgmId value in Enum.GetValues(typeof(BgmId)))
                bgmCount = Math.Max(bgmCount, (int)value + 1);
            _warnedBgm = new bool[bgmCount];
            _rng = new System.Random();

            _voices = new AudioSource[voiceCount];
            _voiceStartedAt = new float[voiceCount];
            for (int i = 0; i < voiceCount; i++)
                _voices[i] = CreateSource($"Sfx {i}", sfxGroup, false);
            for (int i = 0; i < _bgmSources.Length; i++)
                _bgmSources[i] = CreateSource($"Bgm {i}", bgmGroup, true);

            _useMixer = mixer != null && CheckMixerParams();
            Muted = _muted;
            ApplyVolumes();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        private AudioSource CreateSource(string sourceName, AudioMixerGroup group, bool loop)
        {
            var go = new GameObject(sourceName);
            go.transform.SetParent(transform, false);
            AudioSource source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            source.outputAudioMixerGroup = group;
            return source;
        }

        // 믹서를 넣었는데 노출 파라미터가 없으면 볼륨이 조용히 안 먹으므로 알리고 volume 곱셈으로 대체한다.
        private bool CheckMixerParams()
        {
            bool ok = true;
            foreach (string param in new[] { masterParam, sfxParam, bgmParam })
            {
                if (!mixer.GetFloat(param, out _))
                {
                    Debug.LogError($"[Feedback] AudioManager: mixer({mixer.name})에 노출 파라미터 '{param}'가 없습니다. 믹서 없이 volume 곱셈으로 재생합니다.", this);
                    ok = false;
                }
            }
            return ok;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _throttle.Tick(dt);
            StepBgmFade(dt);
        }

        // ── SFX ───────────────────────────────────────────────

        private bool PlaySfxInternal(SfxId id, float volumeScale, float pitch)
        {
            if (id == SfxId.None)
                return false;

            if (!sfxLibrary.TryGet(id, out SfxEntry entry) || entry.Clips.Count == 0)
            {
                WarnOnce(_warnedSfx, (int)id, $"[Feedback] {sfxLibrary.name}에 SfxId.{id} 클립이 없어 무음으로 둡니다.");
                return false;
            }

            int clipIndex = PickClip(id, entry.Clips.Count);
            AudioClip clip = entry.Clips[clipIndex];
            if (clip == null)
            {
                WarnOnce(_warnedSfx, (int)id, $"[Feedback] {sfxLibrary.name}의 SfxId.{id} clips[{clipIndex}]가 비어 있어 무음으로 둡니다.");
                return false;
            }

            float jitter = entry.PitchJitter * (float)(_rng.NextDouble() * 2.0 - 1.0);
            float finalPitch = pitch * (1f + jitter);
            if (!_throttle.TryAcquire((int)id, clip.length / finalPitch, entry.MinInterval, entry.MaxVoices))
                return false;

            _lastClipIndex[(int)id] = clipIndex;
            int voiceIndex = PickVoice();
            AudioSource voice = _voices[voiceIndex];
            voice.Stop();
            voice.clip = clip;
            voice.pitch = finalPitch;
            voice.volume = entry.Volume * volumeScale * (_useMixer ? 1f : masterVolume * sfxVolume);
            voice.Play();
            _voiceStartedAt[voiceIndex] = Time.unscaledTime;
            return true;
        }

        private int PickClip(SfxId id, int count)
        {
            if (count == 1)
                return 0;
            // 직전과 다른 것: 직전 칸을 빼고 고른다.
            int last = _lastClipIndex[(int)id];
            int pick = _rng.Next(count - 1);
            return pick >= last ? pick + 1 : pick;
        }

        private int PickVoice()
        {
            int oldest = 0;
            for (int i = 0; i < _voices.Length; i++)
            {
                if (!_voices[i].isPlaying)
                    return i;
                if (_voiceStartedAt[i] < _voiceStartedAt[oldest])
                    oldest = i;
            }
            return oldest;
        }

        // ── BGM ───────────────────────────────────────────────

        private void PlayBgmInternal(BgmId id, float fadeSeconds)
        {
            if (id == BgmId.None)
            {
                StartBgmFade(-1, fadeSeconds);
                return;
            }
            if (id == CurrentBgm)
                return;

            BgmEntry entry = FindBgm(id);
            if (entry == null || entry.Clip == null)
            {
                WarnOnce(_warnedBgm, (int)id, $"[Feedback] AudioManager: BgmId.{id} 클립이 없어 재생하지 않습니다.");
                return;
            }

            int next = 1 - _bgmActive;
            AudioSource source = _bgmSources[next];
            source.Stop();
            source.clip = entry.Clip;
            source.time = 0f;
            _bgmEntryVolume[next] = entry.Volume;
            _bgmWeight[next] = 0f;
            source.volume = 0f;
            source.Play();
            CurrentBgm = id;
            StartBgmFade(next, fadeSeconds);
        }

        private BgmEntry FindBgm(BgmId id)
        {
            if (bgms == null)
                return null;
            foreach (BgmEntry entry in bgms)
            {
                if (entry != null && entry.Id == id)
                    return entry;
            }
            return null;
        }

        /// <summary>target 보이스를 1로, 나머지를 0으로 페이드. target −1 = 모두 페이드아웃(정지).</summary>
        private void StartBgmFade(int target, float fadeSeconds)
        {
            if (target < 0)
                CurrentBgm = BgmId.None;
            else
                _bgmActive = target;

            for (int i = 0; i < _bgmSources.Length; i++)
            {
                _bgmWeightFrom[i] = _bgmWeight[i];
                _bgmWeightTo[i] = i == target ? 1f : 0f;
            }
            _fadeElapsed = 0f;
            _fadeDuration = fadeSeconds;
            StepBgmFade(0f);
        }

        private void StepBgmFade(float dt)
        {
            _fadeElapsed += dt;
            float t = _fadeDuration <= 0f ? 1f : Mathf.Clamp01(_fadeElapsed / _fadeDuration);
            for (int i = 0; i < _bgmSources.Length; i++)
            {
                _bgmWeight[i] = Mathf.Lerp(_bgmWeightFrom[i], _bgmWeightTo[i], t);
                AudioSource source = _bgmSources[i];
                if (_bgmWeight[i] <= 0f && _bgmWeightTo[i] <= 0f)
                {
                    if (source.isPlaying)
                        source.Stop();
                    continue;
                }
                source.volume = _bgmEntryVolume[i] * _bgmWeight[i] * (_useMixer ? 1f : masterVolume * bgmVolume);
            }
        }

        // ── 볼륨 ─────────────────────────────────────────────

        private void ApplyVolumes()
        {
            if (_voices == null)
                return;
            if (_useMixer)
            {
                mixer.SetFloat(masterParam, AudioMath.LinearToDecibel(masterVolume));
                mixer.SetFloat(sfxParam, AudioMath.LinearToDecibel(sfxVolume));
                mixer.SetFloat(bgmParam, AudioMath.LinearToDecibel(bgmVolume));
            }
            // 믹서가 없으면 BGM은 다음 Update에서, 효과음은 다음 재생부터 새 볼륨을 쓴다.
            StepBgmFade(0f);
        }

        private static float Clamp01Checked(float value, string paramName)
        {
            if (float.IsNaN(value))
                throw new ArgumentOutOfRangeException(paramName, value, "볼륨은 NaN일 수 없습니다.");
            return Mathf.Clamp01(value);
        }

        private static void CheckFade(float fadeSeconds)
        {
            if (!(fadeSeconds >= 0f) || float.IsInfinity(fadeSeconds))
                throw new ArgumentOutOfRangeException(nameof(fadeSeconds), fadeSeconds, "fadeSeconds는 0 이상의 유한한 값이어야 합니다.");
        }

        private void WarnOnce(bool[] warned, int index, string message)
        {
            if (index < 0 || index >= warned.Length || warned[index])
                return;
            warned[index] = true;
            Debug.LogWarning(message, this);
        }
    }
}

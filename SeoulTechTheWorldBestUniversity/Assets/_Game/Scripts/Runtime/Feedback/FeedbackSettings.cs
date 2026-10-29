using System.Collections.Generic;
using UnityEngine;

namespace Game.Feedback
{
    /// <summary>
    /// 연출 켜기/끄기·세기 설정 SO. FeedbackDirector가 Instantiate한 복사본을 쓰므로 플레이 중 토글은 복사본(Director.Settings)에 한다.
    /// 소리 채널(T22)·머지음 음계(T23)·카메라 셰이크·그리드 흔들림·히트스톱·데미지 숫자·Bloom·배경 스크롤(T25) 값을 둔다.
    /// 잘못된 값(음수·NaN·무한대 등)은 Director가 Awake에서 검사해 LogError 후 꺼진다(인스펙터는 [Min]·[Range]로 먼저 막는다).
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Feedback/FeedbackSettings", fileName = "FeedbackSettings")]
    public sealed class FeedbackSettings : ScriptableObject
    {
        [Header("켜기/끄기")]
        [Tooltip("Director가 내는 소리만. 전체 음소거는 AudioManager.Muted")]
        [SerializeField] private bool sfxEnabled = true;
        [Tooltip("끄면 trauma를 더하지 않는다(라운드 시작·일시정지·메뉴의 Clear는 그대로)")]
        [SerializeField] private bool cameraShakeEnabled = true;
        [Tooltip("끄면 불발 그리드 흔들림을 재생하지 않는다(라운드 시작·메뉴의 Cancel은 그대로)")]
        [SerializeField] private bool gridWiggleEnabled = true;
        [Tooltip("끄면 데미지 숫자를 내지 않는다(이미 떠 있는 숫자는 끝까지, 라운드 시작·메뉴의 ReleaseAll은 그대로)")]
        [SerializeField] private bool damagePopupEnabled = true;
        [Tooltip("끄면 GameManager에 히트스톱을 요청하지 않는다")]
        [SerializeField] private bool hitStopEnabled = true;
        [Tooltip("Director가 PostFx(Global Volume, Bloom) 오브젝트를 SetActive한다. 전체 화면 패스라 중저사양 프레임이 부족하면 끈다(실기기 확인 후 결정)")]
        [SerializeField] private bool bloomEnabled = true;
        [Tooltip("끄면 배경 스크롤이 그 자리에서 멈춘다")]
        [SerializeField] private bool backgroundScrollEnabled = true;

        [Header("세기 배율")]
        [Tooltip("셰이크 최대 이동에 곱한다(trauma가 아니라 오프셋에). 0 = 끔과 같음, 2 이하 권장")]
        [Min(0f)] [SerializeField] private float shakeIntensity = 1f;
        [Tooltip("히트스톱 초에 곱한다. 0 = 끔과 같음, 2 이하 권장. 결과는 GameManager 상한(0.3초)에서 잘린다")]
        [Min(0f)] [SerializeField] private float hitStopScale = 1f;
        [Tooltip("데미지 숫자 크기에 곱한다(처치 타격 배율과 함께). 0 = 끔과 같음, 2 이하 권장")]
        [Min(0f)] [SerializeField] private float popupScale = 1f;

        [Header("머지음")]
        [Tooltip("음계(반음). 도수 0부터 차례로 쓰고, 길이를 넘으면 12반음씩 옥타브를 올린다. 기본 메이저 펜타토닉. 비우면 Director가 꺼진다")]
        [SerializeField] private int[] mergeScale = { 0, 2, 4, 7, 9 };
        [Tooltip("도수 0(레벨 2·콤보 1 이하)의 반음. Merge 클립 기준 음에서 이만큼 옮긴다")]
        [SerializeField] private float mergeBaseSemitone = -7f;
        [Tooltip("콤보 1당 도수 +1을 몇 도수까지 올릴지. 콤보 1 + 이 값부터 같은 음")]
        [Min(0)] [SerializeField] private int comboMaxSteps = 4;
        [Tooltip("머지음 피치 하한(배율). maxPitch 이하로")]
        [Min(0.01f)] [SerializeField] private float minPitch = 0.5f;
        [Tooltip("머지음 피치 상한(배율). AudioSource.pitch 상한 3 이하로")]
        [Min(0.01f)] [SerializeField] private float maxPitch = 2.5f;
        [Tooltip("같은 프레임 병합을 차례로 낼 간격(초, unscaled). 0 = 동시에")]
        [Min(0f)] [SerializeField] private float mergeStagger = 0.05f;
        [Tooltip("이 레벨 이상 병합은 MergeBig을 겹쳐 낸다")]
        [Min(2)] [SerializeField] private int bigMergeLevel = 6;

        [Header("발사음")]
        [Tooltip("레벨 1 위로 1당 피치 변화. 음수 = 높은 레벨 탄일수록 낮고 묵직하게")]
        [SerializeField] private float firePitchPerLevel = -0.03f;
        [Tooltip("발사음 피치 하한(레벨 상한이 없어 계속 내려가지 않게)")]
        [Min(0.1f)] [SerializeField] private float fireMinPitch = 0.5f;

        [Header("카메라 셰이크")]
        [Tooltip("trauma 1일 때 최대 이동(월드 유닛). Layout 배경 여유 5%(0.45유닛)보다 작게")]
        [Min(0f)] [SerializeField] private float shakeMaxOffset = 0.3f;
        [Tooltip("노이즈 진행 속도(1/초). 클수록 잘게 떨린다")]
        [Min(0f)] [SerializeField] private float shakeFrequency = 25f;
        [Tooltip("초당 trauma 감소량(선형). 1.6이면 trauma 1이 0.625초 만에 멈춘다")]
        [Min(0f)] [SerializeField] private float traumaDecayPerSec = 1.6f;
        [Tooltip("일반 처치. 연타라 작게(진폭은 trauma²)")]
        [Range(0f, 1f)] [SerializeField] private float killTrauma = 0.12f;
        [Tooltip("보스 처치")]
        [Range(0f, 1f)] [SerializeField] private float bossKillTrauma = 0.7f;
        [Tooltip("적의 방어선 도달(피해량과 무관하게 고정)")]
        [Range(0f, 1f)] [SerializeField] private float lineHitTrauma = 0.45f;
        [Tooltip("보스 웨이브 시작")]
        [Range(0f, 1f)] [SerializeField] private float bossWarningTrauma = 0.3f;
        [Tooltip("bigMergeLevel 이상 병합. MergeBig 소리와 같은 순간에 더한다")]
        [Range(0f, 1f)] [SerializeField] private float bigMergeTrauma = 0.08f;
        [Tooltip("적 피격 셰이크: 피해 2배마다 더하는 trauma(10/29 피드백). trauma = min(상한, 이 값 × log2(피해 + 1)). 0 = 끔")]
        [Range(0f, 0.2f)] [SerializeField] private float hitTraumaPerDoubling = 0.03f;
        [Tooltip("적 피격 셰이크 한 번의 trauma 상한")]
        [Range(0f, 1f)] [SerializeField] private float hitTraumaMax = 0.4f;

        [Header("큰 한 발 (10/29 피드백: 이 레벨 이상 블록 발사)")]
        [Tooltip("이 블록 레벨 이상을 쏘면 큰 한 발 연출(셰이크·히트스톱·화면 플래시). 레벨 6 = 기본 데미지 × 32")]
        [Min(1)] [SerializeField] private int bigShotLevel = 6;
        [Tooltip("큰 한 발 셰이크(진폭은 trauma²: 0.7 → 최대 이동의 약 0.5배). 0.35는 최대 약 7px라 안 보여 0.7로(10/29)")]
        [Range(0f, 1f)] [SerializeField] private float bigShotTrauma = 0.7f;
        [Tooltip("큰 한 발 히트스톱(초, 0 = 끔). 보스 처치와 같은 0.12초(0.06초는 4프레임이라 플래시에 가려짐, 10/29)")]
        [Min(0f)] [SerializeField] private float bigShotHitStop = 0.12f;
        [Tooltip("큰 한 발 반동(월드 유닛, 0 = 끔): 화면이 아래로 확 밀렸다가 돌아온다. 셰이크 최대 이동(0.3)과 더해 배경 여유 0.45를 넘지 않게. 0.25 ≈ 30px(1080 너비)")]
        [Range(0f, 0.4f)] [SerializeField] private float bigShotKick = 0.25f;
        [Tooltip("큰 한 발 반동이 돌아오는 시간(초, unscaled)")]
        [Min(0.01f)] [SerializeField] private float bigShotKickSeconds = 0.15f;
        [Header("보스 클리어 (10/29 피드백: 보스 처치로 웨이브가 끝날 때)")]
        [Tooltip("보스 클리어 셰이크(1 = 최대)")]
        [Range(0f, 1f)] [SerializeField] private float bossClearTrauma = 1f;
        [Tooltip("보스 클리어 반동(월드 유닛, 0 = 끔): 화면이 위로 확 밀렸다가 돌아온다. 셰이크와 더해 배경 여유 0.45 근처까지")]
        [Range(0f, 0.4f)] [SerializeField] private float bossClearKick = 0.3f;
        [Tooltip("보스 클리어 반동이 돌아오는 시간(초, unscaled)")]
        [Min(0.01f)] [SerializeField] private float bossClearKickSeconds = 0.3f;
        [Tooltip("보스 클리어 히트스톱(초, 0 = 끔). GameManager 상한 0.3초")]
        [Min(0f)] [SerializeField] private float bossClearHitStop = 0.25f;
        [Tooltip("보스 클리어 화면 플래시 최대 불투명도(0~1, 0 = 끔). ScreenFlash가 읽음")]
        [Range(0f, 1f)] [SerializeField] private float bossClearFlashAlpha = 0.5f;
        [Tooltip("보스 클리어 화면 플래시가 사라지는 시간(초, unscaled)")]
        [Min(0.01f)] [SerializeField] private float bossClearFlashSeconds = 0.35f;

        [Header("큰 한 발 화면 플래시")]
        [Tooltip("큰 한 발 화면 플래시 최대 불투명도(0~1, 0 = 끔). ScreenFlash가 읽음")]
        [Range(0f, 1f)] [SerializeField] private float bigShotFlashAlpha = 0.35f;
        [Tooltip("큰 한 발 화면 플래시가 사라지는 시간(초, unscaled)")]
        [Min(0.01f)] [SerializeField] private float bigShotFlashSeconds = 0.18f;

        [Header("그리드 흔들림 (불발)")]
        [Tooltip("최대 좌우 이동(월드 유닛)")]
        [Min(0f)] [SerializeField] private float wiggleAmplitude = 0.12f;
        [Tooltip("흔들림 시간(초)")]
        [Min(0.01f)] [SerializeField] private float wiggleDuration = 0.25f;
        [Tooltip("왕복 횟수")]
        [Min(1)] [SerializeField] private int wiggleCycles = 3;

        [Header("히트스톱 (초, 0 = 끔)")]
        [Tooltip("일반 처치. 연타로 끊겨 보여 기본 끔")]
        [Min(0f)] [SerializeField] private float killHitStop = 0f;
        [Tooltip("보스 처치")]
        [Min(0f)] [SerializeField] private float bossKillHitStop = 0.12f;
        [Tooltip("적의 방어선 도달")]
        [Min(0f)] [SerializeField] private float lineHitStop = 0.05f;

        [Header("데미지 숫자 (색·크기는 아트 확정 후 교체)")]
        [Tooltip("떠 있는 시간(초, scaled라 일시정지·히트스톱 때 같이 멈춤)")]
        [Min(0.01f)] [SerializeField] private float popupLifetime = 0.6f;
        [Tooltip("수명 동안 올라가는 거리(월드 유닛, ease-out)")]
        [Min(0f)] [SerializeField] private float popupRise = 0.8f;
        [Tooltip("EnemyHit 위치(적 피벗 = 몸 중심)에서 시작 위치까지(월드 유닛). 적 HP 숫자(피벗 위 0.6)와 겹치지 않게 그 위에서 시작")]
        [SerializeField] private Vector2 popupOffset = new Vector2(0f, 1f);
        [Tooltip("시작 x를 −이 값 ~ +이 값에서 무작위로 흩뜨린다(같은 자리 연타의 숫자가 겹치지 않게)")]
        [Min(0f)] [SerializeField] private float popupJitterX = 0.25f;
        [Tooltip("일반 타격 숫자 색")]
        [SerializeField] private Color popupColor = Color.white;
        [Tooltip("처치 타격(남은 HP 0) 숫자 색")]
        [SerializeField] private Color popupKillColor = new Color(1f, 0.85f, 0.2f, 1f);
        [Tooltip("처치 타격 숫자 크기 배율")]
        [Min(0.01f)] [SerializeField] private float popupKillScale = 1.3f;

        [Header("치명타 (CriticalHit: 발사 때 포대 대기 위치)")]
        [Tooltip("치명타 숫자 앞에 붙는 글자")]
        [SerializeField] private string critPopupPrefix = "CRIT ";
        [Tooltip("치명타 숫자 색")]
        [SerializeField] private Color critPopupColor = new Color(1f, 0.35f, 0.2f, 1f);
        [Tooltip("치명타 숫자 크기 배율(× popupScale)")]
        [Min(0.01f)] [SerializeField] private float critPopupScale = 1.6f;
        [Tooltip("포대 대기 위치에서 숫자 시작 위치까지(월드 유닛). 흩뜨림 없음")]
        [SerializeField] private Vector2 critPopupOffset = new Vector2(0f, 0.8f);
        [Tooltip("치명타 셰이크(진폭은 trauma²)")]
        [Range(0f, 1f)] [SerializeField] private float critTrauma = 0.2f;
        [Tooltip("치명타 효과음(Hit)을 높여 날카롭게: 피치")]
        [Min(0.01f)] [SerializeField] private float critSfxPitch = 1.6f;
        [Tooltip("치명타 효과음 음량 배율")]
        [Min(0f)] [SerializeField] private float critSfxVolume = 1f;

        [Header("배경 스크롤")]
        [Tooltip("아래로 흐르는 속도(월드 유닛/초, scaled). 0 = 정지. 웨이브와 무관하게 고정(10/4: 화면 보고 결정)")]
        [Min(0f)] [SerializeField] private float scrollSpeed = 0.6f;

        public bool SfxEnabled
        {
            get => sfxEnabled;
            set => sfxEnabled = value;
        }

        public bool CameraShakeEnabled
        {
            get => cameraShakeEnabled;
            set => cameraShakeEnabled = value;
        }

        public bool GridWiggleEnabled
        {
            get => gridWiggleEnabled;
            set => gridWiggleEnabled = value;
        }

        public bool DamagePopupEnabled
        {
            get => damagePopupEnabled;
            set => damagePopupEnabled = value;
        }

        public bool HitStopEnabled
        {
            get => hitStopEnabled;
            set => hitStopEnabled = value;
        }

        /// <summary>바꾸면 Director가 다음 LateUpdate에서 PostFx 오브젝트에 반영한다.</summary>
        public bool BloomEnabled
        {
            get => bloomEnabled;
            set => bloomEnabled = value;
        }

        public bool BackgroundScrollEnabled
        {
            get => backgroundScrollEnabled;
            set => backgroundScrollEnabled = value;
        }

        public float ShakeIntensity => shakeIntensity;
        public float HitStopScale => hitStopScale;
        public float PopupScale => popupScale;

        public IReadOnlyList<int> MergeScale => mergeScale;
        public float MergeBaseSemitone => mergeBaseSemitone;
        public int ComboMaxSteps => comboMaxSteps;
        public float MinPitch => minPitch;
        public float MaxPitch => maxPitch;
        public float MergeStagger => mergeStagger;
        public int BigMergeLevel => bigMergeLevel;

        public float FirePitchPerLevel => firePitchPerLevel;
        public float FireMinPitch => fireMinPitch;

        public float ShakeMaxOffset => shakeMaxOffset;
        public float ShakeFrequency => shakeFrequency;
        public float TraumaDecayPerSec => traumaDecayPerSec;
        public float KillTrauma => killTrauma;
        public float BossKillTrauma => bossKillTrauma;
        public float LineHitTrauma => lineHitTrauma;
        public float BossWarningTrauma => bossWarningTrauma;
        public float BigMergeTrauma => bigMergeTrauma;
        public float HitTraumaPerDoubling => hitTraumaPerDoubling;
        public float HitTraumaMax => hitTraumaMax;

        public int BigShotLevel => bigShotLevel;
        public float BigShotTrauma => bigShotTrauma;
        public float BigShotHitStop => bigShotHitStop;
        public float BossClearTrauma => bossClearTrauma;
        public float BossClearKick => bossClearKick;
        public float BossClearKickSeconds => bossClearKickSeconds;
        public float BossClearHitStop => bossClearHitStop;
        public float BossClearFlashAlpha => bossClearFlashAlpha;
        public float BossClearFlashSeconds => bossClearFlashSeconds;
        public float BigShotKick => bigShotKick;
        public float BigShotKickSeconds => bigShotKickSeconds;
        public float BigShotFlashAlpha => bigShotFlashAlpha;
        public float BigShotFlashSeconds => bigShotFlashSeconds;

        public float WiggleAmplitude => wiggleAmplitude;
        public float WiggleDuration => wiggleDuration;
        public int WiggleCycles => wiggleCycles;

        public float KillHitStop => killHitStop;
        public float BossKillHitStop => bossKillHitStop;
        public float LineHitStop => lineHitStop;

        public float PopupLifetime => popupLifetime;
        public float PopupRise => popupRise;
        public Vector2 PopupOffset => popupOffset;
        public float PopupJitterX => popupJitterX;
        public Color PopupColor => popupColor;
        public Color PopupKillColor => popupKillColor;
        public float PopupKillScale => popupKillScale;

        public string CritPopupPrefix => critPopupPrefix;
        public Color CritPopupColor => critPopupColor;
        public float CritPopupScale => critPopupScale;
        public Vector2 CritPopupOffset => critPopupOffset;
        public float CritTrauma => critTrauma;
        public float CritSfxPitch => critSfxPitch;
        public float CritSfxVolume => critSfxVolume;

        public float ScrollSpeed => scrollSpeed;
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace Game.Feedback
{
    /// <summary>
    /// 연출 켜기/끄기·세기 설정 SO. FeedbackDirector가 Instantiate한 복사본을 쓰므로 플레이 중 토글은 복사본(Director.Settings)에 한다.
    /// 소리 채널(T22)·머지음 음계(T23)·카메라 셰이크·그리드 흔들림·히트스톱(T25) 값을 둔다. 팝업·배경 값은 해당 작업에서 추가한다.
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
        [Tooltip("끄면 GameManager에 히트스톱을 요청하지 않는다")]
        [SerializeField] private bool hitStopEnabled = true;

        [Header("세기 배율")]
        [Tooltip("셰이크 최대 이동에 곱한다(trauma가 아니라 오프셋에). 0 = 끔과 같음, 2 이하 권장")]
        [Min(0f)] [SerializeField] private float shakeIntensity = 1f;
        [Tooltip("히트스톱 초에 곱한다. 0 = 끔과 같음, 2 이하 권장. 결과는 GameManager 상한(0.3초)에서 잘린다")]
        [Min(0f)] [SerializeField] private float hitStopScale = 1f;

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

        public bool HitStopEnabled
        {
            get => hitStopEnabled;
            set => hitStopEnabled = value;
        }

        public float ShakeIntensity => shakeIntensity;
        public float HitStopScale => hitStopScale;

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

        public float WiggleAmplitude => wiggleAmplitude;
        public float WiggleDuration => wiggleDuration;
        public int WiggleCycles => wiggleCycles;

        public float KillHitStop => killHitStop;
        public float BossKillHitStop => bossKillHitStop;
        public float LineHitStop => lineHitStop;
    }
}

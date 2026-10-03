using System.Collections.Generic;
using UnityEngine;

namespace Game.Feedback
{
    /// <summary>
    /// 연출 켜기/끄기·세기 설정 SO. FeedbackDirector가 Instantiate한 복사본을 쓰므로 플레이 중 토글은 복사본(Director.Settings)에 한다.
    /// 소리 채널(T22)·머지음 음계(T23) 값을 둔다. 셰이크·팝업·히트스톱(T25) 값은 해당 Task에서 추가한다.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Feedback/FeedbackSettings", fileName = "FeedbackSettings")]
    public sealed class FeedbackSettings : ScriptableObject
    {
        [Header("켜기/끄기")]
        [Tooltip("Director가 내는 소리만. 전체 음소거는 AudioManager.Muted")]
        [SerializeField] private bool sfxEnabled = true;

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

        public bool SfxEnabled
        {
            get => sfxEnabled;
            set => sfxEnabled = value;
        }

        public IReadOnlyList<int> MergeScale => mergeScale;
        public float MergeBaseSemitone => mergeBaseSemitone;
        public int ComboMaxSteps => comboMaxSteps;
        public float MinPitch => minPitch;
        public float MaxPitch => maxPitch;
        public float MergeStagger => mergeStagger;
        public int BigMergeLevel => bigMergeLevel;

        public float FirePitchPerLevel => firePitchPerLevel;
        public float FireMinPitch => fireMinPitch;
    }
}

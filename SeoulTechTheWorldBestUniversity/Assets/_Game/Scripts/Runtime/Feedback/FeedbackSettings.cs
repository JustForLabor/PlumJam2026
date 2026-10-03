using UnityEngine;

namespace Game.Feedback
{
    /// <summary>
    /// 연출 켜기/끄기·세기 설정 SO. FeedbackDirector가 Instantiate한 복사본을 쓰므로 플레이 중 토글은 복사본(Director.Settings)에 한다.
    /// T22는 소리 채널 값만 둔다. 머지 음계(T23)·셰이크·팝업·히트스톱(T25) 값은 해당 Task에서 추가한다.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Feedback/FeedbackSettings", fileName = "FeedbackSettings")]
    public sealed class FeedbackSettings : ScriptableObject
    {
        [Header("켜기/끄기")]
        [Tooltip("Director가 내는 소리만. 전체 음소거는 AudioManager.Muted")]
        [SerializeField] private bool sfxEnabled = true;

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

        public float FirePitchPerLevel => firePitchPerLevel;
        public float FireMinPitch => fireMinPitch;
    }
}

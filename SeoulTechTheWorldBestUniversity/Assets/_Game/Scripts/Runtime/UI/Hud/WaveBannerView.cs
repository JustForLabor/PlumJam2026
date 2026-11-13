using Game.Core;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// 화면 중앙 웨이브 배너(10/5 T44). 표시만 하고 입력을 막지 않는다(CanvasGroup·글자 모두 레이캐스트 끔).
    ///   WaveCleared → 'WAVE N CLEAR!' 팝 + 카운트다운 숫자(쉬는 시간 올림, 3). 바로 앞에 같은 웨이브의 BossCleared가 왔으면 빨간 'BOSS CLEAR!'를 더 크게 팝(10/29)
    ///   WaveCountdown → 'NEXT WAVE N+1' + 숫자(2·1), 다음이 보스면 빨간 'BOSS'
    ///   WaveStarted(라운드 첫 웨이브 제외) → 'WAVE N'(보스면 빨간 'BOSS WAVE N' + 아래 '보스를 처치하세요!')을 잠깐 보이고 숨김
    ///   CheckpointUnlocked(11/13) → 'WAVE N' + 아래 노란 '세이브포인트 해금! 다음 판부터 WN에서 시작'을 조금 길게
    /// 시간은 scaled(일시정지·히트스톱 중 멈춤, 쉬는 시간과 같은 시계). RoundStarted·Menu·GameOver에서 숨긴다.
    /// </summary>
    public sealed class WaveBannerView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text detail;
        [SerializeField] private TMP_Text countdown;
        [SerializeField] private string clearFormat = "WAVE {0} CLEAR!";
        [Tooltip("보스 클리어(10/29: 보스 처치로 웨이브가 끝남) 글자. {0} = 웨이브")]
        [SerializeField] private string bossClearFormat = "BOSS CLEAR!";
        [Tooltip("보스 클리어 팝 시작 배율(일반 popScale보다 크게)")]
        [SerializeField, Min(1f)] private float bossClearPopScale = 1.8f;
        [SerializeField] private string nextFormat = "NEXT WAVE {0}";
        [SerializeField] private string bossTag = "BOSS";
        [SerializeField] private string waveFormat = "WAVE {0}";
        [SerializeField] private string bossWaveFormat = "BOSS WAVE {0}";
        [Tooltip("보스 웨이브 시작 배너 아래 글자(11/13: 보스를 잡아야 다음 웨이브, 닿으면 즉시 패배)")]
        [SerializeField] private string bossWaveHint = "보스를 처치하세요!";
        [Tooltip("세이브포인트 해금 웨이브 시작 배너 아래 글자(11/13). {0} = 해금된 시작 웨이브")]
        [SerializeField] private string checkpointHintFormat = "세이브포인트 해금! 다음 판부터 W{0}에서 시작";
        [SerializeField] private Color checkpointColor = new Color(1f, 0.82f, 0.3f);
        [Tooltip("세이브포인트 해금 배너를 보이는 시간(초, scaled). 글이 길어 웨이브 시작 배너보다 길게")]
        [SerializeField, Min(0.1f)] private float checkpointBannerSeconds = 2.5f;
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color bossColor = new Color(1f, 0.25f, 0.2f);
        [Tooltip("웨이브 시작 배너를 보이는 시간(초, scaled).")]
        [SerializeField, Min(0.1f)] private float startBannerSeconds = 1.2f;
        [Tooltip("팝 연출: 이 배율에서 1로 줄어든다.")]
        [SerializeField, Min(1f)] private float popScale = 1.25f;
        [SerializeField, Min(0.01f)] private float popSeconds = 0.2f;

        private RectTransform rect;
        private float hideIn;   // > 0이면 이 시간 뒤 숨김(웨이브 시작 배너). 0 = 계속 보임(쉬는 시간) 또는 숨김 상태
        private float popLeft;
        private float popFrom = 1f;
        private int roundStartFrame = -1;
        private int bossClearedWave;   // BossCleared로 받은 웨이브. 바로 뒤 같은 웨이브의 WaveCleared를 'BOSS CLEAR!'로 띄운다
        private int unlockedWave;      // 이번 판에 해금된 세이브포인트. WaveStarted·CheckpointUnlocked 어느 쪽이 먼저 와도 해금 배너가 남게

        private void Awake()
        {
            if (!UiBindings.Required(this, group, title, detail, countdown)) return;
            rect = (RectTransform)transform;
            group.interactable = false; group.blocksRaycasts = false;
            title.raycastTarget = detail.raycastTarget = countdown.raycastTarget = false;
            Hide();
        }

        private void OnEnable()
        {
            if (!enabled) return;
            EventManager.WaveCleared += OnWaveCleared;
            EventManager.BossCleared += OnBossCleared;
            EventManager.WaveCountdown += OnWaveCountdown;
            EventManager.WaveStarted += OnWaveStarted;
            EventManager.CheckpointUnlocked += OnCheckpointUnlocked;
            EventManager.RoundStarted += OnRoundStarted;
            EventManager.StateChanged += OnStateChanged;
        }

        private void OnDisable()
        {
            EventManager.WaveCleared -= OnWaveCleared;
            EventManager.BossCleared -= OnBossCleared;
            EventManager.WaveCountdown -= OnWaveCountdown;
            EventManager.WaveStarted -= OnWaveStarted;
            EventManager.CheckpointUnlocked -= OnCheckpointUnlocked;
            EventManager.RoundStarted -= OnRoundStarted;
            EventManager.StateChanged -= OnStateChanged;
            if (group != null) Hide();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (popLeft > 0f)
            {
                popLeft = Mathf.Max(0f, popLeft - dt);
                rect.localScale = Vector3.one * Mathf.Lerp(1f, popFrom, popLeft / popSeconds);
            }
            if (hideIn > 0f)
            {
                hideIn -= dt;
                if (hideIn <= 0f) Hide();
            }
        }

        private void OnWaveCleared(int clearedWave, bool nextIsBoss, float intermissionSeconds)
        {
            int seconds = Mathf.CeilToInt(intermissionSeconds);
            string count = seconds >= 1 ? seconds.ToString() : "";
            if (clearedWave == bossClearedWave)
            {
                bossClearedWave = 0;
                Show(string.Format(bossClearFormat, clearedWave), bossColor, "", count, 0f, bossClearPopScale);
                return;
            }
            Show(string.Format(clearFormat, clearedWave), normalColor, "", count, 0f);
        }

        private void OnBossCleared(int wave) => bossClearedWave = wave;

        private void OnWaveCountdown(int nextWave, bool nextIsBoss, int secondsLeft)
        {
            Show(string.Format(nextFormat, nextWave), normalColor, nextIsBoss ? bossTag : "", secondsLeft.ToString(), 0f);
        }

        private void OnWaveStarted(int wave, bool isBoss)
        {
            // 라운드 첫 웨이브는 배너 없이 바로 시작(RoundStarted와 같은 프레임). 순서가 어느 쪽이든 숨김으로 끝난다.
            if (Time.frameCount == roundStartFrame) { Hide(); return; }
            if (wave == unlockedWave) { ShowCheckpoint(wave); return; }
            Show(string.Format(isBoss ? bossWaveFormat : waveFormat, wave), isBoss ? bossColor : normalColor, isBoss ? bossWaveHint : "", "", startBannerSeconds);
        }

        private void OnCheckpointUnlocked(int startWave) { unlockedWave = startWave; ShowCheckpoint(startWave); }

        private void ShowCheckpoint(int wave)
        {
            Show(string.Format(waveFormat, wave), normalColor, string.Format(checkpointHintFormat, wave), "", checkpointBannerSeconds);
            detail.color = checkpointColor;
        }

        private void OnRoundStarted() { roundStartFrame = Time.frameCount; unlockedWave = 0; Hide(); }

        private void OnStateChanged(GameState from, GameState to)
        {
            if (to == GameState.Menu || to == GameState.GameOver) Hide();
        }

        private void Show(string titleText, Color titleColor, string detailText, string countText, float seconds) =>
            Show(titleText, titleColor, detailText, countText, seconds, popScale);

        private void Show(string titleText, Color titleColor, string detailText, string countText, float seconds, float fromScale)
        {
            title.SetText(titleText); title.color = titleColor;
            detail.SetText(detailText); detail.color = bossColor;
            countdown.SetText(countText);
            group.alpha = 1f;
            hideIn = seconds;
            popFrom = fromScale;
            popLeft = popSeconds; rect.localScale = Vector3.one * fromScale;
        }

        private void Hide()
        {
            group.alpha = 0f; hideIn = 0f; popLeft = 0f;
            if (rect != null) rect.localScale = Vector3.one;
        }
    }
}

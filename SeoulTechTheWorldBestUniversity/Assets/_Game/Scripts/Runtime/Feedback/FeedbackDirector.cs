using System;
using Game.Core;
using UnityEngine;

namespace Game.Feedback
{
    /// <summary>
    /// 게임 이벤트를 구독만 해서 연출로 바꾼다(발행 없음). T22는 소리 채널: 이벤트 → SfxId → AudioManager.PlaySfx.
    /// 머지 음계(T23)와 셰이크·팝업·히트스톱(T25)은 같은 Director에 이어서 붙인다.
    /// settings는 Awake에서 Instantiate한 복사본(Settings)을 쓰므로 플레이 중 토글이 에셋을 바꾸지 않는다.
    /// </summary>
    public sealed class FeedbackDirector : MonoBehaviour
    {
        [SerializeField] private FeedbackSettings settings;

        private FeedbackSettings _settings;

        /// <summary>런타임 복사본. 플레이 중 켜기/끄기는 여기에.</summary>
        /// <exception cref="InvalidOperationException">초기화 전(Awake 전·검증 실패)</exception>
        public FeedbackSettings Settings
        {
            get
            {
                RequireInitialized();
                return _settings;
            }
        }

        private void Awake()
        {
            if (settings == null)
            {
                Debug.LogError("[Feedback] FeedbackDirector: settings가 비어 있습니다.", this);
                enabled = false;
                return;
            }
            _settings = Instantiate(settings);
        }

        private void OnEnable()
        {
            // Awake 검증에 실패해 꺼진 뒤 누가 다시 켠 경우: 조용히 넘기지 않고 드러낸다(10/4 오류 처리 원칙).
            RequireInitialized();
            EventManager.Merged += OnMerged;
            EventManager.Fired += OnFired;
            EventManager.Misfired += OnMisfired;
            EventManager.EnemyHit += OnEnemyHit;
            EventManager.EnemyKilled += OnEnemyKilled;
            EventManager.EnemyReachedLine += OnEnemyReachedLine;
            EventManager.WaveStarted += OnWaveStarted;
            EventManager.RoundStarted += OnRoundStarted;
            EventManager.StateChanged += OnStateChanged;
        }

        private void OnDisable()
        {
            EventManager.Merged -= OnMerged;
            EventManager.Fired -= OnFired;
            EventManager.Misfired -= OnMisfired;
            EventManager.EnemyHit -= OnEnemyHit;
            EventManager.EnemyKilled -= OnEnemyKilled;
            EventManager.EnemyReachedLine -= OnEnemyReachedLine;
            EventManager.WaveStarted -= OnWaveStarted;
            EventManager.RoundStarted -= OnRoundStarted;
            EventManager.StateChanged -= OnStateChanged;
        }

        private void OnDestroy()
        {
            if (_settings != null)
                Destroy(_settings);
        }

        // ── 이벤트 → 소리 (Feedback 문서 '이벤트 → 연출 매핑') ─────

        // 음계 피치(레벨·콤보)는 T23에서 AudioMath.MergePitch로 바꾼다.
        private void OnMerged(int level) => Play(SfxId.Merge);

        private void OnFired(int power, int level)
        {
            // 피치 = 1 + firePitchPerLevel × (level − 1), 레벨 상한이 없어 하한에서 멈춘다.
            float pitch = 1f + _settings.FirePitchPerLevel * (level - 1);
            Play(SfxId.Fire, 1f, Mathf.Max(_settings.FireMinPitch, pitch));
        }

        private void OnMisfired() => Play(SfxId.Misfire);

        // 처치 타격(hpLeft = 0)은 EnemyKill이 대신 낸다.
        private void OnEnemyHit(Vector3 position, int damage, int hpLeft)
        {
            if (hpLeft > 0)
                Play(SfxId.Hit);
        }

        private void OnEnemyKilled(Vector3 position, int reward, bool isBoss) => Play(isBoss ? SfxId.BossKill : SfxId.EnemyKill);

        private void OnEnemyReachedLine(int damage) => Play(SfxId.LineHit);

        // WaveStart는 wave ≥ 2만(10/3 확정). 보스 웨이브는 경고음.
        private void OnWaveStarted(int wave, bool isBoss)
        {
            if (isBoss)
                Play(SfxId.BossWarning);
            else if (wave >= 2)
                Play(SfxId.WaveStart);
        }

        private void OnRoundStarted() => Play(SfxId.GameStart);

        private void OnStateChanged(GameState from, GameState to)
        {
            if (to == GameState.GameOver)
                Play(SfxId.GameOver);
        }

        private void Play(SfxId id, float volumeScale = 1f, float pitch = 1f)
        {
            if (_settings.SfxEnabled)
                AudioManager.PlaySfx(id, volumeScale, pitch);
        }

        /// <exception cref="InvalidOperationException">Awake 전이거나 Awake 검증에 실패해 settings 복사본이 없음</exception>
        private void RequireInitialized()
        {
            if (_settings == null)
                throw new InvalidOperationException(
                    $"[Feedback] FeedbackDirector({name})가 초기화되지 않았습니다. Awake 전 호출이거나 Awake 검증 실패(콘솔의 [Feedback] 에러 참고)입니다.");
        }
    }
}

using System;
using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Feedback
{
    /// <summary>
    /// 게임 이벤트를 구독만 해서 연출로 바꾼다(발행 없음). T22는 소리 채널: 이벤트 → SfxId → AudioManager.PlaySfx.
    /// T23 머지 채널: 같은 프레임의 Merged를 모아 LateUpdate에서 mergeStagger 간격으로 차례로 낸다(음정 = AudioMath.MergePitch(레벨, 콤보)).
    /// 셰이크·팝업·히트스톱(T25)은 같은 Director에 이어서 붙인다.
    /// settings는 Awake에서 Instantiate한 복사본(Settings)을 쓰므로 플레이 중 토글이 에셋을 바꾸지 않는다.
    /// </summary>
    public sealed class FeedbackDirector : MonoBehaviour
    {
        [SerializeField] private FeedbackSettings settings;

        private FeedbackSettings _settings;

        // 머지 채널: 이번 프레임에 받은 병합 레벨(발생 순) → LateUpdate에서 콤보·음정을 정해 대기 목록으로.
        private readonly List<int> _mergeLevels = new List<int>(8);
        private readonly List<PendingMerge> _pendingMerges = new List<PendingMerge>(16);
        private int _combo;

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

            // 설정 SO 입력 경계: 값이 잘못되면(빈 mergeScale, minPitch > maxPitch, 음수·NaN trauma 등) 첫 이벤트에서 터지기 전에 알리고 꺼진다.
            try
            {
                ValidateSettings();
            }
            catch (ArgumentException e)
            {
                Debug.LogError($"[Feedback] FeedbackDirector: {settings.name}의 설정이 잘못되었습니다. {e.Message}", this);
                Destroy(_settings);
                _settings = null;
                enabled = false;
            }
        }

        private void OnEnable()
        {
            // Awake 검증에 실패해 꺼진 뒤 누가 다시 켠 경우: 조용히 넘기지 않고 드러낸다(10/4 오류 처리 원칙).
            RequireInitialized();
            EventManager.Merged += OnMerged;
            EventManager.ComboChanged += OnComboChanged;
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
            EventManager.ComboChanged -= OnComboChanged;
            EventManager.Fired -= OnFired;
            EventManager.Misfired -= OnMisfired;
            EventManager.EnemyHit -= OnEnemyHit;
            EventManager.EnemyKilled -= OnEnemyKilled;
            EventManager.EnemyReachedLine -= OnEnemyReachedLine;
            EventManager.WaveStarted -= OnWaveStarted;
            EventManager.RoundStarted -= OnRoundStarted;
            EventManager.StateChanged -= OnStateChanged;
            // 꺼진 동안 LateUpdate가 돌지 않으므로, 다시 켰을 때 밀린 머지음이 한꺼번에 나지 않게 버린다.
            ClearMergeChannel();
        }

        private void OnDestroy()
        {
            if (_settings != null)
                Destroy(_settings);
        }

        // 머지 채널. 간격은 unscaled 시간: 히트스톱(timeScale↓) 중에도 아르페지오 간격이 그대로이고(AudioSource 재생도 timeScale과 무관),
        // 대기는 길어야 (건수 − 1) × mergeStagger초라 일시정지를 넘겨 쌓였다가 재개 때 몰아서 나지 않는다.
        private void LateUpdate()
        {
            float now = Time.unscaledTime;
            if (_mergeLevels.Count > 0)
                QueueMergeBatch(now);
            if (_pendingMerges.Count > 0)
                PlayDueMerges(now);
        }

        // ── 이벤트 → 소리 (Feedback 문서 '이벤트 → 연출 매핑') ─────

        /// <summary>레벨만 모은다. 콤보는 LateUpdate에서 ComboForBatch로 배정해 Merged·ComboChanged 발행 순서에 의존하지 않는다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">level &lt; 1(발행: CraftGridView). EventManager가 로그로 남긴다</exception>
        private void OnMerged(int level)
        {
            if (level < 1)
                throw new ArgumentOutOfRangeException(nameof(level), level, "[Feedback] Merged의 level은 1 이상이어야 합니다(발행: CraftGridView).");
            _mergeLevels.Add(level);
        }

        /// <summary>콤보 캐시만 갱신(소리 없음). 0 = 콤보 종료 → 다음 머지는 기준 음. 콤보 보상은 없다(10/4 결정).</summary>
        /// <exception cref="ArgumentOutOfRangeException">combo 음수(발행: CraftGridView). EventManager가 로그로 남긴다</exception>
        private void OnComboChanged(int combo)
        {
            if (combo < 0)
                throw new ArgumentOutOfRangeException(nameof(combo), combo, "[Feedback] ComboChanged의 combo는 0 이상이어야 합니다(발행: CraftGridView).");
            _combo = combo;
        }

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

        private void OnRoundStarted()
        {
            ClearMergeChannel();
            Play(SfxId.GameStart);
        }

        private void OnStateChanged(GameState from, GameState to)
        {
            if (to == GameState.GameOver)
                Play(SfxId.GameOver);
        }

        // ── 머지 채널 ─────────────────────────────────────────

        // 이번 프레임 병합 n건: i번째(발생 순)를 now + i × mergeStagger에 낸다. 콤보 = ComboForBatch(최신 콤보, n, i).
        // 앞 배치의 남은 소리는 기다리지 않는다(빠른 연속 스와이프에서 지연이 쌓이지 않게).
        private void QueueMergeBatch(float now)
        {
            int count = _mergeLevels.Count;
            for (int i = 0; i < count; i++)
            {
                int level = _mergeLevels[i];
                int combo = AudioMath.ComboForBatch(_combo, count, i);
                _pendingMerges.Add(new PendingMerge(now + i * _settings.MergeStagger, MergePitch(level, combo), level >= _settings.BigMergeLevel));
            }
            _mergeLevels.Clear();
        }

        // 때가 된 것만 넣은 순서대로 내고, 나머지는 순서를 유지한 채 앞으로 당긴다.
        private void PlayDueMerges(float now)
        {
            int kept = 0;
            for (int i = 0; i < _pendingMerges.Count; i++)
            {
                PendingMerge merge = _pendingMerges[i];
                if (merge.PlayAt > now)
                {
                    _pendingMerges[kept++] = merge;
                    continue;
                }
                Play(SfxId.Merge, 1f, merge.Pitch);
                // 큰 병합은 MergeBig을 기본 피치로 겹친다(음계 피치는 Merge에만).
                if (merge.IsBig)
                    Play(SfxId.MergeBig);
            }
            _pendingMerges.RemoveRange(kept, _pendingMerges.Count - kept);
        }

        private float MergePitch(int level, int combo) =>
            AudioMath.MergePitch(level, combo, _settings.MergeScale, _settings.MergeBaseSemitone, _settings.ComboMaxSteps, _settings.MinPitch, _settings.MaxPitch);

        // 모은 병합·대기 중인 머지음·콤보 캐시를 버린다(라운드 시작·비활성화).
        private void ClearMergeChannel()
        {
            _mergeLevels.Clear();
            _pendingMerges.Clear();
            _combo = 0;
        }

        private void Play(SfxId id, float volumeScale = 1f, float pitch = 1f)
        {
            if (_settings.SfxEnabled)
                AudioManager.PlaySfx(id, volumeScale, pitch);
        }

        // ── 설정 검사 ─────────────────────────────────────────

        /// <summary>
        /// 설정 SO 입력 경계. 그대로 두면 이벤트마다(셰이크는 매 프레임) 예외가 날 값을 Awake에서 한 번에 잡는다.
        /// 인스펙터는 [Min]·[Range]로 먼저 막지만 YAML 직접 수정·NaN은 그대로 들어온다.
        /// </summary>
        /// <exception cref="ArgumentException">잘못된 값(필드 이름과 값을 메시지에 담는다)</exception>
        private void ValidateSettings()
        {
            // 머지음(빈 mergeScale, minPitch > maxPitch 등): 검사는 AudioMath.MergePitch가 하므로 기준 음을 한 번 계산해 본다.
            MergePitch(1, 0);

            // 셰이크: TraumaShake가 감쇠·trauma·최대 이동(× 세기)의 음수·NaN·무한대를 예외로 막는다.
            // 노이즈 속도가 NaN·무한대면 노이즈 샘플이 NaN이 되어 같은 예외가 난다.
            RequireNonNegative(_settings.ShakeIntensity, "shakeIntensity");
            RequireNonNegative(_settings.ShakeMaxOffset, "shakeMaxOffset");
            RequireNonNegative(_settings.ShakeMaxOffset * _settings.ShakeIntensity, "shakeMaxOffset × shakeIntensity");
            RequireNonNegative(_settings.ShakeFrequency, "shakeFrequency");
            RequireNonNegative(_settings.TraumaDecayPerSec, "traumaDecayPerSec");
            RequireNonNegative(_settings.KillTrauma, "killTrauma");
            RequireNonNegative(_settings.BossKillTrauma, "bossKillTrauma");
            RequireNonNegative(_settings.LineHitTrauma, "lineHitTrauma");
            RequireNonNegative(_settings.BossWarningTrauma, "bossWarningTrauma");
            RequireNonNegative(_settings.BigMergeTrauma, "bigMergeTrauma");

            // 그리드 흔들림: Wiggle.Evaluate가 시간·왕복 횟수 0 이하를 예외로 막는다.
            RequireNonNegative(_settings.WiggleAmplitude, "wiggleAmplitude");
            RequirePositive(_settings.WiggleDuration, "wiggleDuration");
            if (_settings.WiggleCycles < 1)
                throw new ArgumentOutOfRangeException("wiggleCycles", _settings.WiggleCycles, "wiggleCycles는 1 이상이어야 합니다.");

            // 히트스톱: RequestHitStop이 (초 × hitStopScale)의 음수·NaN·무한대를 예외로 막는다.
            RequireNonNegative(_settings.HitStopScale, "hitStopScale");
            RequireHitStop(_settings.KillHitStop, "killHitStop");
            RequireHitStop(_settings.BossKillHitStop, "bossKillHitStop");
            RequireHitStop(_settings.LineHitStop, "lineHitStop");
        }

        /// <exception cref="ArgumentOutOfRangeException">seconds 또는 seconds × hitStopScale이 음수·NaN·무한대</exception>
        private void RequireHitStop(float seconds, string field)
        {
            RequireNonNegative(seconds, field);
            RequireNonNegative(seconds * _settings.HitStopScale, field + " × hitStopScale");
        }

        /// <exception cref="ArgumentOutOfRangeException">음수·NaN·무한대</exception>
        private static void RequireNonNegative(float value, string field)
        {
            if (!(value >= 0f) || float.IsInfinity(value))
                throw new ArgumentOutOfRangeException(field, value, $"{field}는 0 이상의 유한한 값이어야 합니다.");
        }

        /// <exception cref="ArgumentOutOfRangeException">0 이하·NaN·무한대</exception>
        private static void RequirePositive(float value, string field)
        {
            if (!(value > 0f) || float.IsInfinity(value))
                throw new ArgumentOutOfRangeException(field, value, $"{field}는 0보다 큰 유한한 값이어야 합니다.");
        }

        /// <exception cref="InvalidOperationException">Awake 전이거나 Awake 검증에 실패해 settings 복사본이 없음</exception>
        private void RequireInitialized()
        {
            if (_settings == null)
                throw new InvalidOperationException(
                    $"[Feedback] FeedbackDirector({name})가 초기화되지 않았습니다. Awake 전 호출이거나 Awake 검증 실패(콘솔의 [Feedback] 에러 참고)입니다.");
        }

        /// <summary>낼 시각(unscaled)·Merge 피치·MergeBig 겹침 여부.</summary>
        private readonly struct PendingMerge
        {
            public readonly float PlayAt;
            public readonly float Pitch;
            public readonly bool IsBig;

            public PendingMerge(float playAt, float pitch, bool isBig)
            {
                PlayAt = playAt;
                Pitch = pitch;
                IsBig = isBig;
            }
        }
    }
}

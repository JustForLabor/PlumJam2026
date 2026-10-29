using System;
using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Feedback
{
    /// <summary>
    /// 게임 이벤트를 구독만 해서 연출로 바꾼다(발행 없음). T22는 소리 채널: 이벤트 → SfxId → AudioManager.PlaySfx.
    /// T23 머지 채널: 같은 프레임의 Merged를 모아 LateUpdate에서 mergeStagger 간격으로 차례로 낸다(음정 = AudioMath.MergePitch(레벨, 콤보)).
    /// T25 화면 채널: 카메라 셰이크(trauma)·불발 그리드 흔들림·히트스톱(GameManager.RequestHitStop에 요청만)·데미지 숫자(DamagePopupPlayer)·
    /// 배경 스크롤(BackgroundScroller, 속도·켜기만 Bind)·Bloom(PostFx 오브젝트 SetActive).
    /// settings는 Awake에서 Instantiate한 복사본(Settings)을 쓰므로 플레이 중 토글이 에셋을 바꾸지 않는다.
    /// CameraShake·GridWiggle·DamagePopupPlayer·BackgroundScroller도 이 복사본을 Bind한다.
    /// </summary>
    public sealed class FeedbackDirector : MonoBehaviour
    {
        [SerializeField] private FeedbackSettings settings;

        [Header("화면 연출 (선택: 비우면 그 연출만 건너뛰고 Awake에서 경고 1회)")]
        [Tooltip("Main Camera(CameraRig 자식)의 CameraShake")]
        [SerializeField] private CameraShake cameraShake;
        [Tooltip("CraftGrid 프리팹 ShakeRoot의 GridWiggle")]
        [SerializeField] private GridWiggle gridWiggle;
        [Tooltip("데미지 숫자 풀(DamagePopupPlayer). 보통 이 Feedback 오브젝트에 붙인다")]
        [SerializeField] private DamagePopupPlayer damagePopups;
        [Tooltip("전장 배경(WorldRegionAnchor 오브젝트)의 BackgroundScroller")]
        [SerializeField] private BackgroundScroller backgroundScroller;
        [Tooltip("PostFx 프리팹 인스턴스(Global Volume, Bloom). bloomEnabled에 따라 SetActive한다. 이 Director가 있는 오브젝트나 그 부모는 넣지 않는다")]
        [SerializeField] private GameObject postFx;

        private FeedbackSettings _settings;

        // 머지 채널: 이번 프레임에 받은 병합 레벨(발생 순) → LateUpdate에서 콤보·음정을 정해 대기 목록으로.
        private readonly List<int> _mergeLevels = new List<int>(8);
        private readonly List<PendingMerge> _pendingMerges = new List<PendingMerge>(16);
        private readonly List<PendingMerge> _dueMerges = new List<PendingMerge>(16);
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

            // 설정 SO 입력 경계: 값이 잘못되면(빈 mergeScale, minPitch > maxPitch, 음수·NaN trauma 등) 첫 이벤트를 기다리지 않고 여기서 예외로 멈춘다(10/4 오류 처리 원칙).
            // 복사본을 비워 두므로 이어지는 OnEnable도 RequireInitialized에서 막힌다.
            try
            {
                ValidateSettings();
            }
            catch (ArgumentException e)
            {
                Destroy(_settings);
                _settings = null;
                throw new InvalidOperationException($"[Feedback] FeedbackDirector: {settings.name}의 설정이 잘못되었습니다. {e.Message}", e);
            }

            // 화면 연출 참조는 선택: 비면 그 연출만 건너뛰고 여기서 한 번 알린다(개인 씬 부분 테스트용).
            // Bind는 참조만 저장하므로 상대 컴포넌트의 Awake 순서와 무관하다.
            if (cameraShake != null)
                cameraShake.Bind(_settings);
            else
                Debug.LogWarning("[Feedback] FeedbackDirector: cameraShake가 비어 있어 카메라 셰이크를 건너뜁니다.", this);
            if (gridWiggle != null)
                gridWiggle.Bind(_settings);
            else
                Debug.LogWarning("[Feedback] FeedbackDirector: gridWiggle이 비어 있어 불발 그리드 흔들림을 건너뜁니다.", this);
            if (damagePopups != null)
                damagePopups.Bind(_settings);
            else
                Debug.LogWarning("[Feedback] FeedbackDirector: damagePopups가 비어 있어 데미지 숫자를 건너뜁니다.", this);
            if (backgroundScroller != null)
                backgroundScroller.Bind(_settings);
            else
                Debug.LogWarning("[Feedback] FeedbackDirector: backgroundScroller가 비어 있어 배경 스크롤 설정 연결을 건너뜁니다.", this);
            if (postFx != null && transform.IsChildOf(postFx.transform))
            {
                // Bloom을 끄면 Director까지 꺼져 모든 연출이 멈추므로 연결하지 않는다.
                Debug.LogError(
                    $"[Feedback] FeedbackDirector: postFx({postFx.name})가 이 Director의 오브젝트이거나 그 부모라 Bloom 켜기/끄기를 건너뜁니다. " +
                    "PostFx 프리팹 인스턴스(Global Volume)를 따로 두고 연결하세요.", this);
                postFx = null;
            }
            else if (postFx != null)
                SyncBloom();
            else
                Debug.LogWarning("[Feedback] FeedbackDirector: postFx가 비어 있어 Bloom 켜기/끄기를 건너뜁니다.", this);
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
            EventManager.CriticalHit += OnCriticalHit;
            EventManager.EnemyKilled += OnEnemyKilled;
            EventManager.EnemyReachedLine += OnEnemyReachedLine;
            EventManager.WaveStarted += OnWaveStarted;
            EventManager.WaveCleared += OnWaveCleared;
            EventManager.WaveCountdown += OnWaveCountdown;
            EventManager.RoundStarted += OnRoundStarted;
            EventManager.StateChanged += OnStateChanged;
            EventManager.DefeatShattered += OnDefeatShattered;
            EventManager.BossCleared += OnBossCleared;
        }

        private void OnDisable()
        {
            EventManager.Merged -= OnMerged;
            EventManager.ComboChanged -= OnComboChanged;
            EventManager.Fired -= OnFired;
            EventManager.Misfired -= OnMisfired;
            EventManager.EnemyHit -= OnEnemyHit;
            EventManager.CriticalHit -= OnCriticalHit;
            EventManager.EnemyKilled -= OnEnemyKilled;
            EventManager.EnemyReachedLine -= OnEnemyReachedLine;
            EventManager.WaveStarted -= OnWaveStarted;
            EventManager.WaveCleared -= OnWaveCleared;
            EventManager.WaveCountdown -= OnWaveCountdown;
            EventManager.RoundStarted -= OnRoundStarted;
            EventManager.StateChanged -= OnStateChanged;
            EventManager.DefeatShattered -= OnDefeatShattered;
            EventManager.BossCleared -= OnBossCleared;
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
            SyncBloom();
            float now = Time.unscaledTime;
            if (_mergeLevels.Count > 0)
                QueueMergeBatch(now);
            if (_pendingMerges.Count > 0)
                PlayDueMerges(now);
        }

        // ── 이벤트 → 소리·화면 (Feedback 문서 '이벤트 → 연출 매핑') ─────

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
            // 큰 한 발(10/29 피드백): 반동·셰이크·히트스톱. 화면 플래시는 UIRoot의 ScreenFlash가 같은 Fired로 낸다.
            // 노이즈 셰이크만으로는 공통 최대 이동(0.3) 때문에 몇 px밖에 안 움직여, 위로 쏜 반동으로 카메라를 위로 밀어 화면이 아래로 튀게 한다.
            if (level >= _settings.BigShotLevel)
            {
                if (_settings.CameraShakeEnabled && cameraShake != null && _settings.BigShotKick > 0f)
                    cameraShake.Kick(0f, 1f, _settings.BigShotKick, _settings.BigShotKickSeconds);
                AddTrauma(_settings.BigShotTrauma);
                RequestHitStop(_settings.BigShotHitStop);
            }
        }

        private void OnMisfired()
        {
            Play(SfxId.Misfire);
            PlayGridWiggle();
        }

        // 처치 타격(hpLeft = 0)은 소리를 EnemyKill이 대신 내고, 숫자는 강조색·큰 크기로 낸다.
        /// <exception cref="ArgumentOutOfRangeException">damage &lt; 1 또는 hpLeft &lt; 0(발행: Enemy). EventManager가 로그로 남긴다</exception>
        private void OnEnemyHit(Vector3 position, int damage, int hpLeft)
        {
            bool killingBlow = DamagePopupMath.IsKillingBlow(damage, hpLeft);
            if (!killingBlow)
                Play(SfxId.Hit);
            ShowDamagePopup(position, damage, killingBlow);
            // 피해에 비례한 셰이크(10/29 피드백). 처치 타격도 더해지고, 처치 셰이크(killTrauma)는 EnemyKilled에서 따로 더한다.
            AddTrauma(ImpactMath.HitTrauma(damage, _settings.HitTraumaPerDoubling, _settings.HitTraumaMax));
        }

        // 치명타(#45): 발사 때 포대 대기 위치에서 발행. 높인 Hit 소리 + 작은 셰이크 + 포대 위 "CRIT" 숫자.
        /// <exception cref="ArgumentOutOfRangeException">damage &lt; 1(발행: FireController). EventManager가 로그로 남긴다</exception>
        private void OnCriticalHit(Vector3 position, int damage)
        {
            Play(SfxId.Hit, _settings.CritSfxVolume, _settings.CritSfxPitch);
            AddTrauma(_settings.CritTrauma);
            if (_settings.DamagePopupEnabled && damagePopups != null)
                damagePopups.ShowCritical(position, damage);
        }

        // 일반 처치는 연타라 셰이크를 작게, 히트스톱은 기본 끔(killHitStop 0). reward는 쓰지 않는다.
        // 패배 연출에서 포대가 깨지는 순간(10/29 피드백). 보스 처치처럼 크게: 소리·셰이크·반동(히트스톱은 GameOver라 timeScale 1 유지).
        private void OnDefeatShattered(Vector3 position)
        {
            Play(SfxId.BossKill);
            AddTrauma(_settings.BossKillTrauma);
            if (_settings.CameraShakeEnabled && cameraShake != null && _settings.BigShotKick > 0f)
                cameraShake.Kick(0f, -1f, _settings.BigShotKick, _settings.BigShotKickSeconds);
        }

        // 보스 클리어(10/29 피드백): 최대 셰이크 + 위로 반동(화면이 아래로 쿵) + 긴 히트스톱. 화면 플래시는 ScreenFlash, 배너는 UI.
        private void OnBossCleared(int wave)
        {
            if (_settings.CameraShakeEnabled && cameraShake != null && _settings.BossClearKick > 0f)
                cameraShake.Kick(0f, 1f, _settings.BossClearKick, _settings.BossClearKickSeconds);
            AddTrauma(_settings.BossClearTrauma);
            RequestHitStop(_settings.BossClearHitStop);
        }

        private void OnEnemyKilled(Vector3 position, int reward, bool isBoss)
        {
            Play(isBoss ? SfxId.BossKill : SfxId.EnemyKill);
            AddTrauma(isBoss ? _settings.BossKillTrauma : _settings.KillTrauma);
            RequestHitStop(isBoss ? _settings.BossKillHitStop : _settings.KillHitStop);
        }

        // 세기는 피해량과 무관하게 고정(10/4).
        private void OnEnemyReachedLine(int damage)
        {
            Play(SfxId.LineHit);
            AddTrauma(_settings.LineHitTrauma);
            RequestHitStop(_settings.LineHitStop);
        }

        // WaveStart는 wave ≥ 2만(10/3 확정). 보스 웨이브는 경고음 + 셰이크.
        private void OnWaveStarted(int wave, bool isBoss)
        {
            if (isBoss)
            {
                Play(SfxId.BossWarning);
                AddTrauma(_settings.BossWarningTrauma);
            }
            else if (wave >= 2)
                Play(SfxId.WaveStart);
        }

        // 웨이브 소탕(10/5 T44): 클리어음. 이어지는 카운트다운(남은 초가 정수를 지날 때마다)은 틱음. 다음 웨이브 시작음·보스 경고는 OnWaveStarted 그대로.
        private void OnWaveCleared(int clearedWave, bool nextIsBoss, float intermissionSeconds) => Play(SfxId.WaveClear);

        private void OnWaveCountdown(int nextWave, bool nextIsBoss, int secondsLeft) => Play(SfxId.WaveCountdown);

        // 지난 판의 흔들림·숫자가 새 판으로 넘어오지 않게 셰이크·그리드 흔들림은 원위치로, 데미지 숫자는 풀로.
        private void OnRoundStarted()
        {
            ClearMergeChannel();
            ClearCameraShake();
            CancelGridWiggle();
            ReleaseDamagePopups();
            Play(SfxId.GameStart);
        }

        // 셰이크는 unscaled라 일시정지·메뉴에서 저절로 멈추지 않아 Clear한다(GameOver는 마지막 흔들림이 감쇠하도록 둔다).
        // 그리드 흔들림·데미지 숫자·배경은 scaled라 일시정지 동안 멈췄다가 재개 때 이어 간다.
        // 메뉴로 나가면 그리드 흔들림은 Cancel해 원위치에, 숫자는 풀로 돌린다(GameOver는 떠 있는 숫자가 끝까지 사라지도록 둔다).
        // 대기 중인 머지음은 unscaled라 일시정지 뒤에도 흘러나오므로(최대 (건수 − 1) × mergeStagger초) 일시정지 때 버린다.
        private void OnStateChanged(GameState from, GameState to)
        {
            if (to == GameState.Paused)
                ClearMergeChannel();
            if (to == GameState.Paused || to == GameState.Menu)
                ClearCameraShake();
            if (to == GameState.Menu)
            {
                CancelGridWiggle();
                ReleaseDamagePopups();
            }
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

        // 때가 된 것을 대기 목록에서 먼저 빼고(나머지는 순서를 유지한 채 앞으로 당김) 넣은 순서대로 낸다.
        // 내는 도중 Play·AddTrauma가 예외를 던져도 이미 빠졌으므로 같은 머지음이 다음 프레임에 다시 나지 않는다.
        private void PlayDueMerges(float now)
        {
            _dueMerges.Clear();
            int kept = 0;
            for (int i = 0; i < _pendingMerges.Count; i++)
            {
                PendingMerge pending = _pendingMerges[i];
                if (pending.PlayAt > now)
                    _pendingMerges[kept++] = pending;
                else
                    _dueMerges.Add(pending);
            }
            _pendingMerges.RemoveRange(kept, _pendingMerges.Count - kept);

            for (int i = 0; i < _dueMerges.Count; i++)
            {
                PendingMerge merge = _dueMerges[i];
                Play(SfxId.Merge, 1f, merge.Pitch);
                // 큰 병합은 MergeBig을 기본 피치로 겹치고(음계 피치는 Merge에만), 소리와 같은 순간에 약한 셰이크를 더한다.
                if (merge.IsBig)
                {
                    Play(SfxId.MergeBig);
                    AddTrauma(_settings.BigMergeTrauma);
                }
            }
            _dueMerges.Clear();
        }

        private float MergePitch(int level, int combo) =>
            AudioMath.MergePitch(level, combo, _settings.MergeScale, _settings.MergeBaseSemitone, _settings.ComboMaxSteps, _settings.MinPitch, _settings.MaxPitch);

        // 모은 병합·대기 중인 머지음·콤보 캐시를 버린다(라운드 시작·일시정지·비활성화).
        private void ClearMergeChannel()
        {
            _mergeLevels.Clear();
            _pendingMerges.Clear();
            _dueMerges.Clear();
            _combo = 0;
        }

        // ── 화면 채널 (T25) ───────────────────────────────────
        // 켜기/끄기는 새 연출을 내는 쪽(AddTrauma·Play·RequestHitStop)만 막는다.
        // Clear·Cancel은 상태 정리라 꺼져 있어도 한다(끄기 전에 시작된 흔들림이 일시정지·새 판으로 넘어가지 않게).

        private void AddTrauma(float trauma)
        {
            if (_settings.CameraShakeEnabled && cameraShake != null)
                cameraShake.AddTrauma(trauma);
        }

        private void PlayGridWiggle()
        {
            if (_settings.GridWiggleEnabled && gridWiggle != null)
                gridWiggle.Play();
        }

        // 초 × hitStopScale을 GameManager에 요청만 한다(Time.timeScale은 GameManager만 바꿈).
        // 0 = 끔이라 거른다(RequestHitStop도 0은 무시). 개인 씬처럼 GameManager가 없으면 건너뛴다.
        private void RequestHitStop(float seconds)
        {
            if (!_settings.HitStopEnabled || seconds <= 0f)
                return;
            GameManager gameManager = GameManager.Instance;
            if (gameManager != null)
                gameManager.RequestHitStop(seconds * _settings.HitStopScale);
        }

        private void ClearCameraShake()
        {
            if (cameraShake != null)
                cameraShake.Clear();
        }

        private void CancelGridWiggle()
        {
            if (gridWiggle != null)
                gridWiggle.Cancel();
        }

        // 동시 상한·popupScale 0이면 Player가 생략한다(오류 아님).
        private void ShowDamagePopup(Vector3 position, int damage, bool killingBlow)
        {
            if (_settings.DamagePopupEnabled && damagePopups != null)
                damagePopups.Show(position, damage, killingBlow);
        }

        private void ReleaseDamagePopups()
        {
            if (damagePopups != null)
                damagePopups.ReleaseAll();
        }

        // 설정 복사본의 bloomEnabled를 PostFx 오브젝트에 맞춘다. Awake에서 한 번, 이후 LateUpdate마다 비교해 다를 때만 SetActive한다
        // (플레이 중 Settings.BloomEnabled 토글이 다음 LateUpdate에 반영). 다른 코드가 PostFx를 켜고 끄면 여기서 설정 값으로 되돌린다.
        private void SyncBloom()
        {
            if (postFx != null && postFx.activeSelf != _settings.BloomEnabled)
                postFx.SetActive(_settings.BloomEnabled);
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
            RequireNonNegative(_settings.MergeStagger, "mergeStagger");
            if (_settings.BigMergeLevel < 2)
                throw new ArgumentOutOfRangeException("bigMergeLevel", _settings.BigMergeLevel, "bigMergeLevel은 2 이상이어야 합니다.");

            // 발사음: 피치 = max(fireMinPitch, 1 + firePitchPerLevel × (레벨 − 1))이고 AudioManager.PlaySfx가 0 이하·NaN 피치를 예외로 막는다(Fired마다 터지기 전에 여기서).
            RequirePositive(_settings.FireMinPitch, "fireMinPitch");
            RequireFinite(_settings.FirePitchPerLevel, "firePitchPerLevel");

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
            RequireNonNegative(_settings.CritTrauma, "critTrauma");
            RequireNonNegative(_settings.BigShotTrauma, "bigShotTrauma");
            RequireNonNegative(_settings.BigShotKick, "bigShotKick");
            RequireNonNegative(_settings.BossClearTrauma, "bossClearTrauma");
            RequireNonNegative(_settings.BossClearKick, "bossClearKick");
            RequirePositive(_settings.BossClearKickSeconds, "bossClearKickSeconds");
            RequireHitStop(_settings.BossClearHitStop, "bossClearHitStop");
            RequirePositive(_settings.BigShotKickSeconds, "bigShotKickSeconds");
            // 피격 셰이크: ImpactMath.HitTrauma가 음수·NaN·무한대를 막는다(타격마다 터지기 전에 여기서).
            ImpactMath.HitTrauma(1, _settings.HitTraumaPerDoubling, _settings.HitTraumaMax);
            if (_settings.BigShotLevel < 1)
                throw new ArgumentOutOfRangeException("bigShotLevel", _settings.BigShotLevel, "bigShotLevel은 1 이상이어야 합니다.");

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
            RequireHitStop(_settings.BigShotHitStop, "bigShotHitStop");

            // 데미지 숫자: DamagePopupMath·DamagePopup.Show가 수명 0 이하·상승·배율 음수·NaN·무한대를 예외로 막는다(첫 타격에서 터지기 전에 여기서).
            RequireNonNegative(_settings.PopupScale, "popupScale");
            RequirePositive(_settings.PopupKillScale, "popupKillScale");
            RequireNonNegative(_settings.PopupKillScale * _settings.PopupScale, "popupKillScale × popupScale");
            RequirePositive(_settings.PopupLifetime, "popupLifetime");
            RequireNonNegative(_settings.PopupRise, "popupRise");
            RequireFinite(_settings.PopupOffset.x, "popupOffset.x");
            RequireFinite(_settings.PopupOffset.y, "popupOffset.y");
            RequireNonNegative(_settings.PopupJitterX, "popupJitterX");
            RequirePositive(_settings.CritPopupScale, "critPopupScale");
            RequireNonNegative(_settings.CritPopupScale * _settings.PopupScale, "critPopupScale × popupScale");
            RequireFinite(_settings.CritPopupOffset.x, "critPopupOffset.x");
            RequireFinite(_settings.CritPopupOffset.y, "critPopupOffset.y");
            RequirePositive(_settings.CritSfxPitch, "critSfxPitch");
            RequireNonNegative(_settings.CritSfxVolume, "critSfxVolume");

            // 배경 스크롤: ScrollMath.Advance가 음수·NaN·무한대 거리를 예외로 막는다(매 프레임 터지기 전에 여기서).
            RequireNonNegative(_settings.ScrollSpeed, "scrollSpeed");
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

        /// <exception cref="ArgumentOutOfRangeException">NaN·무한대</exception>
        private static void RequireFinite(float value, string field)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
                throw new ArgumentOutOfRangeException(field, value, $"{field}는 유한한 값이어야 합니다.");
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

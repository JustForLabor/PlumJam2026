using System;
using UnityEngine;

namespace Game.Craft
{
    /// <summary>블록 생성 "조건" 설정 SO. 기본값 = 2048 규칙. ToRules()는 매번 새 SpawnRules를 만든다.</summary>
    [CreateAssetMenu(menuName = "Game/Craft/SpawnRules", fileName = "SpawnRules")]
    public sealed class SpawnRulesAsset : ScriptableObject
    {
        /// <summary>타이머 생성을 켤 때의 최소 주기(초). 너무 작으면 큰 dt 한 번에 생성 루프가 많이 돈다(PR #2 리뷰).</summary>
        public const float MinTimerInterval = 0.05f;

        [Serializable]
        private struct LevelWeight
        {
            [Tooltip("생성 레벨(1 이상, 예 1 = 가장 낮은 블록)")] public int level;
            [Tooltip("가중치(0 이상, 0이면 생성 안 함). 확률 = 이 값 ÷ 전체 합(예 90·10 → 90%·10%)")] public int weight;

            public LevelWeight(int level, int weight)
            {
                this.level = level;
                this.weight = weight;
            }
        }

        [Header("생성 조건 (이 에셋 값은 전부 시작 때 1회 읽음 · 플레이 중 변경은 다음 실행부터)")]
        [Tooltip("유효 이동(스와이프로 블록이 움직임) 1회당 생성 수(개, 예 1). 0 = 이동으로는 생성 안 함")]
        [Min(0)] [SerializeField] private int perMove = 1;
        [Tooltip("타이머 생성 주기(초, 예 3). 0 = 끔. 켤 때는 0.05초 이상(아니면 CraftGridView가 예외 로그 후 꺼짐)")]
        [Min(0f)] [SerializeField] private float interval;
        [Tooltip("타이머 주기마다 생성 수(개, 예 1). interval이 0이면 쓰지 않음")]
        [Min(0)] [SerializeField] private int perTimer = 1;
        [Tooltip("적 처치 1회당 생성 수(개, 예 0 = 끔)")]
        [Min(0)] [SerializeField] private int perKill;

        [Header("생성 레벨 (가중치)")]
        [Tooltip("새 블록 레벨을 가중치로 고르는 표. 비어 있으면 안 됨. 블록을 만들 때마다 이 표로 뽑음")]
        [SerializeField] private LevelWeight[] levels = { new LevelWeight(1, 90), new LevelWeight(2, 10) };

        [Header("시작 · 가득 참 · 리필")]
        [Tooltip("라운드 시작 때 판에 깔리는 블록 수(개, 예 2)")]
        [Min(0)] [SerializeField] private int startCount = 2;
        [Tooltip("가득 찼을 때 처리. PauseSpawn = 남은 생성 버림(게임오버 아님)")]
        [SerializeField] private WhenFullPolicy whenFull = WhenFullPolicy.PauseSpawn;
        [Tooltip("발사로 그리드가 완전히 비면 즉시 생성할 수(개, 예 2, 0 = 끔). 리필 강화(RefillCount) 레벨에 따라 라운드 시작 때 늘어남(판 칸 수까지). 팀장 결정")]
        [Min(0)] [SerializeField] private int emptyRefillCount = 2;
        [Tooltip("리필 강화(RefillCount) 1레벨당 늘어나는 리필 블록 수(개, 예 1 → 2·3·4…). 리필 = min(emptyRefillCount + 레벨 × 이 값, 판 칸 수). 라운드 시작 때 읽음(10/5 T46).")]
        [Min(0)] [SerializeField] private int refillPerLevel = CraftUpgradeRules.DefaultRefillPerLevel;

        /// <summary>리필 강화 1레벨당 리필 블록 수(10/5 T46). CraftGridView가 라운드 시작 때 읽는다.</summary>
        public int RefillPerLevel => refillPerLevel;

        /// <summary>Logic 설정 복사본. 판 조건 검사(Validate)는 TileSpawner 생성 때 한다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">interval이 0보다 크고 MinTimerInterval보다 작음(보정하지 않음)</exception>
        /// <exception cref="ArgumentException">levels가 비었거나 레벨 &lt; 1·가중치 &lt; 0인 항목(몇 번째인지 메시지에 표시)</exception>
        public SpawnRules ToRules()
        {
            if (interval > 0f && interval < MinTimerInterval)
                throw new ArgumentOutOfRangeException(nameof(interval), interval,
                    $"[Craft] {name}: interval {interval}초는 너무 짧습니다. 0(끔) 또는 {MinTimerInterval}초 이상이어야 합니다.");

            if (levels == null || levels.Length == 0)
                throw new ArgumentException($"[Craft] {name}: levels가 비어 있습니다.", nameof(levels));

            var weighted = new WeightedLevel[levels.Length];
            for (int i = 0; i < levels.Length; i++)
            {
                LevelWeight entry = levels[i];
                if (entry.level < 1 || entry.weight < 0)
                    throw new ArgumentException($"[Craft] {name}: levels[{i}] = (레벨 {entry.level}, 가중치 {entry.weight}). 레벨은 1 이상, 가중치는 0 이상이어야 합니다.", nameof(levels));
                weighted[i] = new WeightedLevel(entry.level, entry.weight);
            }

            return new SpawnRules
            {
                PerMove = perMove,
                Interval = interval,
                PerTimer = perTimer,
                PerKill = perKill,
                Levels = weighted,
                StartCount = startCount,
                WhenFull = whenFull,
                EmptyRefillCount = emptyRefillCount
            };
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            // 인스펙터 입력 경계: 잘못된 값을 보정하지 않고 바로 알린다(10/4 오류 처리 원칙). 판 MaxLevel 검사는 TileSpawner 생성 때.
            try
            {
                ToRules().Validate(0);
            }
            catch (ArgumentException e)
            {
                Debug.LogException(e, this);
            }
        }
#endif
    }
}

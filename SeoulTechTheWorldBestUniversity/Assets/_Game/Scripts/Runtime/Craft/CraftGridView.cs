using System;
using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Craft
{
    /// <summary>
    /// Craft 그리드 화면. Logic(MergeGrid·TileSpawner·AmmoProvider·ComboTracker)을 소유·조립하고,
    /// Logic 이벤트를 EventManager Craft 이벤트로 바꿔 발행하며(발행은 이 컴포넌트만), 타일 뷰와 연출을 맡는다.
    /// A의 Combat에 노출하는 접점은 IAmmoSource 하나. Logic 객체는 Awake에서 만들어지므로 A는 Start 이후에만 호출한다.
    /// 스와이프: 같은 프리팹의 SwipeInput(T04)에 ISwipeArea(판 영역·칸 크기)를 주고, Swiped를 구독하며, Playing일 때만 Locked를 푼다(초기 잠금).
    /// 로컬 좌표: 셀 1유닛, 판 중심 = 이 오브젝트 원점. 영역 맞춤 스케일은 같은 오브젝트의 WorldRegionAnchor(Grid, Contain)가 처리.
    /// 머지 손맛(T23): 병합 팝·숫자 펀치는 슬라이드가 끝난 뒤, 장전 강조는 AmmoProvider.TryGetLoadedCell 칸(= 다음에 실제로 발사될 블록) 하나.
    /// </summary>
    public sealed class CraftGridView : MonoBehaviour, IAmmoSource, ISwipeArea
    {
        [Header("설정 SO")]
        [SerializeField] private BoardRulesAsset boardRules;
        [SerializeField] private SpawnRulesAsset spawnRules;
        [SerializeField] private MergeRuleAsset mergeRule;

        [Header("연결")]
        [Tooltip("A의 PowerFormula(IPowerFormula). 블록 숫자 = 위력")]
        [SerializeField] private InterfaceRef<IPowerFormula> powerFormula;
        [SerializeField] private TileView tilePrefab;
        [Tooltip("타일 부모(ShakeRoot 아래 Tiles)")]
        [SerializeField] private Transform tilesRoot;
        [Tooltip("같은 프리팹의 SwipeInput(T04). Swiped를 구독하고 Locked를 관리한다")]
        [SerializeField] private SwipeInput swipeInput;

        [Header("튜닝 (SO 아님)")]
        [SerializeField] private AmmoConsumeRule ammoRule = AmmoConsumeRule.Highest;
        [Tooltip("콤보 유지 시간(초). 10/3 결정 2.0")]
        [Min(0.01f)] [SerializeField] private float comboWindow = 2f;
        [Tooltip("System.Random 시드. 0이면 무작위")]
        [SerializeField] private int seed;
        [Tooltip("슬라이드 시간(초)")]
        [Min(0f)] [SerializeField] private float moveDuration = 0.12f;
        [Tooltip("생성·병합 팝(병합은 숫자 펀치 포함) 시간(초). 슬라이드가 끝난 뒤 재생")]
        [Min(0f)] [SerializeField] private float popDuration = 0.1f;

        [Header("개인 씬 전용")]
        [Tooltip("켜면 StateChanged 없이 Playing으로 취급하고 Start에서 라운드를 시작한다. 통합 씬에서는 끈다.")]
        [SerializeField] private bool standalonePlay;

        private IPowerFormula _formula;
        private MergeGrid _grid;
        private TileSpawner _spawner;
        private AmmoProvider _ammo;
        private ComboTracker _combo;

        private TileView[] _views;
        private readonly Stack<TileView> _pool = new Stack<TileView>();
        private readonly List<TileView> _releaseAfterSlide = new List<TileView>();
        private bool[] _spawnedCells;
        private bool[] _mergedCells;

        private TileView[] _slideNext;
        private bool[] _slideMoved;

        private bool _playing;
        private bool _standaloneStarted;
        private bool _suppressSync;
        private bool _syncPending;
        private float _slideRemaining;

        /// <summary>다음에 소모될 레벨(빈 그리드 0). Craft 내부·A의 디버그용. HUD는 LoadedLevelChanged 이벤트를 쓴다.</summary>
        /// <exception cref="InvalidOperationException">초기화 전(Awake 전·검증 실패)</exception>
        public int LoadedLevel
        {
            get
            {
                RequireInitialized();
                return _ammo.LoadedLevel;
            }
        }

        /// <summary>슬라이드 연출 중인지.</summary>
        public bool IsAnimating => _slideRemaining > 0f;

        /// <summary>앵커 스케일을 반영한 월드 셀 크기(로컬 셀 = 1유닛). ISwipeArea: SwipeInput의 최소 거리 기준.</summary>
        public float CellWorldSize => transform.lossyScale.x;

        // ── 초기화 ────────────────────────────────────────────

        private void Awake()
        {
            // 초기 잠금: Playing이 확인될 때까지 스와이프를 받지 않는다. 검증에 실패해도 잠긴 채로 남는다.
            if (swipeInput != null)
                swipeInput.Locked = true;

            if (!ValidateReferences())
            {
                enabled = false;
                return;
            }

            BoardRules rules;
            SpawnRules spawn;
            IMergeRule merge;
            try
            {
                rules = boardRules.ToRules();
                spawn = spawnRules.ToRules();
                merge = mergeRule.Create();
                if (merge == null)
                    throw new ArgumentException($"[Craft] {mergeRule.name}.Create()가 null입니다.", nameof(mergeRule));
            }
            catch (ArgumentException e)
            {
                // 설정 SO 입력 경계: 잘못된 값이면 로그를 남기고 꺼진다.
                Debug.LogException(e, this);
                enabled = false;
                return;
            }

            var rng = new System.Random(seed != 0 ? seed : Environment.TickCount);
            try
            {
                _grid = new MergeGrid(rules, merge);
                _spawner = new TileSpawner(_grid, spawn, rng);
                _ammo = new AmmoProvider(_grid, rng, ammoRule);
                _combo = new ComboTracker(_grid, comboWindow);
            }
            catch (ArgumentException e)
            {
                Debug.LogException(e, this);
                enabled = false;
                return;
            }

            int cellCount = _grid.Width * _grid.Height;
            _views = new TileView[cellCount];
            _slideNext = new TileView[cellCount];
            _slideMoved = new bool[cellCount];
            _spawnedCells = new bool[cellCount];
            _mergedCells = new bool[cellCount];
            Prewarm(cellCount);

            _grid.Changed += OnGridChanged;
            _grid.Merged += OnGridMerged;
            _spawner.Spawned += OnTileSpawned;
            _ammo.LoadedLevelChanged += OnLoadedLevelChanged;
            _combo.ComboChanged += OnComboChanged;
        }

        private bool ValidateReferences()
        {
            bool ok = true;
            if (boardRules == null) { Debug.LogError("[Craft] CraftGridView: boardRules가 비어 있습니다.", this); ok = false; }
            if (spawnRules == null) { Debug.LogError("[Craft] CraftGridView: spawnRules가 비어 있습니다.", this); ok = false; }
            if (mergeRule == null) { Debug.LogError("[Craft] CraftGridView: mergeRule이 비어 있습니다.", this); ok = false; }
            if (tilePrefab == null) { Debug.LogError("[Craft] CraftGridView: tilePrefab이 비어 있습니다.", this); ok = false; }
            if (tilesRoot == null) { Debug.LogError("[Craft] CraftGridView: tilesRoot가 비어 있습니다.", this); ok = false; }
            if (swipeInput == null) { Debug.LogError("[Craft] CraftGridView: swipeInput이 비어 있습니다.", this); ok = false; }

            _formula = powerFormula.Value;
            if (_formula == null) { Debug.LogError("[Craft] CraftGridView: powerFormula(IPowerFormula)가 비어 있습니다.", this); ok = false; }
            return ok;
        }

        /// <exception cref="InvalidOperationException">Awake 전이거나 Awake 검증에 실패해 Logic이 없음</exception>
        private void RequireInitialized()
        {
            if (_grid == null)
                throw new InvalidOperationException(
                    $"[Craft] CraftGridView({name})가 초기화되지 않았습니다. Awake 전 호출이거나 Awake 검증 실패(콘솔의 [Craft] 에러 참고)입니다.");
        }

        private void OnEnable()
        {
            // Awake 검증에 실패해 꺼진 뒤 누가 다시 켠 경우: 조용히 넘기지 않고 드러낸다(10/4 오류 처리 원칙).
            RequireInitialized();
            EventManager.RoundStarted += OnRoundStarted;
            EventManager.StateChanged += OnStateChanged;
            EventManager.EnemyKilled += OnEnemyKilled;
            swipeInput.Swiped += HandleSwipe;

            // 게임 도중 다시 켜지면 꺼져 있던 동안의 StateChanged를 못 받았으므로 현재 상태를 한 번 읽는다(10/3 결정, Combat과 같은 방식).
            // 씬 시작 때는 GameManager가 아직 Boot라 false이고 이후 StateChanged로 갱신된다. 개인 씬(standalonePlay)은 Start 이후 Playing 취급.
            GameManager manager = GameManager.Instance;
            SetPlaying(standalonePlay ? _standaloneStarted : manager != null && manager.State == GameState.Playing);
        }

        private void OnDisable()
        {
            EventManager.RoundStarted -= OnRoundStarted;
            EventManager.StateChanged -= OnStateChanged;
            EventManager.EnemyKilled -= OnEnemyKilled;
            // 씬 종료 때는 SwipeInput이 먼저 파괴됐을 수 있다.
            if (swipeInput != null)
                swipeInput.Swiped -= HandleSwipe;
            SetPlaying(false);
        }

        private void Start()
        {
            if (!standalonePlay || _grid == null)
                return;
            _standaloneStarted = true;
            SetPlaying(true);
            OnRoundStarted();
        }

        /// <summary>Playing 여부를 바꾸고 스와이프 잠금을 맞춘다(Playing일 때만 입력).</summary>
        private void SetPlaying(bool playing)
        {
            _playing = playing;
            if (swipeInput != null)
                swipeInput.Locked = !playing;
        }

        private void OnDestroy()
        {
            if (_grid == null)
                return;
            _grid.Changed -= OnGridChanged;
            _grid.Merged -= OnGridMerged;
            _spawner.Spawned -= OnTileSpawned;
            _ammo.LoadedLevelChanged -= OnLoadedLevelChanged;
            _combo.ComboChanged -= OnComboChanged;
            _ammo.Dispose();
            _combo.Dispose();
        }

        // ── IAmmoSource ───────────────────────────────────────

        /// <summary>A의 Combat이 호출(Start 이후). 빈 그리드 → false. 성공하면 그리드가 완전히 비었을 때 즉시 리필.</summary>
        /// <exception cref="InvalidOperationException">초기화 전(Awake 전·검증 실패)</exception>
        public bool TryConsume(out int level)
        {
            RequireInitialized();
            if (!_ammo.TryConsume(out level))
                return false;

            _spawner.OnTileTaken();
            return true;
        }

        /// <summary>ISwipeArea: 월드 좌표가 판 영역 안인지(경계 포함).</summary>
        /// <exception cref="InvalidOperationException">초기화 전(Awake 전·검증 실패)</exception>
        public bool ContainsWorldPoint(Vector2 world)
        {
            RequireInitialized();
            Vector3 local = transform.InverseTransformPoint(world);
            return Mathf.Abs(local.x) <= _grid.Width * 0.5f && Mathf.Abs(local.y) <= _grid.Height * 0.5f;
        }

        // ── 게임 이벤트 ───────────────────────────────────────

        private void OnRoundStarted()
        {
            if (_grid == null)
                return;

            FinishSlide();
            _grid.Clear();
            _spawner.Reset();
            _combo.Reset();
            _spawner.FillStart();
            // 10/3 결정: HUD 초기값용으로 값 변화와 관계없이 항상 발행
            EventManager.RaiseLoadedLevelChanged(_ammo.LoadedLevel);
        }

        private void OnStateChanged(GameState from, GameState to) => SetPlaying(to == GameState.Playing);

        private void OnEnemyKilled(Vector3 position, int reward, bool isBoss) => _spawner?.OnEnemyKilled();

        private void Update()
        {
            if (_slideRemaining > 0f)
            {
                _slideRemaining -= Time.deltaTime;
                if (_slideRemaining <= 0f)
                    FinishSlide();
            }

            if (!_playing)
                return;
            float dt = Time.deltaTime;
            _spawner.Tick(dt);
            _combo.Tick(dt);
        }

        // ── 이동 ──────────────────────────────────────────────

        /// <summary>
        /// 스와이프 1회 처리(SwipeInput.Swiped 구독). Playing이 아니면 무시. 연출 중이면 진행 중 연출을 즉시 끝내고 바로 처리(10/3 결정).
        /// </summary>
        private void HandleSwipe(Direction dir)
        {
            if (!_playing || _grid == null)
                return;

            FinishSlide();

            _suppressSync = true;
            bool moved;
            try
            {
                moved = _grid.TryMove(dir);
                if (moved)
                    _spawner.OnMoved();
            }
            finally
            {
                _suppressSync = false;
            }

            if (moved)
                BeginSlide(_grid.LastMoves);
            else if (_syncPending)
                SyncViews();
        }

        private void BeginSlide(IReadOnlyList<TileMove> moves)
        {
            int count = _views.Length;
            TileView[] next = _slideNext;
            bool[] moved = _slideMoved;
            Array.Clear(next, 0, count);
            Array.Clear(moved, 0, count);

            for (int i = 0; i < moves.Count; i++)
            {
                TileMove move = moves[i];
                int from = IndexOf(move.From);
                int to = IndexOf(move.To);
                TileView view = _views[from];
                if (view == null)
                    continue;

                moved[from] = true;
                view.PlayMove(LocalPosition(move.To), moveDuration);
                if (next[to] == null)
                    next[to] = view;
                else
                    _releaseAfterSlide.Add(view); // 병합의 두 번째 블록: 도착하면 사라짐
            }

            for (int i = 0; i < count; i++)
            {
                if (!moved[i] && _views[i] != null)
                    next[i] = _views[i];
            }

            // 두 버퍼를 맞바꿔 재사용한다(이동마다 배열을 새로 만들지 않음).
            _slideNext = _views;
            _views = next;
            _slideRemaining = moveDuration;
            _syncPending = true;
            // 슬라이드 시작부터 실제 장전 블록(이동 뒤 칸 기준)을 강조한다. 이번 이동으로 생긴 블록이면 뷰가 생기는 슬라이드 끝에 켜진다.
            RefreshLoadedHighlight();
            if (moveDuration <= 0f)
                FinishSlide();
        }

        /// <summary>슬라이드를 끝내고(진행 중이면 최종 위치로 맞춤) 그리드 최종 상태로 뷰를 맞춘다. 생성·병합 팝은 여기서 재생.</summary>
        private void FinishSlide()
        {
            if (_views == null)
                return;

            bool wasSliding = _slideRemaining > 0f || _releaseAfterSlide.Count > 0;
            _slideRemaining = 0f;

            if (wasSliding)
            {
                for (int i = 0; i < _views.Length; i++)
                {
                    if (_views[i] != null)
                        _views[i].PlayMove(LocalPosition(CellOf(i)), 0f);
                }
                for (int i = 0; i < _releaseAfterSlide.Count; i++)
                    Release(_releaseAfterSlide[i]);
                _releaseAfterSlide.Clear();
            }

            if (_syncPending)
                SyncViews();
        }

        // ── Logic 이벤트 → 뷰·EventManager ────────────────────

        private void OnGridChanged()
        {
            // 이동 처리 중이거나 슬라이드 중이면 끝난 뒤 한 번에 맞춘다(발사로 빠진 블록도 그때 제거).
            if (_suppressSync || IsAnimating)
                _syncPending = true;
            else
                SyncViews();
        }

        private void OnGridMerged(Cell cell, int level)
        {
            _mergedCells[IndexOf(cell)] = true;
            EventManager.RaiseMerged(level);
        }

        private void OnTileSpawned(Cell cell, TileData tile)
        {
            int index = IndexOf(cell);
            // TryPlace가 Changed를 먼저 발행하므로, 이미 맞춘 뷰가 있으면 여기서 생성 연출을 건다(시작 채움·리필·타이머·처치 생성).
            TileView view = _views[index];
            if (!_suppressSync && !IsAnimating && !_syncPending && view != null)
                view.PlaySpawn(popDuration);
            else
                _spawnedCells[index] = true;
        }

        private void OnLoadedLevelChanged(int level) => EventManager.RaiseLoadedLevelChanged(level);

        private void OnComboChanged(int combo) => EventManager.RaiseComboChanged(combo);

        /// <summary>그리드 상태를 기준으로 뷰를 맞춘다. 새 블록은 생성 연출, 병합 결과는 팝(+숫자 펀치), 마지막에 장전 강조.</summary>
        private void SyncViews()
        {
            _syncPending = false;
            for (int i = 0; i < _views.Length; i++)
            {
                Cell cell = CellOf(i);
                TileData tile = _grid.GetTile(cell);
                TileView view = _views[i];

                if (tile.IsEmpty)
                {
                    if (view != null)
                    {
                        Release(view);
                        _views[i] = null;
                    }
                }
                else if (view == null)
                {
                    view = Get();
                    view.PlayMove(LocalPosition(cell), 0f);
                    view.SetTile(tile);
                    view.PlaySpawn(_spawnedCells[i] ? popDuration : 0f);
                    _views[i] = view;
                }
                else if (view.Tile != tile)
                {
                    view.SetTile(tile);
                    if (_mergedCells[i])
                        view.PlayMergePop(popDuration);
                }

                _spawnedCells[i] = false;
                _mergedCells[i] = false;
            }

            RefreshLoadedHighlight();
        }

        /// <summary>
        /// 장전 강조: AmmoProvider가 다음 TryConsume에서 꺼낼 칸(동률이면 AmmoProvider가 미리 고른 칸)의 뷰 하나만 켠다.
        /// 빈 그리드거나 그 칸에 아직 뷰가 없으면(이번 이동으로 생긴 블록, 슬라이드 끝에 생김) 하나도 켜지 않는다.
        /// 보이는 뷰(_views·슬라이드 뒤 사라질 병합 블록)를 모두 다시 정하므로 강조는 항상 0~1개.
        /// </summary>
        private void RefreshLoadedHighlight()
        {
            int loaded = _ammo.TryGetLoadedCell(out Cell cell) ? IndexOf(cell) : -1;
            for (int i = 0; i < _views.Length; i++)
            {
                if (_views[i] != null)
                    _views[i].SetLoaded(i == loaded);
            }
            for (int i = 0; i < _releaseAfterSlide.Count; i++)
                _releaseAfterSlide[i].SetLoaded(false);
        }

        // ── 타일 풀 ───────────────────────────────────────────

        private void Prewarm(int count)
        {
            for (int i = 0; i < count; i++)
            {
                TileView view = Instantiate(tilePrefab, tilesRoot, false);
                view.gameObject.SetActive(false);
                view.Bind(_formula);
                _pool.Push(view);
            }
        }

        private TileView Get()
        {
            TileView view;
            if (_pool.Count > 0)
            {
                view = _pool.Pop();
            }
            else
            {
                view = Instantiate(tilePrefab, tilesRoot, false);
                view.gameObject.SetActive(false);
                view.Bind(_formula);
            }

            view.gameObject.SetActive(true);
            return view;
        }

        /// <summary>풀로 돌려준다. 비활성(OnDisable)에서 크기 연출이 원래대로 돌아가고, 장전 강조는 여기서 끈다(다시 꺼낼 때 남지 않게).</summary>
        private void Release(TileView view)
        {
            view.SetLoaded(false);
            view.gameObject.SetActive(false);
            _pool.Push(view);
        }

        // ── 좌표 ──────────────────────────────────────────────

        private int IndexOf(Cell cell) => cell.Y * _grid.Width + cell.X;

        private Cell CellOf(int index) => new Cell(index % _grid.Width, index / _grid.Width);

        /// <summary>셀 중심의 로컬 좌표(셀 1유닛, 판 중심 = 원점).</summary>
        private Vector3 LocalPosition(Cell cell) =>
            new Vector3(cell.X - (_grid.Width - 1) * 0.5f, cell.Y - (_grid.Height - 1) * 0.5f, 0f);
    }
}

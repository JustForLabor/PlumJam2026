using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// 패배 연출(10/29 피드백). Turret 프리팹 루트에 붙인다. Playing → GameOver가 되면:
    ///   ① 검은 막(월드, 정렬 레이어 위)이 화면을 덮고 포대 스프라이트(pieces)만 그 위에 남긴다.
    ///   ② 포대가 점점 세게 떨린다(DefeatTimeline.ShakeAmplitude).
    ///   ③ 포대 스프라이트를 slices × slices 조각으로 나눠 사방으로 흩고 사라지게 한다(DefeatShattered 발행: 소리·셰이크는 Feedback).
    ///   ④ 잠시 쉰 뒤 DefeatPresentationFinished를 발행한다 → UIScreenRouter가 결과 화면을 띄운다.
    /// 시간은 unscaled. 라운드 시작·메뉴에서 원래대로 되돌린다. 검은 막·조각은 실행 중에 만들어 재사용한다(프리팹에 저장 안 함).
    /// </summary>
    public sealed class TurretDefeatEffect : MonoBehaviour
    {
        [Tooltip("남기고 깨뜨릴 포대 스프라이트(Barrel·Core)")]
        [SerializeField] private SpriteRenderer[] pieces;
        [Tooltip("떨릴 오브젝트(Barrel. Core는 자식이라 같이 떨림)")]
        [SerializeField] private Transform shakeRoot;

        [Header("정렬")]
        [Tooltip("검은 막·포대·조각을 그릴 정렬 레이어(월드에서 가장 위)")]
        [SerializeField] private string sortingLayer = "UI";
        [SerializeField] private int blackoutOrder = 100;
        [Tooltip("포대·조각 정렬 순서(원래 순서 차이는 유지하고 이 값을 더함)")]
        [SerializeField] private int pieceOrderOffset = 110;

        [Header("시간(초, unscaled)")]
        [Min(0.01f)] [SerializeField] private float blackoutFadeSeconds = 0.15f;
        [Min(0.01f)] [SerializeField] private float shakeSeconds = 0.8f;
        [Min(0.01f)] [SerializeField] private float shatterSeconds = 0.6f;
        [Min(0f)] [SerializeField] private float holdSeconds = 0.3f;

        [Header("모양")]
        [Tooltip("떨림 최대 진폭(월드 유닛)")]
        [Min(0f)] [SerializeField] private float maxShake = 0.12f;
        [Tooltip("스프라이트 한 변을 몇 조각으로 나눌지")]
        [Range(2, 8)] [SerializeField] private int slices = 4;
        [Tooltip("조각이 날아가는 거리(월드 유닛)")]
        [Min(0f)] [SerializeField] private float shardDistance = 2.2f;
        [Tooltip("조각 회전 속도(도/초)")]
        [SerializeField] private float shardSpin = 540f;

        private DefeatTimeline timeline;
        private SpriteRenderer blackout;
        private Transform shardRoot;
        private readonly List<Shard> shards = new List<Shard>();
        private int[] originalLayers;
        private int[] originalOrders;
        private Vector3 shakeRest;
        private bool running, shattered, finished;
        private float elapsed;
        private readonly System.Random rng = new System.Random(29);   // 조각 방향·회전 흩뜨림(매 판 같은 모양이어도 무방)

        private sealed class Shard
        {
            public SpriteRenderer Renderer;
            public Vector3 Start;
            public Vector3 Direction;
            public Quaternion StartRotation;
            public float Spin;
            public Color Color;
        }

        private void Awake()
        {
            if (pieces == null || pieces.Length == 0 || shakeRoot == null || System.Array.Exists(pieces, p => p == null || p.sprite == null))
            {
                Debug.LogError("[Combat] TurretDefeatEffect: pieces(스프라이트가 있는 SpriteRenderer)·shakeRoot를 연결하세요.", this);
                enabled = false;
                return;
            }
            // 잘못된 시간 값은 숨기지 않고 예외로 드러낸다(인스펙터 Min이 막지만 YAML 직접 수정 대비).
            timeline = new DefeatTimeline(shakeSeconds, shatterSeconds, holdSeconds);
            originalLayers = new int[pieces.Length];
            originalOrders = new int[pieces.Length];
            for (int i = 0; i < pieces.Length; i++) { originalLayers[i] = pieces[i].sortingLayerID; originalOrders[i] = pieces[i].sortingOrder; }
            shakeRest = shakeRoot.localPosition;
        }

        private void OnEnable()
        {
            if (timeline == null) return;
            EventManager.StateChanged += OnStateChanged;
            EventManager.RoundStarted += ResetVisuals;
        }

        private void OnDisable()
        {
            EventManager.StateChanged -= OnStateChanged;
            EventManager.RoundStarted -= ResetVisuals;
            if (timeline != null) ResetVisuals();
        }

        private void OnDestroy()
        {
            if (blackout != null) Destroy(blackout.gameObject);
            if (shardRoot != null) Destroy(shardRoot.gameObject);
        }

        private void OnStateChanged(GameState from, GameState to)
        {
            if (to == GameState.GameOver && from == GameState.Playing) Begin();
            else if (to == GameState.Menu) ResetVisuals();
        }

        private void Begin()
        {
            ResetVisuals();
            EnsureBlackout();
            int layer = SortingLayer.NameToID(sortingLayer);
            blackout.sortingLayerID = layer;
            blackout.sortingOrder = blackoutOrder;
            blackout.color = new Color(0f, 0f, 0f, 0f);
            blackout.gameObject.SetActive(true);
            for (int i = 0; i < pieces.Length; i++) { pieces[i].sortingLayerID = layer; pieces[i].sortingOrder = pieceOrderOffset + originalOrders[i]; }
            elapsed = 0f;
            running = true;
        }

        private void Update()
        {
            if (!running) return;
            elapsed += Time.unscaledDeltaTime;
            blackout.color = new Color(0f, 0f, 0f, Mathf.Clamp01(elapsed / blackoutFadeSeconds));

            DefeatPhase phase = timeline.PhaseAt(elapsed);
            if (phase == DefeatPhase.Shake)
            {
                float amplitude = timeline.ShakeAmplitude(elapsed, maxShake);
                Vector2 jitter = Random.insideUnitCircle * amplitude;
                shakeRoot.localPosition = shakeRest + new Vector3(jitter.x, jitter.y, 0f);
                return;
            }

            if (!shattered) Shatter();
            float p = timeline.ShatterProgress(elapsed);
            float eased = 1f - (1f - p) * (1f - p);
            float alpha = p < 0.5f ? 1f : 1f - (p - 0.5f) * 2f;
            foreach (Shard shard in shards)
            {
                if (!shard.Renderer.gameObject.activeSelf) continue;
                Transform t = shard.Renderer.transform;
                t.position = shard.Start + shard.Direction * (shardDistance * eased);
                t.rotation = shard.StartRotation * Quaternion.Euler(0f, 0f, shard.Spin * p);
                shard.Renderer.color = new Color(shard.Color.r, shard.Color.g, shard.Color.b, shard.Color.a * alpha);
            }

            if (phase == DefeatPhase.Done && !finished)
            {
                finished = true;
                EventManager.RaiseDefeatPresentationFinished();
            }
        }

        // 원래 스프라이트를 끄고 같은 자리에 조각을 놓는다. 조각은 처음 한 번 만들어 재사용한다.
        private void Shatter()
        {
            shattered = true;
            shakeRoot.localPosition = shakeRest;
            if (shards.Count == 0) BuildShards();
            Vector3 center = shakeRoot.position;
            int k = 0;
            for (int i = 0; i < pieces.Length; i++)
            {
                SpriteRenderer source = pieces[i];
                Sprite sprite = source.sprite;
                Rect rect = sprite.textureRect;
                float cellW = rect.width / slices, cellH = rect.height / slices;
                for (int y = 0; y < slices; y++)
                for (int x = 0; x < slices; x++, k++)
                {
                    Shard shard = shards[k];
                    // 스프라이트 피벗 기준 조각 중심(픽셀) → 원래 렌더러의 월드 좌표.
                    Vector2 localPixels = new Vector2(rect.x + (x + 0.5f) * cellW, rect.y + (y + 0.5f) * cellH) - (rect.position + sprite.pivot);
                    Vector3 start = source.transform.TransformPoint(localPixels / sprite.pixelsPerUnit);
                    Vector3 away = start - center;
                    if (away.sqrMagnitude < 1e-6f) away = Random.insideUnitCircle;
                    away.z = 0f;
                    shard.Start = start;
                    shard.Direction = away.normalized * (0.6f + (float)rng.NextDouble() * 0.8f);
                    shard.Spin = shardSpin * ((float)rng.NextDouble() * 2f - 1f);
                    shard.Color = source.color;
                    Transform t = shard.Renderer.transform;
                    t.position = start;
                    t.rotation = source.transform.rotation;
                    shard.StartRotation = source.transform.rotation;
                    t.localScale = source.transform.lossyScale;
                    shard.Renderer.sortingLayerID = source.sortingLayerID;
                    shard.Renderer.sortingOrder = source.sortingOrder;
                    shard.Renderer.color = source.color;
                    shard.Renderer.gameObject.SetActive(true);
                }
                source.enabled = false;
            }
            EventManager.RaiseDefeatShattered(center);
        }

        private void BuildShards()
        {
            if (shardRoot == null)
            {
                shardRoot = new GameObject("DefeatShards").transform;
                shardRoot.SetParent(transform, false);
            }
            foreach (SpriteRenderer source in pieces)
            {
                Sprite sprite = source.sprite;
                Rect rect = sprite.textureRect;
                float cellW = rect.width / slices, cellH = rect.height / slices;
                for (int y = 0; y < slices; y++)
                for (int x = 0; x < slices; x++)
                {
                    var piece = Sprite.Create(sprite.texture, new Rect(rect.x + x * cellW, rect.y + y * cellH, cellW, cellH),
                        new Vector2(0.5f, 0.5f), sprite.pixelsPerUnit);
                    var go = new GameObject($"Shard {source.name} {x},{y}");
                    go.transform.SetParent(shardRoot, false);
                    var renderer = go.AddComponent<SpriteRenderer>();
                    renderer.sprite = piece;
                    go.SetActive(false);
                    shards.Add(new Shard { Renderer = renderer });
                }
            }
        }

        private void EnsureBlackout()
        {
            if (blackout != null) return;
            // 1유닛 흰 사각형을 아주 크게 늘려 화면 전체를 덮는다(카메라·화면비와 무관).
            var sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, Texture2D.whiteTexture.width, Texture2D.whiteTexture.height),
                new Vector2(0.5f, 0.5f), Texture2D.whiteTexture.width);
            var go = new GameObject("DefeatBlackout");
            go.transform.SetParent(transform, false);
            go.transform.localScale = new Vector3(500f, 500f, 1f);
            blackout = go.AddComponent<SpriteRenderer>();
            blackout.sprite = sprite;
            go.SetActive(false);
        }

        private void ResetVisuals()
        {
            running = shattered = finished = false;
            elapsed = 0f;
            if (shakeRoot != null) shakeRoot.localPosition = shakeRest;
            if (blackout != null) blackout.gameObject.SetActive(false);
            foreach (Shard shard in shards) shard.Renderer.gameObject.SetActive(false);
            if (pieces == null || originalLayers == null) return;
            for (int i = 0; i < pieces.Length; i++)
            {
                pieces[i].enabled = true;
                pieces[i].sortingLayerID = originalLayers[i];
                pieces[i].sortingOrder = originalOrders[i];
            }
        }
    }
}

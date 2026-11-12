using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Game.Common;
using Game.Core;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// 전투 파티클 연출(T24, 공개 멤버 없음, 이벤트 발행 없음). 적 이벤트를 받아 종류별 풀에서 VfxEffect를 꺼내 그 자리에서 재생한다.
    ///   EnemyHit(position, damage, hpLeft): hpLeft &gt; 0이면 피격 효과. hpLeft = 0(처치 타격)은 건너뛴다.
    ///     바로 뒤에 오는 EnemyKilled가 사망 효과를 내므로 같은 자리에 두 효과가 겹치지 않게 한다(10/4 결정).
    ///     damage &lt; 1·hpLeft &lt; 0은 발행 쪽(Enemies) 버그라 ArgumentOutOfRangeException(CombatVfxRules.ShowsHitEffect).
    ///   EnemyKilled(position, reward, isBoss): 보스면 보스 사망 효과, 아니면 사망 효과.
    ///   Fired(power, level): 총구 섬광을 IPlayfield.TurretPosition + muzzleOffset에서(T25, 10/4 A 결정: 위치는 Combat).
    ///   MissileDiscarded(power): 대기 자리가 가득 차 버려진 미사일의 소멸 효과를 FireController.WaitingPosition에서(T25).
    ///   RoundStarted·StateChanged(→Menu): 재생 중인 효과를 모두 풀에 돌려준다(Finished 구독 해제 포함).
    /// 재생: 종류별 재생 중 수가 maxActive 이상이면 그 효과는 생략한다(설계상 동시 재생 상한이지 오류가 아니다).
    ///   아니면 풀 Get(위치, 회전 없음) → Finished 구독 → Play. Finished가 오면 구독 해제 후 풀에 반환한다.
    /// 파티클은 scaled 시간이라 히트스톱·일시정지 때 같이 멈춘다(VfxEffect가 설정을 검증). GameOver에서는 재생 중인 효과가 끝까지 재생된 뒤 돌아온다.
    /// 정렬·색·모양은 프리팹 몫이고, 소리·셰이크·데미지 숫자·히트스톱은 Feedback 몫이라 하지 않는다.
    /// 프리팹 연결 누락은 LogError 후 꺼지고, 풀 수 범위 오류는 꺼진 뒤 InvalidOperationException.
    /// 검증 실패로 꺼진 뒤 다시 켜지면 OnEnable이 InvalidOperationException을 낸다.
    /// </summary>
    public sealed class CombatVfxDirector : MonoBehaviour
    {
        [Header("효과 프리팹(VfxEffect + ParticleSystem)")]
        [Tooltip("적 피격. 처치 타격(남은 HP 0)에는 내지 않는다.")]
        [SerializeField] private VfxEffect hitPrefab;

        [Tooltip("일반 적 사망.")]
        [SerializeField] private VfxEffect deathPrefab;

        [Tooltip("보스 사망.")]
        [SerializeField] private VfxEffect bossDeathPrefab;

        [Tooltip("총구 섬광(발사 순간).")]
        [SerializeField] private VfxEffect muzzlePrefab;

        [Tooltip("대기 미사일 소멸(대기 자리가 가득 차 위력이 작은 미사일이 버려질 때).")]
        [SerializeField] private VfxEffect discardPrefab;

        [Header("위치")]
        [Tooltip("PlayfieldBounds(B). 총구 섬광 위치 = TurretPosition + muzzleOffset")]
        [SerializeField] private InterfaceRef<IPlayfield> playfield;

        [Tooltip("소멸 효과 위치 = FireController.WaitingPosition")]
        [SerializeField] private FireController fire;

        [Tooltip("총구 섬광 오프셋(월드 유닛). 포대 스프라이트 위 끝 근처.")]
        [SerializeField] private Vector2 muzzleOffset = new Vector2(0f, 0.5f);

        [Tooltip("선택. 효과 풀과 재생 중인 효과의 부모. 효과가 따라 움직이지 않게 움직이지 않고 스케일 1인 오브젝트에 둔다. 비우면 이 오브젝트")]
        [SerializeField] private Transform poolRoot;

        [Header("피해에 따른 크기(10/29 피드백)")]
        [Tooltip("피해가 2배가 될 때마다 피격·사망 효과 크기에 더하는 배율(0 = 항상 1배). 크기 = clamp(1 + 이 값 × log2(피해), 1, maxEffectScale)")]
        [Min(0f)] [SerializeField] private float effectScalePerDoubling = 0.12f;

        [Tooltip("피격·사망 효과 크기 상한(배, 1 이상)")]
        [Min(1f)] [SerializeField] private float maxEffectScale = 2.2f;

        [Header("풀 수(10/4 A 승인)")]
        [Tooltip("피격 효과를 Awake에서 미리 만들 수(0~256, hitMaxActive 이하).")]
        [SerializeField] private int hitPrewarm = 16;

        [Tooltip("피격 효과 동시 재생 상한(1 이상). 넘치면 그 효과는 생략한다.")]
        [SerializeField] private int hitMaxActive = 32;

        [Tooltip("사망 효과를 Awake에서 미리 만들 수(0~256, deathMaxActive 이하).")]
        [SerializeField] private int deathPrewarm = 8;

        [Tooltip("사망 효과 동시 재생 상한(1 이상). 넘치면 그 효과는 생략한다.")]
        [SerializeField] private int deathMaxActive = 16;

        [Tooltip("보스 사망 효과를 Awake에서 미리 만들 수(0~256, bossDeathMaxActive 이하).")]
        [SerializeField] private int bossDeathPrewarm = 1;

        [Tooltip("보스 사망 효과 동시 재생 상한(1 이상). 넘치면 그 효과는 생략한다.")]
        [SerializeField] private int bossDeathMaxActive = 2;

        [Tooltip("총구 섬광을 Awake에서 미리 만들 수(0~256, muzzleMaxActive 이하).")]
        [SerializeField] private int muzzlePrewarm = 4;

        [Tooltip("총구 섬광 동시 재생 상한(1 이상). 넘치면 그 효과는 생략한다.")]
        [SerializeField] private int muzzleMaxActive = 8;

        [Tooltip("소멸 효과를 Awake에서 미리 만들 수(0~256, discardMaxActive 이하).")]
        [SerializeField] private int discardPrewarm = 2;

        [Tooltip("소멸 효과 동시 재생 상한(1 이상). 넘치면 그 효과는 생략한다.")]
        [SerializeField] private int discardMaxActive = 4;

        private Channel hit;
        private Channel death;
        private Channel bossDeath;
        private Channel muzzle;
        private Channel discard;
        private IPlayfield field;
        private bool initialized;  // Awake 연결·풀 수 검증을 통과해 풀을 만들었는지
        private int killingDamage; // 바로 뒤 EnemyKilled의 사망 효과 크기용(처치 타격 피해, 없으면 0)

        private void Awake()
        {
            field = playfield.Value;
            bool ok = Require(hitPrefab != null, "hitPrefab")
                      & Require(deathPrefab != null, "deathPrefab")
                      & Require(bossDeathPrefab != null, "bossDeathPrefab")
                      & Require(muzzlePrefab != null, "muzzlePrefab")
                      & Require(discardPrefab != null, "discardPrefab")
                      & Require(field != null, "playfield")
                      & Require(fire != null, "fire");
            if (!ok)
            {
                enabled = false;
                return;
            }

            // 풀을 하나라도 만들기 전에 모두 검사한다(실패하면 아무 풀도 없이 꺼진 상태).
            RequireLimits("hit", hitPrewarm, hitMaxActive);
            RequireLimits("death", deathPrewarm, deathMaxActive);
            RequireLimits("bossDeath", bossDeathPrewarm, bossDeathMaxActive);
            RequireLimits("muzzle", muzzlePrewarm, muzzleMaxActive);
            RequireLimits("discard", discardPrewarm, discardMaxActive);

            Transform parent = poolRoot != null ? poolRoot : transform;
            hit = new Channel("피격", hitPrefab, parent, hitPrewarm, hitMaxActive);
            death = new Channel("사망", deathPrefab, parent, deathPrewarm, deathMaxActive);
            bossDeath = new Channel("보스 사망", bossDeathPrefab, parent, bossDeathPrewarm, bossDeathMaxActive);
            muzzle = new Channel("총구 섬광", muzzlePrefab, parent, muzzlePrewarm, muzzleMaxActive);
            discard = new Channel("소멸", discardPrefab, parent, discardPrewarm, discardMaxActive);
            initialized = true;
        }

        // 에디터에서 잘못 입력한 값을 바로 범위 안으로 돌린다. 런타임에는 Awake가 검사해 예외로 알린다.
        private void OnValidate()
        {
            CombatVfxRules.ClampLimits(ref hitPrewarm, ref hitMaxActive);
            CombatVfxRules.ClampLimits(ref deathPrewarm, ref deathMaxActive);
            CombatVfxRules.ClampLimits(ref bossDeathPrewarm, ref bossDeathMaxActive);
            CombatVfxRules.ClampLimits(ref muzzlePrewarm, ref muzzleMaxActive);
            CombatVfxRules.ClampLimits(ref discardPrewarm, ref discardMaxActive);
            if (!(effectScalePerDoubling >= 0f) || float.IsInfinity(effectScalePerDoubling)) effectScalePerDoubling = 0f;
            if (!(maxEffectScale >= 1f) || float.IsInfinity(maxEffectScale)) maxEffectScale = 1f;
        }

        // 풀이 만든 효과(재생 중인 것 포함)와 보관 루트를 파괴한다. 반환 훅은 부르지 않는다(ComponentPool 규약).
        private void OnDestroy()
        {
            hit?.Dispose();
            death?.Dispose();
            bossDeath?.Dispose();
            muzzle?.Dispose();
            discard?.Dispose();
        }

        private void OnEnable()
        {
            // Awake가 검증 실패로 끈 뒤에는 Unity가 OnEnable을 부르지 않는다. 그런데도 누가 다시 켰으면 조용히 넘기지 않는다.
            // 예외가 나면 구독하지 않으므로 효과를 내지 않는다.
            RequireInitialized();
            EventManager.EnemyHit += OnEnemyHit;
            EventManager.EnemyKilled += OnEnemyKilled;
            EventManager.Fired += OnFired;
            EventManager.MissileDiscarded += OnMissileDiscarded;
            EventManager.RoundStarted += OnRoundStarted;
            EventManager.StateChanged += OnStateChanged;
        }

        // 꺼져 있는 동안은 새 효과를 내지 않는다. 이미 재생 중인 효과는 끝나면 Finished로 풀에 돌아온다(구독은 Channel이 관리).
        private void OnDisable()
        {
            EventManager.EnemyHit -= OnEnemyHit;
            EventManager.EnemyKilled -= OnEnemyKilled;
            EventManager.Fired -= OnFired;
            EventManager.MissileDiscarded -= OnMissileDiscarded;
            EventManager.RoundStarted -= OnRoundStarted;
            EventManager.StateChanged -= OnStateChanged;
        }

        /// <exception cref="ArgumentOutOfRangeException">damage가 1 미만이거나 hpLeft가 0 미만(Enemies 발행 쪽 버그)</exception>
        // 처치 타격(hpLeft = 0)은 피해만 기억해 두고, 바로 뒤 EnemyKilled가 그 크기로 사망 효과를 낸다(Enemy.ReceiveHit 발행 순서).
        private void OnEnemyHit(Vector3 position, int damage, int hpLeft)
        {
            if (CombatVfxRules.ShowsHitEffect(damage, hpLeft)) hit.Play(position, ScaleFor(damage));
            else killingDamage = damage;
        }

        private void OnEnemyKilled(Vector3 position, int reward, bool isBoss)
        {
            float scale = killingDamage > 0 ? ScaleFor(killingDamage) : 1f;
            killingDamage = 0;
            (isBoss ? bossDeath : death).Play(position, scale);
        }

        private float ScaleFor(int damage) => VfxScale.For(damage, effectScalePerDoubling, maxEffectScale);

        // 포대 위치는 해상도·Safe Area에 따라 바뀌므로 캐시하지 않고 발사 때마다 읽는다.
        private void OnFired(int power, int level)
        {
            Vector3 turret = field.TurretPosition;
            muzzle.Play(new Vector3(turret.x + muzzleOffset.x, turret.y + muzzleOffset.y, turret.z));
        }

        private void OnMissileDiscarded(int power) => discard.Play(fire.WaitingPosition);

        private void OnRoundStarted() { killingDamage = 0; ReleaseAll(); }

        private void OnStateChanged(GameState from, GameState to)
        {
            if (to == GameState.Menu) ReleaseAll();
        }

        private void ReleaseAll()
        {
            hit.ReleaseAll();
            death.ReleaseAll();
            bossDeath.ReleaseAll();
            muzzle.ReleaseAll();
            discard.ReleaseAll();
        }

        // 풀 수가 범위 밖이면 꺼 둔 뒤 예외. 인스펙터는 OnValidate가 보정하므로 코드·스크립트로 바꾼 값이나 보정 전 데이터가 원인이다.
        private void RequireLimits(string kind, int prewarm, int maxActive)
        {
            if (CombatVfxRules.AreLimitsValid(prewarm, maxActive)) return;
            enabled = false;
            throw new InvalidOperationException(
                $"[Combat] CombatVfxDirector: {kind}Prewarm({prewarm})·{kind}MaxActive({maxActive})가 범위 밖입니다. " +
                $"prewarm은 0~{CombatVfxRules.MaxPrewarm}이고 maxActive 이하, maxActive는 1 이상이어야 합니다. CombatVfxDirector 인스펙터 값을 확인하세요.");
        }

        // 초기화 여부 판정은 여기 한 곳. Awake 연결·풀 수 검증 실패로 꺼진 뒤 다시 켜진 상태는 예외로 막는다.
        private void RequireInitialized([CallerMemberName] string member = "")
        {
            if (initialized) return;
            throw new InvalidOperationException(
                $"[Combat] CombatVfxDirector가 초기화되지 않았습니다({member}). 연결·풀 수 검증에 실패해 꺼진 CombatVfxDirector가 다시 켜졌습니다. " +
                "Awake의 오류 로그를 확인하세요.");
        }

        private bool Require(bool present, string fieldName)
        {
            if (!present) Debug.LogError($"[Combat] CombatVfxDirector: {fieldName}가 비어 있습니다.", this);
            return present;
        }

        /// <summary>효과 종류 하나의 풀과 재생 중 목록. 재생 중인 효과에만 Finished를 구독해 둔다.</summary>
        private sealed class Channel : IDisposable
        {
            private readonly string kind;  // 오류 메시지용 종류 이름
            private readonly ComponentPool<VfxEffect> pool;
            private readonly int maxActive;
            private readonly List<VfxEffect> active = new List<VfxEffect>();
            private readonly Action<VfxEffect> onFinished;

            // prewarm·maxActive는 호출 전에 CombatVfxRules.AreLimitsValid로 검사했다.
            public Channel(string kind, VfxEffect prefab, Transform parent, int prewarm, int maxActive)
            {
                this.kind = kind;
                this.maxActive = maxActive;
                onFinished = OnFinished;
                // 재생 중 수가 maxActive를 넘지 않으므로 풀이 만드는 수도 maxActive를 넘지 않는다.
                // 보관 상한을 maxActive로 두면 돌아온 효과를 버리지 않고 모두 다시 쓴다.
                pool = new ComponentPool<VfxEffect>(prefab, parent, prewarm, maxActive);
            }

            /// <summary>position에서 효과 하나를 재생한다. 재생 중 수가 상한이면 생략한다.</summary>
            /// <exception cref="InvalidOperationException">
            /// 재생 중인 효과가 풀 밖에서 파괴됨, 또는 VfxEffect.Play가 막힘(프리팹 설정 오류·초기화 실패 등)
            /// </exception>
            public void Play(Vector3 position, float scale = 1f)
            {
                RequireNoneDestroyed();
                // 동시 재생 상한. 설계상 제한이지 오류가 아니다: 한꺼번에 많이 맞거나 죽을 때 파티클이 쌓여
                // 프레임이 떨어지지 않게 넘친 효과는 내지 않는다.
                if (active.Count >= maxActive) return;

                VfxEffect effect = pool.Get(position, Quaternion.identity);
                // 크기는 꺼낼 때마다 정한다(재사용 효과에 지난 크기가 남지 않게). 프리팹 파티클의 Scaling Mode가 Hierarchy라 전체가 커진다.
                effect.transform.localScale = new Vector3(scale, scale, scale);
                effect.Finished += onFinished;
                active.Add(effect);
                try
                {
                    effect.Play();
                }
                catch
                {
                    // 재생이 막힌 효과를 활성으로 남기면 상한을 채워, 이후의 같은 오류가 '상한 생략'에 가려진다.
                    // 풀에 돌려준 뒤 같은 예외를 그대로 다시 던진다(삼키지 않음).
                    effect.Finished -= onFinished;
                    active.Remove(effect);
                    pool.Release(effect);
                    throw;
                }
            }

            // 라운드 시작·메뉴 진입. 구독을 먼저 풀고 반환한다(각 효과의 OnPoolRelease가 Stop+Clear).
            // 파괴된 효과도 C# 구독 해제는 안전하고, 풀의 ReleaseAll은 이미 파괴된 항목을 건너뛴다.
            public void ReleaseAll()
            {
                foreach (VfxEffect effect in active) effect.Finished -= onFinished;
                active.Clear();
                pool.ReleaseAll();
            }

            public void Dispose()
            {
                active.Clear();
                pool.Dispose();
            }

            /// <exception cref="InvalidOperationException">재생 중 목록에 없는 효과의 Finished(구독 관리 오류)</exception>
            private void OnFinished(VfxEffect effect)
            {
                effect.Finished -= onFinished;
                // 재생 중 목록에 넣을 때만 구독하고 뺄 때 해제하므로, 목록에 없으면 구독 관리가 어긋난 것이다.
                if (!active.Remove(effect))
                    throw new InvalidOperationException(
                        $"[Combat] 재생 중 목록에 없는 {kind} 효과 {effect.name}의 Finished가 왔습니다. " +
                        "Finished 구독은 재생 중 목록에 넣을 때 하고 뺄 때 해제해야 합니다. CombatVfxDirector.Channel의 Play·ReleaseAll을 확인하세요.");
                pool.Release(effect);
            }

            // 효과는 이 풀로만 반환한다. 재생 중에 파괴됐으면 Finished가 오지 않아 재생 중 수가 줄지 않고,
            // 상한이 차면 효과가 조용히 생략되므로 목록에서 빼지 않고 원인을 알린다.
            private void RequireNoneDestroyed()
            {
                for (int i = 0; i < active.Count; i++)
                {
                    if (active[i] != null) continue;
                    throw new InvalidOperationException(
                        $"[Combat] 재생 중인 {kind} 효과가 풀로 반환되지 않고 파괴됐습니다. 효과는 CombatVfxDirector의 풀로만 반환해야 합니다. " +
                        "VfxEffect(또는 poolRoot 등 부모 오브젝트)를 직접 Destroy한 코드를 확인하세요.");
                }
            }
        }
    }
}

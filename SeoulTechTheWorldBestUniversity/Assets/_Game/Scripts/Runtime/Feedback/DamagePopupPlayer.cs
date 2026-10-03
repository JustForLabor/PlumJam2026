using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Game.Common;
using UnityEngine;

namespace Game.Feedback
{
    /// <summary>
    /// 데미지 숫자 풀(T25). FeedbackDirector가 EnemyHit마다 Show를 부르고, RoundStarted·메뉴 진입 때 ReleaseAll을 부른다(이벤트 구독 없음).
    /// Show: 표시 중인 수가 maxActive면 그 숫자는 생략한다(가장 오래된 것을 끊어 재활용하지 않음, Feedback 문서 '동시 상한').
    ///   아니면 풀 Get(위치 + popupOffset + x 흩뜨림, 회전 없음) → Finished 구독 → DamagePopup.Show. Finished가 오면 구독 해제 후 풀에 반환한다.
    ///   처치 타격(남은 HP 0)은 popupKillColor·popupKillScale 배, 그 외는 popupColor. 크기는 모두 × popupScale(0 = 생략).
    /// 수명·상승·오프셋·흩뜨림·색·배율은 FeedbackDirector가 Bind한 FeedbackSettings 복사본에서 매번 읽는다(플레이 중 변경이 다음 숫자부터 반영).
    /// 풀 수(prewarm·maxActive)는 Awake에서 풀을 만들 때 써야 해서 이 인스펙터에 둔다(CombatVfxDirector와 같은 방식).
    /// 프리팹 연결 누락은 LogError 후 꺼지고, 풀 수 범위 오류는 꺼진 뒤 InvalidOperationException.
    /// 초기화 실패 뒤의 Show·ReleaseAll·다시 켜기, Bind 전의 Show는 InvalidOperationException.
    /// </summary>
    public sealed class DamagePopupPlayer : MonoBehaviour
    {
        [Tooltip("DamagePopup + 월드 TextMeshPro 프리팹(Prefabs/Feedback/DamagePopup.prefab)")]
        [SerializeField] private DamagePopup prefab;

        [Tooltip("선택. 팝업 풀과 표시 중인 팝업의 부모. 움직이지 않고 스케일 1인 오브젝트에 둔다(카메라·셰이크 대상 아래 금지). 비우면 이 오브젝트")]
        [SerializeField] private Transform poolRoot;

        [Header("풀 수")]
        [Tooltip("Awake에서 미리 만들 수(0~256, maxActive 이하)")]
        [Min(0)] [SerializeField] private int prewarm = 16;

        [Tooltip("동시 표시 상한(1 이상). 넘치면 새 숫자는 생략한다")]
        [Min(1)] [SerializeField] private int maxActive = 24;

        private ComponentPool<DamagePopup> pool;
        private readonly List<DamagePopup> active = new List<DamagePopup>();
        private Action<DamagePopup> onFinished;
        private FeedbackSettings settings;
        private bool initialized;  // Awake 연결·풀 수 검증을 통과해 풀을 만들었는지

        /// <summary>지금 표시 중인 숫자 수(0~maxActive).</summary>
        public int ActiveCount => active.Count;

        /// <summary>
        /// 수명·상승·오프셋·색·배율을 이 설정에서 읽게 한다(FeedbackDirector가 런타임 복사본을 넘김).
        /// 참조만 저장하므로 Awake 전에 불러도 된다(Director와의 Awake 순서는 보장되지 않음). 다시 부르면 새 설정으로 바꾼다.
        /// </summary>
        /// <exception cref="ArgumentNullException">settings가 null</exception>
        public void Bind(FeedbackSettings settings)
        {
            if (settings == null)
                throw new ArgumentNullException(nameof(settings), "[Feedback] DamagePopupPlayer.Bind: settings가 null입니다.");
            this.settings = settings;
        }

        /// <summary>position(EnemyHit 위치 = 적 피벗)에 damage 숫자를 하나 띄운다.</summary>
        /// <param name="position">EnemyHit의 위치. 시작 위치는 여기에 popupOffset과 x 흩뜨림을 더한 곳</param>
        /// <param name="damage">이번 타격으로 깎인 HP(1 이상)</param>
        /// <param name="killingBlow">처치 타격(남은 HP 0)이면 강조색·큰 크기</param>
        /// <returns>띄웠으면 true. 동시 상한이거나 popupScale 0이라 생략했으면 false</returns>
        /// <exception cref="ArgumentOutOfRangeException">damage가 1 미만, 설정 값이 범위 밖(Director의 설정 검사를 거치지 않은 값)</exception>
        /// <exception cref="InvalidOperationException">
        /// 초기화 전·실패, Bind 전, 표시 중인 팝업이 풀 밖에서 파괴됨, DamagePopup.Show가 막힘(프리팹 설정 오류·풀 부모가 꺼짐 등)
        /// </exception>
        public bool Show(Vector3 position, int damage, bool killingBlow)
        {
            RequireInitialized();
            if (settings == null)
                throw new InvalidOperationException(
                    $"[Feedback] DamagePopupPlayer({name})가 FeedbackSettings에 묶이지 않았습니다. FeedbackDirector의 damagePopups 칸에 이 컴포넌트를 연결하세요.");
            if (damage < 1)
                throw new ArgumentOutOfRangeException(nameof(damage), damage, "[Feedback] DamagePopupPlayer.Show: damage는 1 이상이어야 합니다(EnemyHit의 피격 결과).");
            RequireNoneDestroyed();

            float scale = DamagePopupMath.Scale(killingBlow, settings.PopupKillScale, settings.PopupScale);
            Vector2 offset = settings.PopupOffset;
            float jitter = DamagePopupMath.JitterX(UnityEngine.Random.value, settings.PopupJitterX);
            var start = new Vector3(position.x + offset.x + jitter, position.y + offset.y, position.z);
            Color color = killingBlow ? settings.PopupKillColor : settings.PopupColor;
            return Spawn(start, damage, color, scale, null);
        }

        /// <summary>치명타 숫자("CRIT 12")를 position(CriticalHit 위치 = 포대 대기 위치) 위에 띄운다. 색·배율·오프셋·글자는 설정의 crit 값, 흩뜨림 없음.</summary>
        /// <param name="position">CriticalHit의 위치</param>
        /// <param name="damage">치명타가 실린 미사일 위력(1 이상)</param>
        /// <returns>띄웠으면 true. 동시 상한이거나 popupScale 0이라 생략했으면 false</returns>
        /// <exception cref="ArgumentOutOfRangeException">damage가 1 미만, 설정 값이 범위 밖</exception>
        /// <exception cref="InvalidOperationException">Show와 같음</exception>
        public bool ShowCritical(Vector3 position, int damage)
        {
            RequireInitialized();
            if (settings == null)
                throw new InvalidOperationException(
                    $"[Feedback] DamagePopupPlayer({name})가 FeedbackSettings에 묶이지 않았습니다. FeedbackDirector의 damagePopups 칸에 이 컴포넌트를 연결하세요.");
            if (damage < 1)
                throw new ArgumentOutOfRangeException(nameof(damage), damage, "[Feedback] DamagePopupPlayer.ShowCritical: damage는 1 이상이어야 합니다(CriticalHit의 위력).");
            RequireNoneDestroyed();

            float scale = DamagePopupMath.Scale(true, settings.CritPopupScale, settings.PopupScale);
            Vector2 offset = settings.CritPopupOffset;
            var start = new Vector3(position.x + offset.x, position.y + offset.y, position.z);
            return Spawn(start, damage, settings.CritPopupColor, scale, settings.CritPopupPrefix);
        }

        private bool Spawn(Vector3 start, int damage, Color color, float scale, string prefix)
        {
            // popupScale 0 = 끔과 같음(Feedback 문서 '세기 배율'). 보이지 않는 숫자로 상한을 채우지 않게 꺼내지 않는다.
            if (scale <= 0f)
                return false;
            // 동시 표시 상한. 설계상 제한이지 오류가 아니다: 다중 탄이 한꺼번에 맞아도 숫자가 화면을 덮거나 프레임이 떨어지지 않게 넘친 숫자는 내지 않는다.
            if (!DamagePopupMath.CanShow(active.Count, maxActive))
                return false;

            DamagePopup popup = pool.Get(start, Quaternion.identity);
            popup.Finished += onFinished;
            active.Add(popup);
            try
            {
                popup.Show(damage, color, scale, settings.PopupLifetime, settings.PopupRise, prefix);
            }
            catch
            {
                // 표시가 막힌 팝업을 활성으로 남기면 상한을 채워, 이후의 같은 오류가 '상한 생략'에 가려진다.
                // 풀에 돌려준 뒤 같은 예외를 그대로 다시 던진다(삼키지 않음).
                popup.Finished -= onFinished;
                active.Remove(popup);
                pool.Release(popup);
                throw;
            }
            return true;
        }

        /// <summary>표시 중인 숫자를 모두 풀에 돌려준다(라운드 시작·메뉴 진입). 구독을 먼저 푼다.</summary>
        /// <exception cref="InvalidOperationException">초기화 전·실패</exception>
        public void ReleaseAll()
        {
            RequireInitialized();
            // 파괴된 팝업도 C# 구독 해제는 안전하고, 풀의 ReleaseAll은 이미 파괴된 항목을 건너뛴다.
            foreach (DamagePopup popup in active)
                popup.Finished -= onFinished;
            active.Clear();
            pool.ReleaseAll();
        }

        private void Awake()
        {
            if (prefab == null)
            {
                Debug.LogError("[Feedback] DamagePopupPlayer: prefab이 비어 있습니다.", this);
                enabled = false;
                return;
            }

            // 풀 수 범위 검사. 인스펙터는 [Min]으로 음수를 막지만 prewarm > maxActive·256 초과와 YAML 직접 수정은 그대로 들어온다.
            if (!DamagePopupMath.AreLimitsValid(prewarm, maxActive))
            {
                enabled = false;
                throw new InvalidOperationException(
                    $"[Feedback] DamagePopupPlayer: prewarm({prewarm})·maxActive({maxActive})가 범위 밖입니다. " +
                    $"prewarm은 0~{DamagePopupMath.MaxPrewarm}이고 maxActive 이하, maxActive는 1 이상이어야 합니다. DamagePopupPlayer 인스펙터 값을 확인하세요.");
            }

            onFinished = OnFinished;
            // 표시 중 수가 maxActive를 넘지 않으므로 풀이 만드는 수도 maxActive를 넘지 않는다.
            // 보관 상한을 maxActive로 두면 돌아온 팝업을 버리지 않고 모두 다시 쓴다.
            pool = new ComponentPool<DamagePopup>(prefab, poolRoot != null ? poolRoot : transform, prewarm, maxActive);
            initialized = true;
        }

        private void OnEnable()
        {
            // Awake가 검증 실패로 끈 뒤에는 Unity가 OnEnable을 부르지 않는다. 그런데도 누가 다시 켰으면 조용히 넘기지 않는다.
            RequireInitialized();
        }

        // 풀이 만든 팝업(표시 중인 것 포함)과 보관 루트를 파괴한다. 반환 훅은 부르지 않는다(ComponentPool 규약).
        private void OnDestroy()
        {
            active.Clear();
            pool?.Dispose();
        }

        /// <exception cref="InvalidOperationException">표시 중 목록에 없는 팝업의 Finished(구독 관리 오류)</exception>
        private void OnFinished(DamagePopup popup)
        {
            popup.Finished -= onFinished;
            // 표시 중 목록에 넣을 때만 구독하고 뺄 때 해제하므로, 목록에 없으면 구독 관리가 어긋난 것이다.
            if (!active.Remove(popup))
                throw new InvalidOperationException(
                    $"[Feedback] 표시 중 목록에 없는 데미지 숫자 {popup.name}의 Finished가 왔습니다. " +
                    "Finished 구독은 표시 중 목록에 넣을 때 하고 뺄 때 해제해야 합니다. DamagePopupPlayer의 Show·ReleaseAll을 확인하세요.");
            pool.Release(popup);
        }

        // 팝업은 이 풀로만 반환한다. 표시 중에 파괴됐으면 Finished가 오지 않아 표시 중 수가 줄지 않고,
        // 상한이 차면 숫자가 조용히 생략되므로 목록에서 빼지 않고 원인을 알린다.
        private void RequireNoneDestroyed()
        {
            for (int i = 0; i < active.Count; i++)
            {
                if (active[i] != null)
                    continue;
                throw new InvalidOperationException(
                    "[Feedback] 표시 중인 데미지 숫자가 풀로 반환되지 않고 파괴됐습니다. 숫자는 DamagePopupPlayer의 풀로만 반환해야 합니다. " +
                    "DamagePopup(또는 poolRoot 등 부모 오브젝트)을 직접 Destroy한 코드를 확인하세요.");
            }
        }

        // 초기화 여부 판정은 여기 한 곳. Awake 연결·풀 수 검증 실패로 꺼진 뒤의 호출·다시 켜기는 예외로 막는다.
        private void RequireInitialized([CallerMemberName] string member = "")
        {
            if (initialized)
                return;
            throw new InvalidOperationException(
                $"[Feedback] DamagePopupPlayer({name})가 초기화되지 않았습니다({member}). Awake 전 호출(비활성 오브젝트 등)이거나 " +
                "prefab 연결·풀 수 검증에 실패해 꺼진 상태입니다. Awake의 오류 로그를 확인하세요.");
        }
    }
}

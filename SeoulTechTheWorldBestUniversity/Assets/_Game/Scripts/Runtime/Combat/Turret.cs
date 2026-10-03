using System;
using System.Runtime.CompilerServices;
using Game.Core;
using TMPro;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// 포대 시각(표시 전용, 공개 멤버 없음). 매 LateUpdate에
    ///   위치: followPlayfield면 IPlayfield.TurretPosition으로 옮긴다(y 하드코딩·스케일 변경 없음. 앵커로 배치하면 끈다).
    ///   조준: 선두 적을 향해, 적이 없으면 정면(위)으로 barrel을 초당 turretTurnDegPerSec까지 돌린다(10/3 결정).
    ///   대기 슬롯: 슬롯 i = FireController.WaitingPosition + (0, WaitingSlotSpacing × i)에 위력 숫자와 함께 놓는다.
    ///     위 여유 높이에 들어가는 슬롯만 보이고(WaitingSlots.VisibleCount), 넘친 대기 수는 overflowLabel에 "+N".
    /// IPlayfield 값은 해상도·Safe Area에 따라 바뀌므로 캐시하지 않고 매 프레임 읽는다.
    /// Awake 연결 검증에 실패해 꺼진 뒤 다시 켜지면 OnEnable·LateUpdate가 InvalidOperationException을 낸다.
    /// </summary>
    public sealed class Turret : MonoBehaviour
    {
        [Serializable]
        private struct WaitingSlot
        {
            [Tooltip("슬롯 아이콘. 대기 미사일이 없거나 여유 높이 밖인 슬롯은 꺼진다.")]
            public GameObject root;

            [Tooltip("선택. 위력 숫자(NumberFormat.Compact).")]
            public TMP_Text label;
        }

        [Tooltip("PlayfieldBounds(B)")]
        [SerializeField] private InterfaceRef<IPlayfield> playfield;

        [Tooltip("EnemyRegistry(C)")]
        [SerializeField] private InterfaceRef<ITargetProvider> targets;

        [SerializeField] private FireController fire;
        [SerializeField] private CombatConfig config;

        [Tooltip("회전부. 스프라이트는 회전 0일 때 위(+Y)를 향하게 만든다.")]
        [SerializeField] private Transform barrel;

        [Tooltip("초당 최대 회전 각도(도). 조준과 정면 복귀에 같이 쓴다.")]
        [SerializeField] private float turretTurnDegPerSec = 540f;

        [Tooltip("켜면 매 프레임 IPlayfield.TurretPosition으로 이동. WorldRegionAnchor로 배치하면 끈다(위치를 쓰는 곳은 하나만).")]
        [SerializeField] private bool followPlayfield = true;

        [Tooltip("대기 슬롯 0, 1, …(아래부터). 대기 상한이 기본 1이라 보통 1개면 된다.")]
        [SerializeField] private WaitingSlot[] slots = Array.Empty<WaitingSlot>();

        [Tooltip("선택. 보이는 슬롯보다 대기 미사일이 많을 때 \"+N\"(N = 넘친 수). 위치는 씬에서 정한다.")]
        [SerializeField] private TMP_Text overflowLabel;

        private IPlayfield field;
        private ITargetProvider targetProvider;
        private bool initialized;       // Awake 연결 검증을 통과했는지
        private bool slotsDirty = true;
        private int visibleSlots = -1;  // 마지막으로 반영한 보이는 슬롯 수
        private int shownSlots;         // 켜 둔 슬롯 수 = min(대기 수, visibleSlots)

        private void Awake()
        {
            field = playfield.Value;
            targetProvider = targets.Value;

            bool ok = Require(field != null, "playfield")
                      & Require(targetProvider != null, "targets")
                      & Require(fire != null, "fire")
                      & Require(config != null, "config")
                      & Require(barrel != null, "barrel");
            for (int i = 0; i < slots.Length; i++)
                ok &= Require(slots[i].root != null, $"slots[{i}].root");
            if (!ok)
            {
                enabled = false;
                return;
            }
            initialized = true;
        }

        private void OnEnable()
        {
            // Awake가 검증 실패로 끈 뒤에는 Unity가 OnEnable을 부르지 않는다. 그런데도 누가 다시 켰으면 조용히 넘기지 않는다.
            RequireInitialized();
            EventManager.MissileQueueChanged += OnMissileQueueChanged;
            EventManager.Fired += OnFired;
            // 켜질 때 한 번 갱신한다. FireController·IPlayfield는 LateUpdate에서 읽는다(OnEnable은 구독만).
            slotsDirty = true;
        }

        private void OnDisable()
        {
            EventManager.MissileQueueChanged -= OnMissileQueueChanged;
            EventManager.Fired -= OnFired;
        }

        private void OnValidate()
        {
            turretTurnDegPerSec = Mathf.Max(0f, turretTurnDegPerSec);
        }

        private void OnMissileQueueChanged(int waiting) => slotsDirty = true;

        // 대기열이 가득 차 큰 미사일이 작은 것을 밀어내면 대기 수가 그대로라 MissileQueueChanged가 오지 않는다.
        // 슬롯 숫자를 바꾸려고 Fired도 받는다(Fired는 대기열에 넣은 뒤 발행된다).
        private void OnFired(int power, int level) => slotsDirty = true;

        private void LateUpdate()
        {
            // OnEnable에서 예외가 나도 컴포넌트는 켜진 채라 LateUpdate가 불린다. 비어 있는 연결로 NullReference를 내기 전에 원인을 알린다.
            RequireInitialized();
            if (followPlayfield) transform.position = field.TurretPosition;
            Aim();
            UpdateSlots();
        }

        // 선두 적이 있으면 그쪽, 없으면 정면(위, 각도 0)으로 돌린다(2D, Z축).
        // barrel 스프라이트는 회전 0일 때 위(+Y)를 향한다고 가정한다.
        // true인데 대상이 null·파괴·죽음이면 ITargetProvider 계약 위반이라 FrontmostTarget이 예외를 낸다.
        private void Aim()
        {
            float goal = 0f;
            if (FrontmostTarget.TryGet(targetProvider, out ITarget target))
                goal = Vector2.SignedAngle(Vector2.up, target.Position - barrel.position);
            float angle = Mathf.MoveTowardsAngle(barrel.eulerAngles.z, goal, turretTurnDegPerSec * Time.deltaTime);
            barrel.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        // 슬롯 위치는 매 프레임 놓고, 켜고 끄기·숫자는 대기열이나 보이는 슬롯 수가 바뀐 때만 쓴다(매 프레임 문자열을 만들지 않게).
        private void UpdateSlots()
        {
            Vector3 slotZero = fire.WaitingPosition;
            float spacing = config.WaitingSlotSpacing;
            int visible = WaitingSlots.VisibleCount(field.DefenseLineY - slotZero.y, spacing, slots.Length);
            if (slotsDirty || visible != visibleSlots) RefreshSlots(visible);

            for (int i = 0; i < shownSlots; i++)
                slots[i].root.transform.position = slotZero + new Vector3(0f, spacing * i, 0f);
        }

        private void RefreshSlots(int visible)
        {
            slotsDirty = false;
            visibleSlots = visible;
            int waiting = fire.WaitingMissiles;
            shownSlots = Mathf.Min(waiting, visible);

            for (int i = 0; i < slots.Length; i++)
            {
                bool on = i < shownSlots;
                if (slots[i].root.activeSelf != on) slots[i].root.SetActive(on);
                if (on && slots[i].label != null)
                    slots[i].label.text = NumberFormat.Compact(fire.GetWaitingPower(i));
            }

            if (overflowLabel == null) return;
            int overflow = waiting - shownSlots;
            overflowLabel.enabled = overflow > 0;
            if (overflow > 0) overflowLabel.text = "+" + NumberFormat.Compact(overflow);
        }

        // 초기화 여부 판정은 여기 한 곳. Awake 연결 검증 실패로 꺼진 뒤 다시 켜진 상태는 예외로 막는다.
        private void RequireInitialized([CallerMemberName] string member = "")
        {
            if (initialized) return;
            throw new InvalidOperationException(
                $"[Combat] Turret이 초기화되지 않았습니다({member}). 연결 검증에 실패해 꺼진 Turret이 다시 켜졌습니다. " +
                "Awake의 연결 오류 로그를 확인하세요.");
        }

        private bool Require(bool present, string fieldName)
        {
            if (!present) Debug.LogError($"[Combat] Turret: {fieldName}가 비어 있습니다.", this);
            return present;
        }
    }
}

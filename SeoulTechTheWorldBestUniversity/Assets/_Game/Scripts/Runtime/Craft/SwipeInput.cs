using System;
using Game.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Game.Craft
{
    /// <summary>
    /// 스와이프 입력(T04). Input System 포인터(터치·마우스 공용)를 매 프레임 폴링해 제스처 1회당 Swiped(Direction)를 1번 낸다.
    /// CraftGrid 프리팹 루트에 CraftGridView와 함께 붙이고, CraftGridView는 Swiped를 구독한다.
    /// 흐름:
    ///   누른 프레임: 누른 화면 좌표를 worldCamera로 월드 변환해 판 안(ISwipeArea.ContainsWorldPoint)이고 UI 위가 아닐 때만 제스처 시작.
    ///   누르는 동안: 현재 지점을 SwipeGesture로 판정. 제스처 좌표는 화면 픽셀(시작점 기준 변위), 최소 거리는
    ///     minDistanceCells × CellWorldSize를 같은 프레임 카메라의 '1픽셀당 월드 길이'로 나눠 픽셀로 바꾼다(SwipeScale).
    ///     월드 좌표로 판정하지 않는 이유(Issue #55): 카메라 셰이크가 카메라를 평행이동하면 같은 화면 지점의 월드 좌표가 바뀌어
    ///     손가락이 가만히 있어도 이동한 것으로 판정된다. 화면 좌표의 차이와 1픽셀당 월드 길이는 평행이동과 무관하다.
    ///     처음 통과한 프레임에 Swiped 1회, 이후 손을 뗄 때까지 추가 발생 없음. 누른 뒤 판 밖으로 나가도 제스처는 이어진다.
    ///   손을 뗌: 제스처 끝. 다음 누름부터 새 제스처.
    /// Locked = true이면 새 제스처를 무시하고 진행 중 제스처를 취소한다. 풀어도 이미 누르고 있던 손가락은 다시 눌러야 한다.
    /// Playing 여부는 보지 않는다. 상태에 따른 잠금은 CraftGridView가 Locked로 한다(명세).
    /// 키보드(PC 빌드·에디터, 10/29 피드백): 방향키·WASD도 Swiped를 낸다(키 1번 = 1회, Locked면 무시, KeyDirection).
    /// 잘못된 설정은 건너뛰지 않고 InvalidOperationException으로 드러낸다(스와이프가 조용히 안 먹는 상태를 만들지 않음):
    ///   ISwipeArea.CellWorldSize가 0 이하·NaN·무한대(ISwipeArea 구현 오류) → CraftGridView 확인.
    ///   화면 → 월드 변환 결과가 NaN·무한대, 1픽셀당 월드 길이가 0 이하 → worldCamera 설정 확인.
    /// </summary>
    public sealed class SwipeInput : MonoBehaviour
    {
        [Tooltip("같은 프리팹의 CraftGridView(B). 판 영역·칸 크기를 묻는다.")]
        [SerializeField] private InterfaceRef<ISwipeArea> area;

        [Tooltip("화면 좌표 → 월드 변환용 카메라(CameraRig 자식의 Main Camera).")]
        [SerializeField] private Camera worldCamera;

        [Tooltip("최소 이동 거리 = 이 값 × 칸 월드 크기(ISwipeArea.CellWorldSize). 0 이상. 기기 플레이테스트로 조정.")]
        [SerializeField] private float minDistanceCells = 0.4f;

        [Tooltip("큰 축 이동 ≥ 이 값 × 작은 축 이동일 때만 방향으로 인정(대각선 무시). 1 이상. 기기 플레이테스트로 조정.")]
        [SerializeField] private float dominanceRatio = 1.5f;

        private readonly SwipeGesture gesture = new SwipeGesture();
        private ISwipeArea swipeArea;
        private Pointer gesturePointer;   // 제스처를 시작한 포인터. Pointer.current가 다른 장치로 바뀌면 취소한다.
        private bool locked;

        /// <summary>제스처 1회당 1번(방향키·WASD는 키 1번당 1번). 핸들러 예외는 EventManager.Invoke로 격리된다.</summary>
        public event Action<Direction> Swiped;

        /// <summary>true면 새 제스처를 무시하고 진행 중 제스처를 취소한다. CraftGridView가 상태·연출에 따라 바꾼다.</summary>
        public bool Locked
        {
            get => locked;
            set
            {
                locked = value;
                if (value) CancelGesture();
            }
        }

        private void Awake()
        {
            swipeArea = area.Value;

            bool ok = Require(swipeArea != null, "area")
                      & Require(worldCamera != null, "worldCamera");
            if (!ok) enabled = false;
        }

        private void OnDisable() => CancelGesture();

        private void OnValidate()
        {
            // !(x >= 하한) 꼴은 NaN도 하한으로 돌린다(Mathf.Max(하한, NaN)은 NaN).
            if (!(minDistanceCells >= 0f)) minDistanceCells = 0f;
            if (!(dominanceRatio >= 1f)) dominanceRatio = 1f;
        }

        private void Update()
        {
            if (locked) return;
            PollKeys();
            if (locked || !enabled) return;   // 방향키 Swiped 핸들러가 잠갔거나 껐을 수 있다.
            PollPointer();
        }

        private void PollPointer()
        {
            Pointer pointer = Pointer.current;
            if (gesture.IsTracking && pointer != gesturePointer) CancelGesture();   // 장치가 빠졌거나 다른 포인터로 바뀜
            if (pointer == null) return;

            if (pointer.press.wasPressedThisFrame)
            {
                // 손 뗌을 놓쳐 이전 제스처가 남아 있어도 새 누름부터 다시 판단한다.
                CancelGesture();
                TryBeginGesture(pointer);
            }

            if (!gesture.IsTracking) return;

            if (!pointer.press.isPressed)
            {
                gesture.End();
                gesturePointer = null;
                return;
            }

            Vector2 screen = pointer.position.ReadValue();
            float minPixels = SwipeScale.MinDistancePixels(minDistanceCells, ReadCellWorldSize(), ReadWorldPerPixel(screen));
            if (gesture.TryUpdate(screen.x, screen.y, minPixels, dominanceRatio, out Direction dir))
                EventManager.Invoke(Swiped, dir);
        }

        // 누른 지점이 판 안이고 UI 위가 아닐 때만 시작한다. 누른 프레임에는 변위가 0이라 판정은 다음 프레임부터 의미가 있다.
        // 판 안 검사만 월드로 하고, 제스처 시작점은 화면 좌표로 둔다(Issue #55).
        private void TryBeginGesture(Pointer pointer)
        {
            Vector2 screen = pointer.position.ReadValue();
            if (!swipeArea.ContainsWorldPoint(ScreenToWorld(screen)) || IsPointerOverUI()) return;
            gesture.Begin(screen.x, screen.y);
            gesturePointer = pointer;
        }

        /// <summary>
        /// UI(Raycast Target이 켜진 Graphic) 위인지. EventSystem이 없는 씬(개인 테스트 씬 등)에서는 항상 false.
        /// 확인 필요: Input System UI 모듈(InputSystemUIInputModule)에서 인자 없는 IsPointerOverGameObject()는 '마지막으로 쓰인 포인터'를 본다.
        /// 터치는 pointerId가 터치마다 따로 매겨져(touchId 기반) 이 호출로 터치가 잡히는지,
        /// 누른 첫 프레임에 UI 모듈이 그 터치를 이미 처리했는지(EventSystem.Update와 이 Update의 순서)는 실기기에서 확인한다.
        /// 안 되면 터치 id를 넘기는 IsPointerOverGameObject(int) 또는 RaycastAll로 바꾼다.
        /// </summary>
        private static bool IsPointerOverUI()
        {
            EventSystem eventSystem = EventSystem.current;
            return eventSystem != null && eventSystem.IsPointerOverGameObject();
        }

        /// <summary>직교 카메라(CameraFitter)라 x·y는 깊이와 무관하지만, 원근 카메라여도 판 평면(이 오브젝트의 z)에 맞도록 깊이를 넘긴다.</summary>
        /// <exception cref="InvalidOperationException">변환 결과가 NaN·무한대(카메라 설정 오류)</exception>
        private Vector2 ScreenToWorld(Vector2 screen)
        {
            float depth = transform.position.z - worldCamera.transform.position.z;
            Vector2 world = worldCamera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, depth));
            if (!IsFinite(world.x) || !IsFinite(world.y))
                throw new InvalidOperationException(
                    $"[Craft] SwipeInput: 화면 좌표 {screen}를 월드로 바꾼 결과가 {world}(NaN·무한대)입니다. " +
                    $"worldCamera({worldCamera.name})의 설정(Orthographic Size·투영·Viewport Rect·카메라와 판의 z 거리)과 CameraFitter를 확인하세요.");
            return world;
        }

        /// <summary>
        /// 화면 1픽셀(가로)의 월드 길이. 두 점을 같은 프레임의 카메라로 변환한 차이라 카메라 평행이동(셰이크)과 무관하다.
        /// 직교 카메라(CameraFitter)면 화면 어디서나 같고, 원근 카메라여도 판 평면 깊이에서 잰다.
        /// </summary>
        /// <exception cref="InvalidOperationException">결과가 0 이하(카메라 설정 오류)</exception>
        private float ReadWorldPerPixel(Vector2 screen)
        {
            float worldPerPixel = Vector2.Distance(ScreenToWorld(screen), ScreenToWorld(screen + Vector2.right));
            if (!(worldPerPixel > 0f))
                throw new InvalidOperationException(
                    $"[Craft] SwipeInput: 화면 1픽셀의 월드 길이가 {worldPerPixel}입니다. " +
                    $"worldCamera({worldCamera.name})의 Orthographic Size·Viewport Rect와 CameraFitter를 확인하세요.");
            return worldPerPixel;
        }

        /// <summary>
        /// 최소 거리 = minDistanceCells × 칸 크기라 칸 크기가 잘못되면 판정 기준 자체가 없다.
        /// 건너뛰면 스와이프가 조용히 안 먹으므로 예외로 드러낸다.
        /// </summary>
        /// <exception cref="InvalidOperationException">CellWorldSize가 0 이하·NaN·무한대(ISwipeArea 구현 오류)</exception>
        private float ReadCellWorldSize()
        {
            float cellSize = swipeArea.CellWorldSize;
            if (!(cellSize > 0f) || float.IsInfinity(cellSize))
                throw new InvalidOperationException(
                    $"[Craft] SwipeInput: area.CellWorldSize가 {cellSize}입니다. 0보다 큰 유한한 값이어야 합니다. " +
                    "ISwipeArea 구현 오류이므로 연결된 CraftGridView의 CellWorldSize(칸 크기·앵커 스케일 계산, 초기화 순서)를 확인하세요.");
            return cellSize;
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        private void CancelGesture()
        {
            gesture.Cancel();
            gesturePointer = null;
        }

        // 방향키·WASD 1번 = Swiped 1회(포인터 제스처와 별개). 한 프레임에 여러 키가 눌리면 Up·Down·Left·Right 순으로 하나만 낸다.
        // 키보드가 없는 기기(폰)에서는 Keyboard.current가 null이라 건너뛴다.
        private void PollKeys()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (KeyDirection.TryResolve(
                    keyboard.upArrowKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame,
                    keyboard.downArrowKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame,
                    keyboard.leftArrowKey.wasPressedThisFrame || keyboard.aKey.wasPressedThisFrame,
                    keyboard.rightArrowKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame,
                    out Direction dir))
                EventManager.Invoke(Swiped, dir);
        }

        private bool Require(bool present, string fieldName)
        {
            if (!present) Debug.LogError($"[Craft] SwipeInput: {fieldName}가 비어 있습니다.", this);
            return present;
        }
    }
}

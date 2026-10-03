# T16 — HUD·일시정지

Notion의 T16 입력·작업 내용·출력·완료 기준과 UI 인터페이스를 구현했다. 메뉴·결과 화면은 T21, 조작 안내는 T26, 실제 발사·스킬은 A의 Combat 범위다.

## 산출물과 연결

- `Assets/_Game/Prefabs/UI/UIRoot.prefab`: Overlay Canvas, ColumnCanvasScaler, GraphicRaycaster, EventSystem(InputSystemUIInputModule) 1개, HUD·PauseScreen.
- `Assets/Scenes/Scene_goes00_T16.unity`: Layout, UIRoot 프리팹 인스턴스, FakePowerFormula·DebugEventPanel을 연결한 개인 검증 씬.
- A는 통합 씬에서 LoadedPowerView의 `powerFormula`에 Combat의 IPowerFormula 구현체를 연결한다. 프리팹 에셋은 외부 씬 객체를 참조할 수 없으므로 이 필드는 씬 인스턴스에서 지정한다. 개인 씬은 FakePowerFormula로 연결돼 있다.
- HUD 상단: 하트·웨이브·일시정지. ActionBar: 스킬 0·즉시 발사(게이지·장전 위력)·스킬 1. 대기 수는 가운데 버튼 위에 표시한다. 하트가 비면 같은 T05 하트 마스크를 어두운 색으로 표시한다.
- UIRegionAnchor는 Hud·ActionBar·Column 영역만 지정하며 Layout SO의 수치는 변경하지 않았다. MainScene에 별도 EventSystem을 추가하지 않는다.

UIScreenRouter는 `UiScreenRules.Resolve`에 따라 CanvasGroup만 조절한다. T16 필수 패널은 Hud·Pause이며 T21에서 Menu·Result 패널을 배열에 추가할 수 있다. GameOver에서는 HUD를 숨긴다. 오브젝트를 꺼서 구독을 잃지 않는다.

UI는 RoundStarted를 구독하지 않는다. HealthChanged·WaveStarted·LoadedLevelChanged·FireTimerReset 등 소유 모듈의 초기값 발행을 받는다. 장전 레벨 0에서는 PowerOf를 호출하지 않으며, IPowerFormula.Changed에서 현재 레벨의 숫자를 다시 계산한다. 숫자는 Core NumberFormat.Compact를 사용한다.

UiScreen·UiAction의 enum 숫자는 모두 명시하며 기존 값은 변경하거나 재사용하지 않는다(10/4 공통 규칙).

UiActionButton은 *Requested 이벤트만 보낸다. 상태에 따른 허용·Time.timeScale은 GameManager가 소유한다. FireGauge는 scaled deltaTime, 불발 색 점멸은 unscaled 시간을 사용한다. ISkillStatus를 연결하지 않은 스킬 버튼은 쿨타임 없이 요청을 보낸다.

## 개인 씬 조작

`[ ]`: 하트 −/+ · W/B: 일반/보스 웨이브 · 0~7: 장전 레벨 · P: 가짜 기본 위력 변경 · T/Y: 3초/1초 게이지 · Q/E: 대기 수 −/+ · A: 발사 가능 여부 · M: 불발 · F1~F4: Menu/Playing/Paused/GameOver · R: 가짜 결과 이벤트.

이 씬의 상태 이벤트는 단독 UI 검증용이다. F3은 Time.timeScale을 변경하지 않으므로 게이지 일시정지는 Inspector의 Time.timeScale=0 또는 VerifyT16의 검증 도구로 확인한다. DebugEventPanel·FakePowerFormula는 Editor/Development Build만 컴파일하며 Scene_ 개인 씬에만 배치한다. 디버그 안내는 Playing에만 표시한다. 제품 프리팹에는 이 둘과 디버그 안내 Canvas가 없다.

## 검증 (2026-10-04 KST)

- main 185faf9(10/4 Core 검증·Swipe·CombatConfig 반영)과 T05 a5ff044(검사 제거·고지 유지) 반영. T07 수정 포함. ComponentPool.cs의 Git blob이 main과 동일하다.
- UiScreenRulesTests 6개·FireGaugeTests 11개, 전체 EditMode 445/445 통과(실패·건너뜀 0).
- 실제 frameCount 진행 확인 후 Views: 하트 재사용·빈 색, 장전 0~7·위력 변경, 보스 문구, 대기 숨김/표시, 발사 가능 여부, 네 상태 매핑, 숨긴 상태의 이벤트 수신, RoundStarted 미구독, 단일 요청·점멸·EventSystem 1개 확인.
- GaugePaused → 다른 프레임 → GaugeResume → GaugeExpired: scaled 시간 0일 때 정지, 재개 후 3초→0, 점멸 색 복원 확인.
- 540×960(9:16)·540×1200(9:20): HUD 4개 버튼 및 일시정지 3개 버튼이 화면 안에 있고 GraphicRaycaster의 실제 포인터 클릭이 해당 요청을 1회 발행. 일시정지 배경이 HUD 터치를 차단한다.
- PauseAndSubscriptions: 재개·재시작·메뉴 요청 3개, LoadedPowerView OnDisable/OnEnable의 구독 해제·재연결 확인.
- Console 컴파일 오류·런타임 오류·경고 0. Game view 원래 선택과 runInBackground를 복원하고 임시 검증 해상도를 제거했다. 검증 도구의 해상도 복원 인덱스 오류도 수정·재확인했다.

스크린샷: [9:16](T16-9x16.png), [9:20](T16-9x20.png), [일시정지](T16-pause.png).

AgentScripts/BuildT16.cs는 프리팹·개인 씬 재생성 도구, VerifyT16.cs는 Runtime 검증, T16GameView.cs는 개인 화면비 확인 도구다. 제품 코드의 Find/남의 구체 클래스 참조는 없으며 편집기 검증·생성 도구만 씬과 Layout 컴포넌트를 접근한다. 테스트 어셈블리는 Game.Logic만 참조한다. 기존 에셋·라이선스·Core·ProjectSettings·Packages·입력 설정은 PR에서 변경하지 않는다.

T05(#12)의 아트·폰트가 선행 리소스이므로 PR 기준은 develop-goes00-T05이다. #12 병합 후 main으로 변경한다. T07은 이미 main에 병합돼 있고 이 브랜치에 반영돼 있다.

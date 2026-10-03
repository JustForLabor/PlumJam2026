# T27 — Alpha 통합

[T27 Task](https://www.notion.so/1b78f40df7db837f85508125dac33666): S2 결과(T18–T26·T35·T42)를 MainScene에 합쳐 메뉴→플레이→보스→게임오버→재시작 한 바퀴를 완성한다. 대부분의 연결은 T17(기준 씬)·T25(화면 연출)에서 끝났고, T27은 한 바퀴를 확인하고 빠진 곳을 메운다.

10/4 범위 축소로 바뀐 점: 보스는 웨이브 5가 아니라 **10웨이브마다**(D7, T19 `WaveRules`), 보스 전용 동작(T20)·조작 안내(T26 오버레이)는 없다.

## 시험 방법

`AgentScripts/VerifyT27.cs`를 헤드리스 에디터에서 `unity command run_script --entry T27Play.<단계>`로 단계별 실행한다(파일 맨 위 주석에 순서). `Setup`은 웨이브 3초·체력 999를 **메모리에만** 넣어 웨이브 10 보스까지 30초 안에 가게 하고, `Restore`로 되돌린다(에셋 저장 없음).

## 결과 (2026-10-04, main c670fd0 + T27 브랜치, 헤드리스 640×480)

| 단계 | 확인 | 결과 |
| --- | --- | --- |
| 메뉴 | 시작 시 state=Menu, 패널 Menu만 보임 | PASS |
| 시작 | StartRequested → Playing, Hud 보임, RoundStarted·WaveStarted(1)·HealthChanged 발행 | PASS |
| 보스 | 웨이브 10 시작에 보스 등장(HP 91 = 바뀐 일반 적 HP 합) | PASS |
| 보스 처치 | ReceiveHit → Killed, 히트스톱 timeScale 0, 데미지 숫자 1개, 셰이크 | PASS |
| 게임오버 | 방어선 피격(EnemyReachedLine) → PlayerDefeated → GameOver, RoundEnded 1회, Result 패널만 보임 | PASS |
| 결과 화면 | 웨이브 14 / 처치 1 / 재화 10 / 시간 0:39 | PASS |
| 재시작 | GameOver→Playing, timeScale 1, HP 999/999·Wave 1 재발행 | PASS |
| 히트스톱 중 일시정지 | 히트스톱(0) → Pause(0) → Resume → timeScale 1 | PASS |
| 일시정지→메뉴 | Paused→Menu, timeScale 1, RoundEnded 미발행, Menu 패널만 보임 | PASS |
| 재진입 | Play 다시 들어가도 GameManager 1개·AudioListener 1개, 이벤트 구독 수 첫 실행과 같음(중복 없음) | PASS |
| 디버그 컴포넌트 | FeedbackDebugKeys·DebugEventPanel·HealthDebugPanel·FakePowerFormula가 MainScene·UIRoot에 없음 | PASS |
| 콘솔 | 한 바퀴 동안 경고·에러 0 | PASS |

일시정지 중 셰이크는 FeedbackDirector가 Paused에서 비우고, 데미지 숫자·그리드 흔들림은 scaled 시간이라 멈춘다(T25).

### 셰이크 때 배경 가장자리

배경 여유는 변마다 0.45유닛 이상이고 셰이크 최대 이동은 0.3유닛(`shakeIntensity` 1)이다. 레이아웃 로직으로 계산한 값(타일은 영역 가운데에서 위아래로 긴 변 × 0.55씩 항상 덮는다 → 위 여유 = 0.55 × 긴 변 − 높이/2, 좌우 여유 = 0.05 × 긴 변):

| 해상도 | 배경 영역(유닛) | 위 여유 | 좌우 여유 |
| --- | --- | --- | --- |
| 1080×1920 | 9.00 × 6.72 | 1.59 | 0.45 |
| 1080×2400 | 9.00 × 8.40 | 0.75 | 0.45 |
| 1080×2400(위 110px 제외) | 9.00 × 8.93 | 0.49 | 0.45 |
| 720×1280 | 9.00 × 6.72 | 1.59 | 0.45 |

### 실기기에서 찾은 버그

S22 Ultra(1080×2316)에서 배경이 전장 아래로 내려왔다가 순간이동하던 문제는 PR #37(배경 타일을 전장 아래 경계에서 SpriteMask로 자름)에서 고쳤다.

## 남은 확인

- T18(작업실3) 병합 뒤 Android 실기기에서 같은 한 바퀴(특히 소리·셰이크 체감, 프레임).
- 체감 결정(셰이크 세기, 히트스톱 순간, 배경 스크롤 속도, Bloom 유지)은 사용자 플레이 후.

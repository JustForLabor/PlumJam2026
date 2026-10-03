# T14 — EnemySpawner

EnemyData별 풀에서 생성해 Init → SetContactRule → Registry.Register 순서로 등록한다. Spawner는 Init 전에 지정한다. Ended 항목은 다음 프레임 LateUpdate에 반환하므로 같은 프레임에 다른 적으로 재사용하지 않는다.

사용자 결정: T14에는 웨이브 1의 최소 고정 간격 SpawnSchedule·WaveData를 포함한다. 난이도 곡선, 웨이브 진행과 보스 주기는 T19의 WaveRules·WaveSchedule로 확장한다. T19 코드를 이번 PR에 함께 넣지 않는다.

## 개인 씬

`Assets/Scenes/Scene_goes00_T14.unity`를 열고 Play한다. Enter 시작, Space 앞 적에 2 피해, P 일시정지, U 이어하기, R 재시작, M 메뉴 복귀. 자동 생성 위치는 `yMax + 0.08 × BattlefieldWorld.height`, X 여백은 한 번만 적용한다. Debug 컨트롤은 Editor·Development Build 전용이다.

## 검증

- 최신 main `3c90630` 포함. 전체 EditMode 결과는 `EditMode-result.json`에 기록한다.
- `VerifyT14.First → 프레임 진행 → Later → 프레임 진행 → Automatic`: 라운드 시작, 중지, 훅 context, 즉시 IsAlive=false, 동일 프레임 재사용 방지, 다음 프레임 반환·재사용, 조용한 정리, 재시작, 자동 생성, 화면 밖 타깃 제외, 메뉴 정리 PASS.
- 실제 Game View 540×960 / 540×1200에서 `ResolutionTiming`: 전장 높이 5.6 / 7.0, 화면 밖 출발·중간 위치·방어선 도달 한 번 PASS. 두 비율 모두 SpeedRatioPerSec=0.08 → 12.5초 도달.
- 활성 적이 남은 상태로 Play 종료: 컴파일 오류 0, Console 오류·경고 0.
- `play-9x16.png`: 개인 씬의 일시정지·활성 적 확인 화면. UI 통합 씬은 별도 Task 범위다.
- 기존 Enemy.SpawnId 계약 및 T07 ComponentPool을 그대로 사용한다. ProjectSettings, 공용 Runtime/Common·Data/Combat은 변경하지 않는다.

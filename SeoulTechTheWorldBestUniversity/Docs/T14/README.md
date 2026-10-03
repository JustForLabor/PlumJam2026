# T14 — EnemySpawner

EnemyData별 풀에서 생성해 Init → SetContactRule → Registry.Register 순서로 등록한다. Spawner는 Init 전에 지정한다. Ended 항목은 다음 프레임 LateUpdate에 반환하므로 같은 프레임에 다른 적으로 재사용하지 않는다.

사용자 결정: T14에는 웨이브 1의 최소 고정 간격 SpawnSchedule·WaveData를 포함한다. 난이도 곡선, 웨이브 진행과 보스 주기는 T19의 WaveRules·WaveSchedule로 확장한다. T19 코드를 이번 PR에 함께 넣지 않는다.

## 개인 씬

`Assets/Scenes/Scene_goes00_T14.unity`를 열고 Play한다. Enter 시작, Space 앞 적에 2 피해, P 일시정지, U 이어하기, R 재시작, M 메뉴 복귀. 자동 생성 위치는 `yMax + 0.08 × BattlefieldWorld.height`, X 여백은 한 번만 적용한다. Debug 컨트롤은 Editor·Development Build 전용이다.

## 검증

- 최신 main `f4d9eb6` 포함. 전체 EditMode 583/583 PASS, 결과는 `EditMode-result.json`에 기록한다.
- `VerifyT14.First → 프레임 진행 → Later → 프레임 진행 → Automatic`: 라운드 시작, 중지, 훅 context, 즉시 IsAlive=false, 동일 프레임 재사용 방지, 다음 프레임 반환·재사용, 조용한 정리, 재시작, 자동 생성, 화면 밖 타깃 제외, 메뉴 정리 PASS.
- 실제 Game View 540×960 / 540×1200에서 `ResolutionTiming`: 전장 높이 5.6 / 7.0, 화면 밖 출발·중간 위치·방어선 도달 한 번 PASS. 두 비율 모두 SpeedRatioPerSec=0.08 → 12.5초 도달.
- 활성 적이 남은 상태로 Play 종료: 컴파일 오류 0, Console 오류·경고 0.
- `play-9x16.png`: 개인 씬의 일시정지·활성 적 확인 화면. UI 통합 씬은 별도 Task 범위다.
- 기존 Enemy.SpawnId 계약 및 T07 ComponentPool을 그대로 사용한다. ProjectSettings, 공용 Runtime/Common·Data/Combat은 변경하지 않는다.

## PR #23 피드백 반영 (2026-10-04)

- IEnemyHook.OnExit와 IEnemySpawner.Spawn 주석: 추가 스폰은 Killed에서만, Despawned에서는 금지. 공개 시그니처 변경 없음.
- 정리 중 Spawn은 한국어 원인·확인 지점을 담은 InvalidOperationException을 던진다. generation 가드·초기화 순서·다음 프레임 반환은 유지한다.
- `VerifyT14.HookGuards` 6개 체크 PASS: reason과 관계없이 Spawn하는 시험 IEnemyHook을 적의 훅 목록에 주입. DespawnAll 중 호출은 예외·LogException 정확히 1회, 그래도 전체 적 정리 및 다음 프레임 반환 완료. Killed 훅의 정상 추가 스폰도 PASS. 시험 훅은 제거하며 prefab을 바꾸지 않는다.
- `VerifyT14.SettingsValidation` 2개 체크 PASS: 필수 참조 누락은 예상 LogError 1회·비활성화, WaveData 값 오류는 ArgumentException 전파. Awake 실패 정책을 분리한 권장 사항도 반영.
- 의도적인 실패 로그는 각각 집계한 뒤 Console을 비우고 새 Play에서 기존 12개 검증 및 전체 EditMode 실행. 정상 시나리오의 컴파일 오류·Console 오류·경고 0.

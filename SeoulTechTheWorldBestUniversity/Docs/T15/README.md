# T15 HP · 방어선

Enemy가 방어선에 도달하면 `EnemyReachedLine(damage)`을 발행하고 HealthController가 PlayerHealth에 피해를 적용합니다. 적과 HP 모듈은 이벤트로 연결하며, 게임 상태 전환은 기존 GameManager가 `PlayerDefeated`를 받아 처리합니다.

- PlayerHealth: 양수 인자만 허용, 피해는 0에서 멈춤, 회복은 최대 HP를 넘지 않음. 사망 뒤에는 피해·회복으로 살아나지 않고 Reset으로만 새 판을 시작합니다.
- HealthController: RoundStarted마다 IUpgradeQuery의 MaxHp 레벨을 다시 읽어 가득 채우고 HealthChanged를 1회 발행합니다. upgrades를 비우면 레벨 0입니다.
- DefaultHealth: BaseMax 5, MaxPerUpgradeLevel 1. MaxAt은 큰 레벨에서도 long으로 계산해 int.MaxValue에서 멈춥니다.
- 이미 사망한 적 도달 이벤트는 추가 HealthChanged·PlayerDefeated를 만들지 않습니다. Current·Max·IsDead를 초기화 전에 읽으면 InvalidOperationException입니다.
- 이벤트 구독·해제는 OnEnable/OnDisable에서 짝을 이룹니다. GameManager·Enemy 구체 클래스를 제품 HP 코드에서 참조하지 않습니다.

## 개인 씬

`Assets/Scenes/Scene_goes00_T15.unity`에 실제 GameManager·ScreenLayout·PlayfieldBounds·HealthController를 둡니다. 개인 디버그 패널은 Start, 적 생성, Heal 2, Pause, Resume, Restart, Menu 버튼을 제공합니다. 적은 실제 Enemy.Step과 방어선 판정으로 도달하고 LineDamage 1을 적용합니다. 디버그 패널은 Editor/Development Build에서만 컴파일합니다.

개인 씬은 공유 NormalEnemy 설정을 복사해 낙하 속도만 0.7로 바꾸며 원본 SO는 수정하지 않습니다. MainScene, ProjectSettings, Packages, 다른 모듈 코드는 변경하지 않습니다.

## 검증 도구

연결된 Unity Editor에서 프로젝트 루트 기준으로 실행합니다.

1. `AgentScripts/BuildT15.cs` → `BuildT15.Build`: 기본 HP 설정과 개인 씬을 생성합니다.
2. 개인 씬 Play 후 `AgentScripts/VerifyT15.cs`를 차례대로 실행합니다.
   - `VerifyT15.Initial`: 실제 Menu → Playing, 시작 HP 5, 초기 이벤트 1회, 실제 적 도달로 1 감소, 회복 클램프.
   - `VerifyT15.DeathAndRestart`: 다섯 도달로 HP 0 → 실제 GameOver → RoundEnded 1회, 사망 뒤 피해·회복 무시, 재시작·일시정지 후 재시작으로 HP 복구.
   - `VerifyT15.SecondRoundAndSubscriptions`: 비활성화 중 피해 구독 해제, 재활성화 후 구독 1회, 다음 판 사망 1회, 활성 적을 남긴 풀 종료 준비.
   - `VerifyT15.UpgradeChecks`: MaxAt 인자·오버플로 경계, 실제 재시작마다 MaxHp 레벨 3→4로 최대 HP 8→9.
3. 활성 적이 남은 상태에서 Play 정지 후 Console을 확인합니다.

PlayerHealthTests는 명세 11개와 추가 경계 5개(회복 최대치 무변경, 회복 잘못된 인자, 잘못된 Reset 상태 보존, 새 판의 사망 재발행, HealthChanged가 사망 이벤트보다 먼저 발행됨)를 포함합니다. 실행 결과는 PR의 확인 방법에 기록합니다.

인터페이스 기준: [T15](https://www.notion.so/fcf8f40df7db83aca9b58132898d6112), [Enemies · Common](https://www.notion.so/8dd8f40df7db820f83eb818b8a59fca7).

## 확인 결과 (2026-10-04)

main 3c90630 포함 상태에서 EditMode 전체 **548/548**, PlayerHealth 신규 **16/16** 통과했습니다. 새 Play에서 위 4단계와 Inspector 실패경로가 모두 PASS했습니다. data 없음·BaseMax 0은 예상 LogError 후 비활성화, MaxPerUpgradeLevel 음수는 ArgumentOutOfRangeException으로 확인했습니다. 예상 오류를 확인해 Console을 지운 뒤 정상 적 도달·활성 풀 항목 Play 정지까지 최종 Console 오류·경고 0입니다.

각 검증 함수는 같은 새 Play 세션에서 위 순서대로 1회 실행합니다. 카운터를 사용하는 SecondRoundAndSubscriptions를 같은 세션에서 반복하면 이전 판 누적 수 때문에 검증기가 실패하므로 다시 Play를 시작해야 합니다.

[EditMode 결과](EditMode-result.json) · [실제 GameOver](T15-gameover.png) · [재시작 HP 5/5](T15-playing.png)
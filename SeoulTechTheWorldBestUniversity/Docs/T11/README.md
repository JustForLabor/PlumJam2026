# T11 — Enemy 낙하·HP·피격·방어선

Notion Enemies/Common의 10/3 결정과 main의 IPlayfield/ITarget 계약을 기준으로 새로 구현했다. T14 자동 스폰, T15 플레이어 HP, T19 웨이브 진행은 이 PR에 포함하지 않는다.

Enemy는 진행도·정규화 X·스폰 높이 오프셋을 저장한다. 매 Step에서 현재 전장과 방어선으로 월드 좌표를 다시 계산하므로 레이아웃 변경에도 상대 위치와 도달 시간을 유지한다. Registry는 화면 밖 적을 조준 후보에서 제외하고 동일 Y에서는 등록 순서를 유지한다. HP는 Core NumberFormat.Compact를 사용한다.

IEnemyHook, IEnemySpawner, Enemy.Spawner와 EnemyExit는 Notion의 공개 API 그대로 제공한다. 훅 예외는 격리하며, 처치 타격은 EnemyHit(hpLeft=0) 후 EnemyKilled를 발행한다. Despawn은 보상·방어선 피해 없이 Ended만 발행한다.

PR #10 M12와 A 결정(2026-10-04)에 따라 ContactPoint(Pivot=0, BottomEdge=1, TopEdge=2)와 EnemyExit(Killed=0, ReachedLine=1, Despawned=2)의 숫자를 명시했다. 기존 에셋의 저장 숫자는 유지하며, ContactPoint의 숫자를 고정하는 TestCase 3개를 추가했다.

`Scene_goes00_T11`을 Play하면 적 세 개가 낙하한다. Space=최전방 적 피격, R=리셋, P=낙하 정지/재개. 개인 씬의 Debug 컴포넌트는 Editor/Development Build에서만 사용한다. MainScene·Core·Layout·ProjectSettings는 수정하지 않았다. Prefabs/Enemies의 NormalEnemy/BossEnemy와 Data/Enemies의 기본 데이터는 A가 통합할 수 있다. 보스 행동은 T20(A) 범위다.

검증: FallRuleTests 10/10, AgentScripts/VerifyT11.Run Play 검증 10항목 성공. 실제 frameCount 증가, 컴파일 오류·Console 오류·경고 0을 확인했다. 스크린샷은 [play.png](play.png).

PR 기준 브랜치는 develop-goes00-C-foundation(T05+T07)이다. T07(#11)은 main에 병합됐다. T05(#12)가 main에 병합되면 이 PR을 main으로 변경한다. 선행 브랜치는 합쳐진 검증 환경이며 새 Task 구현을 포함하지 않는다. T05의 A 결정(10/4)에 따른 빌드 검사 코드 제거·고지 유지도 반영했다.

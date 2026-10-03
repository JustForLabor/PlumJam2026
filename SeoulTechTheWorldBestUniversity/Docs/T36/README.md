# T36 UI 폴리싱

10/4 06:35 A의 확정 범위: 방어선 실드·위험 경고·UiActionButton 눌림 피드백. UIRoot.prefab과 MainScene은 변경하지 않는다. 보스 배너는 이번 작업에서 생략한다.

## MainScene 연결 (A)

씬 루트에 아래 프리팹을 각각 배치한다. 부모가 있다면 위치 0·회전 0·배율 1로 둔다. Overlay Canvas의 자식으로 넣지 않는다.

| 프리팹 | 연결 칸 | 연결 대상 |
| --- | --- | --- |
| `Assets/_Game/Prefabs/UI/DefenseShield.prefab` | `DefenseShieldView.playfield.target` | Layout의 `PlayfieldBounds` |
| `Assets/_Game/Prefabs/UI/DangerWarning.prefab` | `DangerWarningView.playfield.target` | 같은 `PlayfieldBounds` |
| `DangerWarning.prefab` | `DangerWarningView.targets.target` | `EnemyRegistry` |

실드는 매 LateUpdate에 DefenseLineY 바로 위에서 전장 너비를 따라간다. `EnemyReachedLine` 때 0.35초간 깜빡인다. Craft 가로 구분선은 #42의 TurretLine 하단에 남아 실드 아래에 표시된다. 둘은 서로 다른 표시다.

위험 경고는 가장 앞의 살아 있는 적과 방어선 거리가 전장 높이의 20% 이하면 켜지고, 범위 밖이면 즉시 꺼진다. 최신 Layout의 Column 월드 좌표에 가장자리 4개를 맞춘다. 개인 씬에 Layout이 없으면 전장 가장자리를 쓴다. 기존 SortingLayer `UI`에서 실드 order 20, 경고 order 10을 사용한다.

실드·경고는 Playing/Paused에서만 표시하며 Menu/GameOver·비활성화·새 라운드에서 초기화한다. 해상도·Safe Area 변경 뒤에도 최신 좌표를 읽는다. 깜빡임과 버튼 복귀는 unscaled 시간을 쓰며 timeScale을 바꾸지 않는다. 새 이벤트는 발행하지 않는다.

`UiActionButton`은 유효한 왼쪽 포인터를 누르면 기존 배율의 0.95배가 되고, 떼거나 영역을 벗어나면 복귀한다. 버튼 비활성화·상호작용 차단·새 라운드에서도 초기화한다. UiClickSound와 기존 FireNowButtonView의 불발 색 점멸은 그대로 사용한다.

## 확인 범위

- 두 별도 프리팹의 렌더러 연결, 스크립트 GUID와 UI SortingLayer 확인. MainScene·UIRoot·ProjectSettings 변경 없음.
- 사용자 요청에 따라 T36 Play·EditMode 테스트·FPS 측정은 실행하지 않았다. 따라서 9:16·9:20 위치, 60fps, 일시정지·재시작 연출의 실행 확인은 통합 시 필요하다.
- #42에 대한 별도 요청으로 실행한 메뉴→상점·Craft 구분선 Play 확인은 T36 검증 결과가 아니다.
- 프리팹 재작성은 `AgentScripts/BuildT36Polish.cs`의 `Run`을 EditMode에서 호출한다. 배포 에셋은 Unity 기본 스프라이트와 기존 프로젝트 머티리얼을 재사용하며 새 외부 에셋을 반입하지 않는다.

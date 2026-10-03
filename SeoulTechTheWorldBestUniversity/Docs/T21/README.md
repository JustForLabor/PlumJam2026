# T21 메뉴·게임오버·결과

2026-10-04, main `06b2b6d` 기준. [Task](https://www.notion.so/5d18f40df7db82408d4f01d82c1000a7) · [UI 명세](https://www.notion.so/4618f40df7db835daabf819a3520b4af).

UIRoot에 메뉴와 결과 패널을 추가했다. 메뉴의 시작은 StartRequested만 발행하고, 결과의 다시 시작·메뉴는 기존 UiActionButton을 사용한다. 결과 재화는 표시만 한다. GameOver에는 HUD가 숨겨지고, 일시정지에서 메뉴로 나가면 결과를 만들지 않는다.

ResultScreenView는 StateChanged와 RoundEnded 값을 캐시해 도착 순서에 관계없이 갱신한다. Start와 재활성화 때 GameManager가 GameOver이면 LastResult를 읽는다. UIScreenRouter도 재활성화 때 놓친 현재 상태를 복구한다. Duration은 소수 초를 버린 m:ss이며 60분을 넘어도 분을 유지한다. 음수·NaN·무한대는 ArgumentOutOfRangeException이다.

조작 안내 버튼의 `MenuScreenView.guideRequested` 인스펙터 이벤트는 T26 안내 화면 연결 지점이다. 이 Task에는 안내 콘텐츠·ITutorialGate·첫 실행 저장이 없으며 현재 안내 버튼은 시작 요청을 보내지 않는다. T26에서 안내 버튼 연결과 시작 전 안내 게이트를 추가한다. 상점·총 재화 표시는 후속 Task가 붙일 공간을 남겼다.

개인 씬 `Assets/Scenes/Scene_goes00_T21.unity`는 실제 GameManager, Layout, UIRoot와 HUD 수식용 FakePowerFormula만 사용한다. FakePowerFormula는 개인 씬 전용이며 제품 통합 시 A가 IPowerFormula 구현을 연결한다. 전체 게임의 적·그리드 연동은 통합 Task 범위다.

## 검증

- EditMode **491/491 통과**, 그중 UiFormatTests **5/5**. 90초, 0초, 소수 초, 60분 초과, 음수·NaN·무한대 거부 확인.
- `VerifyT21.Menu → Finish → RoutesAndCache`를 540×960과 540×1200에서 실행해 PASS. 실제 GameManager의 Boot→Menu→Playing→GameOver, 결과 Restart, 결과 Menu, Paused→Menu의 결과 미발행·timeScale 복구 확인.
- 웨이브 3·처치 2·획득 재화 12와 실제 Playing 시간이 LastResult 및 네 결과 라벨에 일치. 다시 시작한 라운드의 웨이브 1·처치 1·재화 2로 이전 집계가 덮임.
- RoundEnded→StateChanged, StateChanged→RoundEnded 두 순서, 결과 뷰의 재활성화 LastResult 복구, Router의 비활성 중 상태 변경 복구 PASS.
- 메뉴 시작 요청 1회, 안내 버튼의 시작 미발행, 메뉴 뷰의 구독 재등록 후 동작 확인. 메뉴·결과·일시정지 메뉴 버튼은 실제 GraphicRaycaster와 PointerClick으로 클릭해 화면 내 bounds도 확인.
- 프레임 진행 확인: 1468→1475. 최종 Play 정지 후 컴파일 오류·Console 오류·경고 **0**. 최초 에디터 빌더의 삭제 후 참조 오류를 수정하고 재생성 및 최종 검증을 다시 수행했다.
- T07 ComponentPool blob `16f7b56a09a5cff693f10252821adeb4d6455029` 유지. 라이선스·폰트 원문·ProjectSettings·MainScene 변경 없음.

재생성: Unity CLI `run_script`로 `AgentScripts/BuildT21.cs`, entry `BuildT21.Run`. 검증 스크립트는 Assets 밖에 있어 Player에 포함되지 않는다. 검증 시 VerificationSession.Begin/End와 T16GameView.Portrait16/Portrait20/Restore로 배경 실행과 해상도를 임시 조절한 뒤 복구한다.

![메뉴 9:16](menu-9x16.png)
![결과 9:16](result-9x16.png)
![메뉴 9:20](menu-9x20.png)
![결과 9:20](result-9x20.png)

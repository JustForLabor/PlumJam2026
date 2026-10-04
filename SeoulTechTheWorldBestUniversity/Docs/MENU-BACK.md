# 메뉴 뒤로가기 종료

메인 메뉴에서 뒤로가기(Escape)를 누르면 Android Toast로 종료 안내를 표시한다. 2초 안에 한 번 더 누르면 Application.Quit으로 종료한다. 2초가 지나면 다음 입력은 첫 번째 입력이다. Editor에서는 Application.Quit이 Play를 종료하지 않는다.

상점 등 표시 중인 CanvasGroup 오버레이가 있으면 메뉴의 종료 입력을 받지 않는다. MenuScreenView는 상점 Update보다 먼저 입력을 확인하므로, 상점 닫기 입력이 메뉴의 첫 종료 입력으로 재사용되지 않는다. 메뉴가 숨겨지거나 게임 상태가 바뀌거나 앱이 일시정지하면 대기 입력을 초기화한다. prefab·UI 배치·GameState·timeScale은 바꾸지 않는다.

확인: DoubleBackExitTests의 6개 NUnit 테스트를 standalone Mono에서 실행해 6/6 통과했다. 현재 Unity 컴파일 응답 파일과 참조 어셈블리를 사용해 Game.Logic·Game.Runtime 전체를 컴파일했고, UNITY_EDITOR를 제거한 UNITY_ANDROID 조건의 Game.Runtime도 컴파일 오류 없이 통과했다. Unity Play와 실제 Android 종료·Toast 표시는 실행하지 않았다.

기기에서 확인할 흐름: 메뉴 첫 뒤로가기는 안내만 표시 → 2초 안의 두 번째 입력은 종료. 2초가 지난 입력은 안내부터 다시 표시. 상점에서 뒤로가기는 상점만 닫으며, 그 뒤 메뉴에서 다시 두 번 눌러야 종료. 게임·일시정지 화면에서는 메뉴 종료 기능이 동작하지 않음.

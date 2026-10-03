# T26 — BGM·UI 클릭음

사용자 요청과 최신 [UI 문서](https://www.notion.so/4618f40df7db835daabf819a3520b4af)의 10/4 범위 축소를 적용한다. 조작 안내 오버레이·3단계 제스처·ITutorialGate·첫 실행 저장은 이번 구현에 포함하지 않는다. 조작 안내/스킬 버튼의 MainScene 인스턴스 비활성화는 A의 T17 범위다. [T26 Task](https://www.notion.so/4a48f40df7db8269b9ab81dbc32588e9)에는 이전 전체 명세가 남아 있다.

## B에게 전달할 BGM

| BgmId | 클립 경로 | 길이·템포 | 개인 씬 entry volume |
| --- | --- | --- | --- |
| Menu = 1 | Assets/_Game/Art/T26/Audio/MenuBgm.wav | 20초·96 BPM | 0.65 |
| Battle = 2 | Assets/_Game/Art/T26/Audio/BattleBgm.wav | 15초·128 BPM | 0.65 |

두 곡 모두 stereo 44.1kHz PCM16 원본, Streaming/Vorbis(quality 0.75) 임포트, 원본 피크 약 0.65로 여유를 둔다. AudioManager의 bgms에 위 두 항목을 연결하면 된다. Feedback.prefab·SfxLibrary·AudioManager 소스는 이번 Task에서 수정하지 않는다. 연결 예시는 개인 씬 `Assets/Scenes/Scene_goes00_T26.unity`와 `AgentScripts/BuildT26.cs`에 있다. MainScene의 실제 연결은 B/A가 수행한다.

`BgmStateRelay`는 UIRoot에서 Menu 진입 → `AudioManager.PlayBgm(BgmId.Menu)`, RoundStarted → `PlayBgm(BgmId.Battle)`을 호출한다. 일시정지·게임오버는 현재 곡을 유지하고, 재활성화 시 실제 GameManager 상태를 읽는다. 페이드 0.5초·루프·음량·음소거는 AudioManager 책임이다.

`UiClickSound`는 메뉴·일시정지·결과 및 HUD 일시정지 버튼 8곳에서 `AudioManager.PlaySfx(SfxId.UiClick)`을 직접 호출한다. AudioManager가 없으면 무시한다. 발사·스킬 버튼은 게임플레이 효과음과 겹치지 않게 제외한다. 새 SfxId/BgmId가 없고 기존 번호를 변경하지 않는다.

## 출처·재생성

두 BGM은 `AgentScripts/BuildT26Music.cs`의 코드로 직접 파형 합성한 음악이다. 외부 녹음·샘플·음원·악보를 반입하지 않았다. 합성 코드와 MIDI 음정·리듬 패턴을 저장소에 보존한다. 새로운 외부 라이선스 원문이 없으며 기존 폰트·TMP·라이선스 고지는 유지한다.

`BuildT26Music.Run`은 두 WAV를 덮어쓴다. `BuildT26.Run`은 UIRoot에 멱등하게 클릭음/전환 컴포넌트를 추가하고 개인 씬을 만든다. MainScene·ProjectSettings를 수정하지 않는다.

## 검증 (2026-10-04)

- `VerifyT26.Assets`: 두 WAV PCM16·stereo·44100Hz, 디코딩 원본 무음/포화 없음, 루프 양 끝 0, Streaming/Vorbis 설정 PASS. RMS Menu 0.1262 / Battle 0.1166, 피크 둘 다 0.64999.
- 실제 Play 프레임 진행 후 `VerifyT26.Flow`: Menu/Battle 출력 파형, 시작·메뉴 복귀 전환, 두 곡 루프 경계 반복, timeScale=0에서 Battle 재생 샘플 진행, GameOver·재시작 유지 PASS.
- 실제 UI 클릭음 재생, 컴포넌트 비활성화 시 리스너 해제·재활성화 시 1회 등록, BGM Relay 구독 해제·재활성 상태 복구 PASS.
- AudioManager 없는 T21 개인 씬에서 `VerifyT26.NoManager`: 버튼 클릭·라운드 시작 및 static BGM/SFX 호출 정상, 오류 없음.
- 전체 EditMode 576/576 PASS. 정상 Play 종료 후 컴파일 오류·Console 오류·경고 0. 전체 meta GUID 중복 없음.
- 검증은 Unity 출력 파형/샘플 위치를 측정한다. Android 실기기 스피커 청취와 최종 믹싱은 별도다. 시각 화면 구성 변경은 없다.

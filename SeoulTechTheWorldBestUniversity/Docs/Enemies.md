# 적·웨이브·플레이어 HP 모듈

첨부 명세의 C 담당 범위를 구현했다. Core 계약과 기존 Enemies 이벤트 파일은 변경하지 않았다.

## 실행

`Assets/_Game/Scenes/EnemyModuleDemo.unity`를 열고 Play를 누른다.
왼쪽 개발용 패널에서 Start / Restart, Fire power 4 / 64, Pause / Resume, Menu를 조작한다.
적 머리 위 숫자는 현재 HP이고 빨간 선은 방어선이다. 기본 최대 HP는 5이며 30초마다 웨이브가 증가하고 5웨이브마다 보스가 한 번 등장한다.
이 씬의 EnemyModuleDemo는 독립 검증용으로 Core 상태 이벤트를 발행한다. 실제 게임에서는 GameManager와 PlayfieldBounds를 연결하고 이 컴포넌트는 사용하지 않는다.

## 실제 씬 연결

1. Enemies 오브젝트에 EnemyRegistry, EnemySpawner, HealthController를 부착한다.
2. EnemySpawner의 playfield에는 IPlayfield 구현 컴포넌트를, registry에는 같은 오브젝트의 EnemyRegistry를 연결한다.
3. waveData에는 `Assets/_Game/Data/Enemies/DefaultWaves.asset`, contactRule에는 `PivotContact.asset`를 지정한다. poolRoot는 선택 사항이다.
4. HealthController의 data에는 `DefaultHealth.asset`를 지정한다. upgrades는 선택 사항이며 없으면 강화 레벨 0이다.
5. 발사·탄의 ITargetProvider 참조에는 EnemyRegistry를 연결한다. 보스 확장 컴포넌트는 IEnemyHook을 구현하고 IEnemySpawner에 EnemySpawner를 연결한다.
6. GameManager는 RoundStarted 이후 Playing 상태 이벤트를 발행하고 PlayerDefeated를 받으면 GameOver로 전환한다.

## 구현 판단

- Logic은 UnityEngine에 의존하지 않으며 Tick과 주입된 System.Random으로 진행한다. WaveSchedule은 설정을 복사해 외부 수정의 영향을 막는다.
- Start는 웨이브 시작 이벤트를 즉시 발행한다. 출력 목록을 받는 첫 Tick(0 포함)에서 즉시 스폰 요청을 전달한다.
- X01은 WaveSchedule에서 좌우 여백을 한 번 반영한다. Spawner는 `xMin + width * X01`로 변환한다. 첨부 문서의 중복 여백 계산을 적용하지 않았다.
- 웨이브 끝 시각은 다음 웨이브에 속한다. 큰 dt에서 각 웨이브와 요청이 순서대로 처리되며 경계의 일반 적은 중복 생성되지 않는다.
- 보스 웨이브에도 일반 적이 등장하고 보스 생존 여부와 무관하게 시간이 진행된다. 보스 HP·속도 배율은 1이며 보스 목록은 순환한다.
- 현재 방어선과 최초 스폰 Y의 거리로 매 Step 이동량을 계산한다. 레이아웃 변경 때 적 위치를 재배치하지 않는다.
- HP 실제 감소량은 기존 HitRule을 사용한다. 사망 시 IsAlive를 먼저 해제해 훅이나 이벤트의 재진입으로 중복 처치하지 않는다.
- Registry는 Step 대상의 스냅샷을 역순 처리한다. 훅에서 분열·전체 제거가 발생해도 같은 프레임에 추가된 적을 중복 처리하지 않는다.
- 사망·도달한 적은 Ended 때 Registry에서 빠지고 즉시 숨겨진다. 풀 반환은 종료 프레임 이후 LateUpdate에서 수행한다. 라운드 재시작도 이 지연을 유지한다.
- DespawnAll은 처치 보상·방어선 피해 이벤트를 발행하지 않는다. OnExit(Despawned)와 Ended는 정리를 위해 호출하며 제거 중의 추가 스폰은 억제한다.
- ComponentPool은 비활성 보관 부모에서 생성하고 위치를 배치한 뒤 활성화한다. 사전 생성은 N개를 동시에 얻은 뒤 반환한다. 외부 풀 항목과 이중 반환은 예외로 차단한다.
- 수치 기본값은 명세의 제안값이다. SO에서 조정할 수 있다. 보스의 별도 행동·분열 규칙은 확장 훅까지만 제공한다.

## 아트와 폰트

검증용 스프라이트는 이 프로젝트에서 생성한 단순 사각형이며 외부 그림을 사용하지 않았다.
HP 숫자는 프로젝트의 Pixel Perfect 패키지 샘플에 포함된 RobotoCondensed-Bold를 사용한다. 함께 복사한 `Assets/_Game/Art/Enemies/Roboto-LICENSE.txt`를 유지한다(Apache 2.0).
TextMeshPro 필수 리소스를 정식 unitypackage로 불러왔다. 해당 폴더의 라이선스 파일을 유지한다.
한글 UI 폰트와 완성 아트는 아직 적용하지 않았다. 앞서 조사한 Pretendard 및 Kenney CC0 팩은 별도 교체 후보다.

## 검증

2026-10-03 Unity 6000.0.42f1에서 기존 Core 포함 EditMode 66개 전부 통과했다.
실제 Play 모드에서 프레임 증가, 적 낙하, 최하단 및 동률 타깃 순서, 부분 피격·처치, 즉시 타깃 제거, 같은 프레임 재사용 방지, 이후 풀 재사용·HP 라벨 초기화, 방어선 피해, 일시정지, 재시작, 패배 1회, 보상·피해 없는 전체 제거를 확인했다.
씬에서 두 해상도로 직접 조작하는 확인은 추가 수동 확인 항목이다. 거리별 도달 시간 불변성은 Logic 테스트로 검증했다.

재현 도구는 프로젝트 루트 `AgentScripts/`에 있다. Unity CLI의 `run_script --file ...`로 실행한다. 테스트 씬을 열고 플레이할 때는 에디터 자동 틱과 배경 실행을 켜고, 완료 후 Play 모드를 종료한다.
BuildEnemyDemo는 기본 SO와 프리팹을 다시 쓰므로 튜닝 후 재실행하지 않는다.

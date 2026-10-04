# 머지 블래스터 (Merge Blaster)

> **PlumJam 2026** 출품작 · 서울과기대 3인 팀 · Android·Windows 세로 게임 · **v1.1**

2048 방식으로 블록을 합쳐 큰 숫자를 만들고, 그 숫자를 미사일 위력으로 쏘아 내려오는 적을 막는 **머지 디펜스 슈팅** 게임입니다.
화면 위쪽은 전장, 아래쪽은 4×4 그리드입니다. 블록을 모을수록 강한 한 발을 쏠 수 있지만, 오래 모으면 적이 방어선에 닿습니다.

---

## 목차

- [플레이 방법](#플레이-방법)
- [게임 규칙](#게임-규칙)
- [상점 업그레이드](#상점-업그레이드)
- [알려진 문제](#알려진-문제)
- [개발 환경](#개발-환경)
- [프로젝트 열기·실행](#프로젝트-열기실행)
- [빌드](#빌드)
- [폴더 구조](#폴더-구조)
- [코드 구조](#코드-구조)
- [팀](#팀)
- [협업 규칙](#협업-규칙)
- [크레딧·라이선스](#크레딧라이선스)

---

## 플레이 방법

| 조작 | 동작 |
| --- | --- |
| 그리드 스와이프(상·하·좌·우) | 블록 전체 이동, 같은 숫자끼리 병합 |
| **발사** 버튼 | 그리드에서 가장 큰 숫자 블록 하나를 미사일로 쏨 |
| 일시정지 버튼(HUD 오른쪽 위) | 일시정지·재개·메뉴로 나가기 |
| 메뉴 **상점** 버튼 | 판 사이에 재화로 업그레이드 구매 |
| 메인 메뉴에서 뒤로가기(Windows는 Esc) 2초 안에 두 번 | 게임 종료(첫 번째는 안내만) |

Windows(`MergeBlaster.exe`)에서는 마우스로 조작합니다. 그리드 위에서 드래그하면 스와이프, 버튼은 클릭입니다.

1. 스와이프로 블록을 합쳐 큰 숫자를 만듭니다.
2. 적이 다가오면 **발사**를 눌러 가장 큰 블록을 쏩니다. 포대는 화면 가운데에 고정되어 있고 미사일이 알아서 적을 노립니다.
3. 적이 방어선에 닿으면 하트가 줄어듭니다. 하트가 0이 되면 게임 오버입니다.
4. 처치한 적만큼 재화를 얻고, 상점에서 업그레이드해 다음 판을 더 멀리 갑니다.

---

## 게임 규칙

### 그리드 (Craft)

- 기본 4×4. 유효한 이동마다 블록이 1개 생기고, 한 번 이동에 블록당 한 번만 병합됩니다.
- 그리드가 가득 차면 생성만 멈춥니다(게임 오버 아님). 그리드가 완전히 비면 즉시 2개를 채웁니다.
- 블록 레벨 상한은 없습니다. 짧은 시간 안에 연속으로 병합하면 콤보가 쌓여 병합음 음정이 올라갑니다.

### 발사·위력 (Combat)

- **블록에 보이는 숫자 = 실제 위력**입니다(기본 데미지 × 레벨 배율 1·2·4·8…). 기본 데미지는 2라서 블록은 2·4·8…로 보입니다.
- 발사는 버튼을 눌렀을 때만 합니다. 연타를 막는 최소 간격은 1초입니다. 그리드가 비어 있으면 불발(그리드 흔들림·효과음)입니다.
- 미사일은 방어선에 가장 가까운 적을 노리는 유도탄입니다. 적이 없으면 포대 위에서 대기했다가 적이 나타나면 출격합니다.
- 위력이 적 HP 이상이면 처치하고, 남은 위력은 다음 적에게 넘어갑니다(이월). 위력이 모자라면 HP를 `max(1, 위력 ÷ 2)`만큼 깎습니다.

### 적·웨이브 (Enemies)

- 웨이브는 30초이고, 일반 적은 웨이브마다 **10마리로 고정**입니다.
- 적 HP는 웨이브마다 **×1.12**(복리)로 오릅니다. 일반 적 HP는 1웨이브 3 → 10웨이브 8 → 20웨이브 26 → 30웨이브 80입니다(T45 1차 조정, 10/5).
- 낙하 속도는 웨이브마다 **+3%**(복리)씩 빨라지고 **2배**에서 멈춥니다(25웨이브부터). 보스도 같은 배율로 빨라집니다.
- 10웨이브마다 보스 웨이브입니다. **일반 적 10마리 + 보스 1마리**가 나오며, 보스가 웨이브 시작과 함께 먼저 나옵니다. 보스 HP는 그 웨이브 일반 적 HP의 5배(10웨이브 40, 20웨이브 130)이고 처치 보상은 10입니다.
- 적이 화면 비율과 관계없이 같은 시간에 방어선에 닿도록, 속도는 '이동 거리 비율/초'로 정합니다.

---

## 상점 업그레이드

재화는 처치 보상의 합입니다(일반 적 1, 보스 10). 중간에 메뉴로 나가도 번 재화는 남습니다. 업그레이드 효과는 다음 판 시작 때 적용됩니다.

5종 모두 **레벨 상한이 없습니다.** 아래 목록의 비용을 다 쓴 뒤에는 한 단계마다 **마지막 비용 × 1.5**씩 오릅니다(반올림, 예: 기본 데미지 6단계 180 → 7단계 270 → 8단계 405).

| 항목 | 효과(레벨당) | 효과 상한 | 목록 비용(그 뒤 × 1.5씩) |
| --- | --- | --- | --- |
| 기본 데미지 | 기본 데미지 +1 (블록 숫자도 함께 오름) | 없음 | 15 · 30 · 50 · 80 · 120 |
| 최대 HP | 하트 +1 (기본 5) | 하트 99 | 10 · 20 · 35 · 55 · 80 |
| 리필 블록 | 빈 그리드를 채우는 블록 +1 (기본 2) | 그리드 칸 수(16) | 25 · 60 |
| 치명타 확률 | 치명타 확률 +5% (치명타 = 위력 2배) | 100%(20레벨) | 20 · 40 · 70 · 110 · 160 |
| 대기 미사일 칸 | 포대 위에 대기할 수 있는 미사일 +1 (기본 1) | 없음 | 20 · 45 · 80 |

효과 상한에 닿은 뒤에도 살 수는 있지만 효과는 더 오르지 않습니다. 밸런스 측정 기록은 [`Docs/T34/README.md`](SeoulTechTheWorldBestUniversity/Docs/T34/README.md)에 있습니다(상한 제거·적 수 고정 이전 기준).

---

## 알려진 문제

- [#76](https://github.com/JustForLabor/PlumJam2026/issues/76) 최대 HP를 많이 올리면 하트 줄이 화면 밖으로 넘칩니다.
- 그 밖의 버그는 [GitHub Issues](https://github.com/JustForLabor/PlumJam2026/issues)에서 확인할 수 있습니다.

---

## 개발 환경

| 항목 | 버전·설정 |
| --- | --- |
| 엔진 | **Unity 6000.0.42f1** |
| 렌더링 | URP 17.0.4 (2D, Bloom) |
| 입력 | Input System 1.13.1 |
| UI | UGUI + TextMeshPro (한글 SDF 폰트) |
| 테스트 | Unity Test Framework 1.4.6 (EditMode) |
| 대상 | Android: 세로 고정, IL2CPP · ARM64, 60fps<br>Windows: x64, Mono, 창 모드(모니터 높이의 85%, 450:960 비율 유지) |

---

## 프로젝트 열기·실행

1. Unity Hub에서 **6000.0.42f1**로 `SeoulTechTheWorldBestUniversity` 폴더를 엽니다.
2. `Assets/Scenes/MainScene.unity`를 열고 Play를 누릅니다.
3. Game 뷰는 세로 비율(예: 1080×1920)로 맞춥니다.

| 씬 | 용도 |
| --- | --- |
| `MainScene` | 통합 씬. 메뉴 → 플레이 → 게임 오버 → 재시작 전체 흐름 |
| `Scene-chodragon04` | B 개인 씬 (Craft·Layout·Feedback 단독 확인) |
| `Scene_goes00_T*` | C 개인 씬 (Task별 UI·적 확인) |

### 테스트

`Window > General > Test Runner > EditMode`에서 전체 실행합니다. 테스트는 순수 C# 로직(`Game.Logic`)만 대상으로 합니다.

---

## 빌드

현재 버전은 **1.1**(versionCode 11)입니다. 배포 파일은 `MergeBlaster_v1.1_<MMdd-HHmm>.apk`(Android)와 `MergeBlaster_v1.1_Win64.zip`(Windows, 압축을 풀고 `MergeBlaster.exe` 실행)입니다.

### Android APK

APK는 `tools/release-apk.sh`(Git Bash)로 만듭니다.

```bash
tools/release-apk.sh build 1.1 --dry-run
```

```bash
tools/release-apk.sh build 1.1 --project <짧은 경로의 별도 worktree>/SeoulTechTheWorldBestUniversity
```

```bash
tools/release-apk.sh publish 1.1 <APK 경로> --dry-run
```

- APK 이름은 `MergeBlaster_v<버전>_<MMdd-HHmm>.apk`, 버전은 0.9(RC) · 1.0(최종) · 1.1 이후(수정판)이고 versionCode는 버전 × 10입니다.
- `build`는 버전을 Player Settings에 반영한 뒤 일반 빌드(Development 끔)를 하고, Unity가 바꾼 부산물 파일을 되돌립니다.
- 빌드는 `Assets/_Game/Editor/AndroidBuild.cs`의 `AndroidBuild.BuildRelease`를 batchmode로 부릅니다.
- `publish` 명령은 main에 `v<버전>` 태그를 달고 GitHub Release(제목 `머지 블래스터 v<버전>`)에 APK를 첨부합니다. `--dry-run`으로 먼저 확인하세요.
- 16KB 페이지 기기 대응은 `tools/check-android-16kb.py <APK>`로 확인합니다(arm64 라이브러리 정렬 검사).
- 자세한 옵션과 주의 사항(긴 경로, 열려 있는 에디터와 같은 폴더 금지 등)은 스크립트 머리 주석에 있습니다.

### Windows

- 빌드 스크립트는 없습니다. Unity에서 대상 Windows x64(Mono, Development 끔)로 빌드하면 실행 파일 `MergeBlaster.exe`가 나옵니다.
- 창 모드로 실행되며, 시작할 때 모니터 높이의 85%에 맞춰 450:960 비율로 창 크기를 정합니다(`StandaloneWindowSizer`). 해상도를 읽지 못하면 기본 450×960 창을 씁니다.

---

## 폴더 구조

```text
PlumJam2026/
├─ tools/
│  ├─ release-apk.sh              # APK 빌드·배포
│  └─ check-android-16kb.py       # APK 16KB 정렬 검사
└─ SeoulTechTheWorldBestUniversity/   # Unity 프로젝트
   ├─ Assets/
   │  ├─ Scenes/                  # MainScene, 개인 씬
   │  ├─ StreamingAssets/Legal/   # 폰트·패키지 라이선스 원문
   │  └─ _Game/
   │     ├─ Art/                  # 스프라이트·폰트·사운드
   │     ├─ Data/                 # ScriptableObject 설정(밸런스·연출 수치)
   │     ├─ Editor/               # 빌드 스크립트
   │     ├─ Prefabs/              # CraftGrid, UIRoot, Feedback 등
   │     ├─ Scripts/
   │     │  ├─ Logic/             # 순수 C# 규칙 (Game.Logic, UnityEngine 참조 없음)
   │     │  └─ Runtime/           # MonoBehaviour·연출·입력 (Game.Runtime)
   │     └─ Tests/EditMode/       # Logic 단위 테스트
   ├─ AgentScripts/               # 에셋 생성·검증용 에디터 스크립트
   └─ Docs/T##/                   # Task별 작업 기록·검증 결과
```

---

## 코드 구조

- **모듈:** Core · Craft · Layout · Combat · Enemies · Feedback · UI · Meta. 모듈마다 `Logic/`와 `Runtime/` 아래에 같은 이름의 폴더가 있습니다.
- **Logic / Runtime 분리:** 게임 규칙(그리드 이동·병합, 위력 계산, 웨이브 수치, 상점 구매 등)은 `Game.Logic`(엔진 참조 없음)에 두고 EditMode 테스트로 확인합니다. 화면·입력·소리는 `Game.Runtime`이 맡습니다.
- **이벤트:** 모듈 사이 통신은 정적 `EventManager`(partial class)로 합니다. 구독은 `OnEnable`, 해제는 `OnDisable`에서 짝을 맞춥니다.
- **의존성 주입:** 다른 모듈은 구체 클래스가 아니라 인터페이스로 참조합니다. 인스펙터에서 `InterfaceRef<T>`로 연결합니다.
- **설정:** 밸런스·연출 수치는 코드가 아니라 `Assets/_Game/Data`의 ScriptableObject로 조절합니다.
- **오류 처리:** 잘못된 인자나 초기화 전 접근은 예외로 알립니다. 인스펙터 연결이 빠지면 `LogError` 후 컴포넌트를 끕니다.

---

## 팀

| 역할 | GitHub | 담당 모듈 |
| --- | --- | --- |
| **A** (팀장·통합) | [@JustForLabor](https://github.com/JustForLabor) | Core · Combat · 통합(MainScene, ProjectSettings) · 빌드 |
| **B** | [@chodragon04](https://github.com/chodragon04) | Craft(그리드·스와이프) · Layout · Feedback(연출·사운드) · Meta 상점 · 밸런스 |
| **C** | [@goes00](https://github.com/goes00) | Enemies · UI · Meta(저장·재화) · Common · 아트(T05) |

---

## 협업 규칙

- **브랜치:** 담당자별 `develop-<GitHub ID>-<Task>` 브랜치에서 작업하고 main으로 PR을 올립니다. 병합은 A가 합니다.
- **씬:** 각자 개인 씬에서 작업합니다. `MainScene`과 `ProjectSettings`는 A만 고칩니다.
- **PR:** 요약 · 관련 Task · 변경 내용 · 인터페이스 영향 · 확인 방법 · 리뷰어에게 · 셀프 체크 순서의 팀 템플릿을 씁니다.
- **버그:** 교차 테스트에서 찾은 버그는 GitHub Issues에 `bug` 라벨과 담당자를 달아 기록하고, 수정 PR 본문에 `Fixes #번호`를 적습니다.
- **문서:** 결정 사항·모듈 인터페이스·Task 보드·변경 로그는 팀 Notion이 정본입니다. Core 계약은 main의 코드가 최종 기준입니다.

---

## 크레딧·라이선스

- **스프라이트·효과음·BGM:** 프로젝트 안의 에디터 스크립트(`AgentScripts/`)로 직접 생성했습니다. 외부 이미지·음원 샘플은 쓰지 않았습니다.
- **폰트**
  - [Pretendard](https://github.com/orioncactus/pretendard) Bold — SIL OFL 1.1 (한글 UI)
  - [Black Ops One](https://github.com/google/fonts/tree/main/ofl/blackopsone) — SIL OFL 1.1 (블록 숫자·장식 문구)
  - Roboto Condensed Bold — Apache License 2.0 (적 HP 숫자)
  - Liberation Sans — SIL OFL 1.1 (TextMesh Pro 기본 리소스)
- **Unity 패키지:** Unity Companion License 등 각 패키지 라이선스를 따릅니다.
- 라이선스 원문과 제3자 고지는 [`Assets/StreamingAssets/Legal/`](SeoulTechTheWorldBestUniversity/Assets/StreamingAssets/Legal/)에 있습니다(`ThirdPartyNotices.txt`).
- 제작 과정에서 AI 도구(디자인 참고 이미지 생성, 코드 작성 보조)를 사용했습니다.

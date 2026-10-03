# T05 · 아트 에셋과 한글 폰트

사용자가 제공한 2026-10-03 시안을 기준으로 검정 배경, 선명한 빨강, 따뜻한 흰색, 각진 타일과 기하학적 적을 준비했습니다. `Assets/_Game/Scenes/Scene_goes00_T05ArtPreview.unity`를 열면 확인할 수 있습니다. **정적 아트 미리보기**이며 버튼·머지·전투는 각 담당 Task에서 연결합니다.

![T05 아트 미리보기](art-preview.png)

## 아트 톤

| 역할 | 색 | 사용 |
|---|---|---|
| 배경 | `#090A0A` | 전장·그리드 배경 |
| 강조 | `#FF2B25` | 하트·적 마름모·발사·장전 강조 |
| 글자 | `#F4F2ED` | 숫자·일반 라벨·포대 |
| 보조 | `#9D9E9D` | 윤곽·보조 라벨 |

색은 시각적 강조입니다. `TileData`에 색 속성을 추가하거나 색 매칭 규칙을 만들지 않습니다. 8처럼 밝은 타일은 검정 숫자, 어두운 타일은 흰 숫자를 사용합니다. 높은 레벨은 장전 테두리·위력 숫자로 표현하며 빨강만으로 정보를 전달하지 않습니다. 시안의 `+ BLOCK`·NEXT는 현재 결정된 생성 규칙에 없는 조작이므로 미리보기에는 즉시 발사와 양옆 스킬 2개를 배치했습니다.

## 통합 담당자에게

- 카탈로그: `Assets/_Game/Data/UI/T05ArtTheme.asset`. `Game.UI.PlumJamArtTheme`은 색·폰트·스프라이트 참조만 가진 SO입니다. 전투·입력·레이아웃 로직은 없습니다.
- B/C 공통 숫자: `Art/T05/Fonts/PJ Display SDF.asset`. Black Ops One의 프로젝트 SDF 변환본이며 숫자·WAVE·POWER에 사용합니다. 한글은 PJ Korean UI SDF로 fallback됩니다.
- C 한글 UI: `Art/T05/Fonts/PJ Korean UI SDF.asset`. Pretendard의 프로젝트 SDF 변환본입니다. 한글 UI에는 직접 지정하세요. Dynamic·Multi Atlas이며 실제 사용 문구를 미리 등록했습니다. 새 문구는 로딩 단계에서 `HasCharacters(..., tryAddCharacter: true)`로 준비하면 첫 표시 지연을 줄일 수 있습니다. 이 TMP 버전의 `TryAddCharacters`는 이미 등록된 글자만 전달하면 false를 반환합니다. TMP 기본 글꼴은 유지하며, 출처 버전이 불명확한 미사용 EmojiOne 기본 sprite fallback만 해제했습니다.
- B 타일: `TileDark`, `TileRed`, `TileLight`, `TileLoaded`, `TileEmpty`, `TileFrame`. 숫자를 이미지에 굽지 않아 어떤 레벨에도 같은 타일을 재사용합니다. `Image.Type.Sliced`, border 28px. 참조 미리보기는 `pixelsPerUnitMultiplier=0.4`; 최종 UI 스케일에 맞춰 조정하세요.
- A Combat: `Turret` + 빨간 `TurretCore`, `Projectile`, `EnemyBullet`. 중립 흰색 스프라이트를 `SpriteRenderer.color`/`Image.color`로 tint합니다. 실제 발사체 궤도·대기열은 Combat 계약을 따릅니다.
- C Enemies: `Prefabs/Enemies/T05NormalDiamond.prefab`, `T05BossHex.prefab`. SpriteRenderer Visual과 HP 표시용 TMP 라벨만 가진 아트 프리팹입니다. Enemy·EnemyData·Spawner에는 의존하지 않습니다. T11이 이 아트를 조합해 동작 프리팹을 제공합니다.
- C HUD: `Heart`, `Pause`, `Plus`, `GaugeRing`, `SkillBurst`, `SkillPierce`. GaugeRing은 타이머 표시용 소재이며 표시 동작은 UI 담당입니다. SkillPierce는 시안용 후보 아이콘으로 스킬 의미가 확정되면 교체 가능합니다.
- B Feedback: 반복 가능한 `Starfield`와 `HazardStripe`, `Audio/*.wav` 8종(UiClick, Merge, Fire, Hit, EnemyKill, Misfire, BossWarning, LineHit). 합성 기본음이며 최종 음정·볼륨·동시 재생·BGM은 T22/T26/T35에서 조정합니다.

## 임포트 기준

픽셀 아트가 아닌 선명한 기하학 아트입니다. 스프라이트 PPU=256, Bilinear, Mip Maps 끔, 투명 여백 유지(Full Rect), 손실 압축 없음. 대부분 128/256px이며 배경은 512px입니다. 전장 열 폭 9유닛에 맞춰 최종 크기는 Layout 앵커/Visual 스케일로 설정하세요. Point 필터·Pixel Perfect·카메라 설정을 프로젝트 전체에 적용하지 않았습니다. SO 수치·MainScene·ProjectSettings·Packages·게임 계약은 변경하지 않았습니다.

효과음은 44.1kHz mono PCM16, Decompress On Load, Force To Mono입니다. BGM은 포함하지 않습니다. 음원 합성 레벨은 클리핑 검사했지만 최종 볼륨 믹싱과 실기기 청취는 별도입니다.

추가 효과음 6종: BossKill, GameOver, GameStart, MergeBig, UiBack, WaveStart. 기존 8종과 합쳐 14종이며, 사용자 요청으로 비교용 UiBack_2x는 삭제했습니다. 추가 클립의 출처는 사용자가 제공한 파일입니다. 기존 합성 코드가 이 6종을 재생성하지는 않습니다. 게임 이벤트 재생 연결은 T22 담당 범위입니다.

2026-10-04 검증: 일회성 검증 스크립트로 6종의 mono·44.1kHz, 디코딩·파형·GUID 유일성·기존 AudioImporter와 동일한 설정을 확인했습니다. 같은 스크립트의 실제 Play AudioSource의 출력 파형, 재생 샘플 위치 진행, 6종 정상 종료 PASS. Console 오류·경고 0. UiBack의 PCM16 피크 0.950012는 0.95의 양자화 반올림이므로 검증에 1/32768 허용치를 적용했습니다. 청취 취향·최종 믹싱·Android 스피커 출력은 이 측정의 범위 밖입니다. 일회성 스크립트 `VerifyT05Audio.cs`는 측정 후 삭제했고(10/4 A 결정, 중복 검사·전체 meta 반복 탐색), 측정값은 [AUDIO-VERIFY.json](AUDIO-VERIFY.json)에 남아 있습니다. 효과음 형식·피크 검사는 `VerifyT05Art`가 14종 전부에 대해 계속 수행합니다.

## 재생성·검증

프로젝트 루트 기준:

```text
unity command run_script --format json -- --file AgentScripts/BuildT05Art.cs
unity command run_script --format json -- --file AgentScripts/VerifyT05Art.cs
```

생성 스크립트는 T05 에셋·아트 전용 프리팹·정적 미리보기를 다시 만듭니다. 수동 수정한 T05 이미지/프리팹/씬은 재생성 시 덮어씁니다. 기존 SDF 폰트 에셋은 재생성하지 않습니다. 폰트 원본은 먼저 다운로드되어 있어야 합니다.

검증은 스프라이트와 임포트 설정, 저장된 폰트 atlas 참조, 한글 UI 문구 및 한글 완성형 11,172자 원본 글리프, 숫자 fallback, 효과음 무음/클리핑, 라이선스와 프리팹을 확인합니다. 원본 한글 글리프 전체를 atlas에 굽지는 않으며 필요한 글자는 Dynamic atlas에서 생성됩니다. Android 빌드·실기기 성능 검증은 아직 수행하지 않았습니다.

출처·라이선스·원본 SHA256은 [ASSET-LICENSES.md](ASSET-LICENSES.md)를 참고하세요.

라이선스 고지는 `Assets/StreamingAssets/Legal`에서 배포물에 포함합니다. 게임 내 고지 버튼·열람 화면은 제공하지 않습니다. 폰트 파생본 이름은 Reserved Font Name 조건에 대비해 변경했으며 GUID를 유지했습니다. A 결정(2026-10-04)에 따라 빌드 전 검사 코드와 검증 메뉴를 제거하고 고지 파일만 유지합니다. 고지 갱신 절차는 [Legal/README.md](../../Legal/README.md)를 참고하세요.

검증 결과(2026-10-03, Unity 6000.0.42f1): VerifyT05Art PASS, 컴파일 오류 없음, 스프라이트 21종의 meta/임포트 설정 정상, 한글 11,172자 원본 글리프 확인, UI 문구와 display fallback 정상, 8종 효과음 mono/무음·클리핑 검사 통과, 적 프리팹 2개 연결 정상. 540×1170 PNG를 렌더링해 시안과 한글 가독성을 확인했습니다.

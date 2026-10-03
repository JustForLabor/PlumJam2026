# T31 — 메타 저장·재화

[Meta 명세](https://www.notion.so/4dd8f40df7db8265a17081328802e847)의 10/4 추가 목표를 구현한다. T27 이후 통합하는 모듈이며, 상점 화면(T32)과 조작 안내 화면은 포함하지 않는다. Core 계약·UpgradeId 이름·번호를 변경하지 않는다.

## 동작

- 적립 경로는 `EnemyKilled.reward` 하나다. 1:1로 메모리에 적립하고, `RoundEnded.Currency`는 결과 비교에만 사용한다. 중도 포기해도 번 재화가 유지된다. 보유 재화와 라운드 적립 합계는 int.MaxValue에서 포화된다.
- 구매 성공·`MarkSeen()`은 즉시 저장한다. 라운드 종료에는 저장하고, 메뉴 복귀·`OnApplicationPause(true)`에는 dirty일 때 저장한다. 앱 종료에도 저장한다. 킬마다 PlayerPrefs를 쓰지 않는다. 저장 성공 뒤에만 dirty를 해제한다.
- `SaveSystem`만 제품 코드에서 PlayerPrefs에 접근한다. `PlumJam.Meta.Save` 키의 JSON 하나에 Version(1)·Currency·Upgrades(이름/레벨)·TutorialSeen을 저장한다. 없으면 조용히 기본값, 깨진 JSON·버전 누락·0·미래 버전이면 경고 + `.Corrupt` 키에 원문 백업 + 기본값이다.
- 음수 재화·범위 밖 레벨·알 수 없는 이름·중복 항목은 Logic에서 복구한다. 중복은 높은 레벨을 유지하며 입력 저장 객체는 변경하지 않는다. 복구된 상태는 dirty로 남겨 다음 정상 저장에 반영한다.
- `MetaService`는 실행 순서 -150, 첫 공개 API 접근 시 지연 초기화한다. IUpgradeQuery와 ITutorialGate를 제공하며 가변 static 캐시가 없다. 이벤트는 OnEnable/OnDisable에서 짝을 맞춘다. 필수 MetaConfig 누락은 오류 후 비활성, 잘못된 설정 값은 ArgumentException으로 알린다.
- 구매 성공 시 CurrencyChanged → UpgradesChanged 순서다. 메뉴 CurrencyLabelView는 활성화 때 현재 잔액을 읽고 이벤트로 갱신한다. DebugEventPanel의 K 키는 개인 씬에서 처치 보상 1을 발행한다.

## 설정·통합

`Assets/_Game/Data/Meta/MetaConfig.asset`는 BaseDamage·MaxHp·SkillArea·SkillPierce 네 항목의 구조를 제공한다. 비용·최대 레벨이 미정이므로 현재 MaxLevel=0으로 구매를 비활성화했다. A가 수치를 정하면 MaxLevel과 같은 길이의 Costs 배열을 입력한다. 무료 구매를 임의로 넣지 않는다. CarryOver는 현재 CombatConfig에서 기본으로 켜져 있으므로 항목에서 제외했다. 기존 UpgradeId.CarryOver의 이름·번호는 유지한다.

`T31VerificationConfig.asset`는 **개인 씬 검증 전용**이다. BaseDamage 최대 2, 비용 10/20; MaxHp 최대 1, 비용 15는 최종 밸런스가 아니다. MainScene에 이 에셋을 연결하지 않는다.

A의 통합 시 MainScene의 Meta 오브젝트에 MetaService를 하나 놓고 MetaConfig를 연결한다. PowerFormula·FireController·HealthController의 IUpgradeQuery 참조에 이 컴포넌트를 연결한다. 메뉴 CurrencyLabelView의 service·label 필드를 연결한다. 지금은 개인 씬 `Assets/Scenes/Scene_goes00_T31.unity`의 메뉴에 재화 표시를 배치해 검증했으며, MainScene·공용 UIRoot·ProjectSettings를 변경하지 않았다.

`MetaService.SaveNow()`는 명시적 저장, `Debug/Add Currency`와 `Debug/Reset Save` ContextMenu는 에디터/개발 빌드 전용이다. Reset Save는 키와 백업을 지우고 재생 중 메모리 상태도 초기화한다. 안내 확인 데이터만 저장하며 안내 화면은 추가하지 않는다.

## 검증 (2026-10-04)

- MetaRules 11·MetaProgress 22·SaveDataRules 12 = 45/45 PASS. 명세 필수 38개와 복사 불변성·숫자 문자열 거부·enum 숫자 고정 등 추가 7개를 포함한다.
- 전체 EditMode 713/713 PASS, 실패·건너뜀 0. Tests asmdef는 Game.Logic 참조만 유지한다.
- SaveSystem JSON 왕복, 깨진 JSON·버전 누락·0·미래 버전·null JSON 5종의 기본값/원문 백업 PASS. 의도한 경고 5회·null 저장 거부 오류 1회를 별도 집계한 뒤 정상 실행 검증에서 Console 오류·경고 0건을 확인했다.
- 개인 씬 Play: 초기 로드·메뉴 잔액 표시·구매 즉시 저장·안내 확인 즉시 저장·킬 메모리 적립(킬마다 저장 없음)·결과 재화 일치/중복 지급 없음·중도 포기 유지·백그라운드 콜백 저장·구독 해제/재활성 1회·종료 저장 PASS.
- Play 정지 후 재시작: 재화 48·BaseDamage 레벨 2·안내 확인 true 복원 PASS. 검증 전 실제 저장 키·백업 키를 보존하고 검증 후 복원했다.
- 새 메타파일 생성, Assets GUID 중복 없음(437개 확인). T07 ComponentPool 블롭 `16f7b56a09a5cff693f10252821adeb4d6455029` 유지.

**남은 확인**: Android 실기기의 Home/백그라운드 전환 및 앱 종료·재실행은 미수행이다. 에디터 콜백 검증으로 실기기 확인을 대체했다고 주장하지 않는다. 비용·최대 레벨 확정과 A의 MainScene 연결도 남아 있다.

재현 순서: `BuildT31.Run` → 개인 씬 열기 → EditMode `VerifyT31.Prepare`(실제 저장 백업) → `ClearExpectedDiagnostics` → Play `Flow` → Stop → Play `Reload` → Stop → `Finish`(실제 저장 복원). 검증이 중단돼도 Stop 후 반드시 Finish를 호출한다. 저장 준비/정리는 Assets 밖 검증 스크립트에서만 직접 PlayerPrefs를 사용한다.

# T07 공용 컴포넌트 풀

`Game.Common.ComponentPool<T>`는 Unity `ObjectPool<T>` 래퍼입니다. 적·미사일·VFX·데미지 숫자에서 공통으로 사용합니다. `T`는 `Component`이며 `IPoolable` 구현은 선택입니다. Unity 메인 스레드에서만 호출하세요.

```csharp
private ComponentPool<Missile> pool;

// Awake: 자기 풀 초기화
pool = new ComponentPool<Missile>(missilePrefab, poolRoot, prewarm: 16, maxSize: 256);

// Start 이후: 필요한 위치에서 활성화한 뒤 스폰별 의존성 주입
var missile = pool.Get(position, rotation);
// missile.Launch(...);

pool.Release(missile);
pool.ReleaseAll(); // 라운드 정리
pool.Dispose();    // 소유 컴포넌트 OnDestroy에서 호출
```

- `Get`: 위치·회전을 먼저 적용하고 부모 아래로 이동·활성화한 뒤 `OnPoolGet` 호출.
- `Release`: `OnPoolRelease` 호출 후 비활성화하고 비활성 보관 루트 아래에 보관. 중복 반환·다른 풀의 항목 반환은 `InvalidOperationException`.
- 사전 생성은 N개를 동시에 꺼냈다가 보관하므로 서로 다른 인스턴스 N개를 생성. 사전 생성 중에는 두 수명주기 훅을 호출하지 않음.
- `maxSize`는 비활성 보관 수의 상한. 활성 수에는 제한이 없으며 초과 반환 항목은 파괴.
- `CountActive`는 풀에서 꺼낸 수로, 호출자가 오브젝트를 숨겨도 반환 전까지 포함.
- `Clear`는 보관 중인 항목만 파괴. 활성 항목은 이후 반환 가능.
- `ReleaseAll`은 이미 파괴된 항목을 활성 목록에서 제거하고, 살아 있는 항목만 정상 반환.
- `Dispose`는 풀이 만든 활성·보관 항목과 보관 루트를 파괴하며 활성 항목의 `OnPoolRelease`를 호출하지 않음. 씬 정리 순서와 무관하게 이미 파괴된 항목을 건너뛰며 반복 호출 가능. 이후 사용은 `ObjectDisposedException`.
- 꺼낸 오브젝트를 직접 Destroy하지 말고 풀에 반환. 훅에서 예외를 던지거나 같은 풀을 재진입하지 않도록 구현.
- 적의 한 프레임 지연 반환은 EnemySpawner 책임. 공용 풀은 반환 시점을 결정하지 않음.

## 검증

2026-10-03 Unity 6000.0.42f1에서 컴파일 오류 없음.
최신 main `7caf6bf`에서 T07만 분리한 뒤 SampleScene의 실제 Play 모드에서 검증했습니다. 프레임 진행을 확인했고 Console 오류·경고 0입니다. Runtime 검증이므로 EditMode 테스트 어셈블리의 참조는 변경하지 않았습니다.

```text
unity command run_script --format json -- --file AgentScripts/VerificationSession.cs --entry VerificationSession.Begin
unity command set_autotick --format json
unity command editor_play --format json
unity status --until-ready --format json
unity command run_script --format json -- --file AgentScripts/VerifyComponentPool.cs
unity command editor_stop --format json
unity command run_script --format json -- --file AgentScripts/VerificationSession.cs --entry VerificationSession.End
```

입력 검증, 사전 생성, 수명주기 훅과 활성 상태, 위치·회전, 재사용, 다른 풀·중복 반환 차단, 활성 수 증가, 보관 상한, 전체 반환, 활성 항목을 둔 Clear, Dispose와 훅 없는 Component 사용을 확인했습니다. 이 PR에는 Enemy·웨이브·HP 구현이 없습니다.

## PR #7 수정 재검증 (2026-10-03)

- 3개 Get → 1개 DestroyImmediate → ReleaseAll: 예외 없이 CountActive=0, CountInactive=2. 직접 Release(파괴된 항목)는 기존처럼 예외.
- 3개 Get → 1개 DestroyImmediate → Dispose 두 번: 예외 없음, 활성·보관 수 0, 살아 있는 항목의 반환 훅 0회. 다음 실제 프레임에서 나머지 활성 2개와 보관 루트의 파괴 확인.
- 개인 검증 오브젝트의 OnDestroy에서 Dispose를 호출하도록 구성. 활성 항목 3개를 남긴 상태로 Play 정지 후 Console 오류·경고 0.
- 기존 검증 전체 PASS. 검증 씬·에셋은 저장하지 않으며, Play 정지와 함께 잔여 검증 오브젝트도 제거됨.
- 제품 수정은 ComponentPool.cs의 ReleaseAll/Dispose/주석으로 제한. Get·Release·사전 생성·maxSize 및 공개 API는 유지.
- 최신 main d8930d1(T09 병합) 반영 후 EditMode 전체 361/361 통과. 위 Play 검증을 같은 기준에서 다시 통과했고 Play 정지 후 오류·경고 0을 재확인했다.

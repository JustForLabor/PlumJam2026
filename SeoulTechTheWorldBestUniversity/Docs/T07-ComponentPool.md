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
- `Dispose`는 활성 항목 반환·보관 항목과 루트 파괴. 반복 호출 가능하며 이후 사용은 `ObjectDisposedException`.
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

입력 검증, 사전 생성, 수명주기 훅과 활성 상태, 위치·회전, 재사용, 다른 풀·중복 반환 차단, 활성 수 증가, 보관 상한, 전체 반환, 활성 항목을 둔 Clear, Dispose와 훅 없는 Component 사용을 확인했습니다. 검증 오브젝트는 끝날 때 정리하며 씬·에셋을 저장하지 않습니다. 이 PR에는 Enemy·웨이브·HP 구현이 없습니다.

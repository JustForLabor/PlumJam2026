using System;
using System.Runtime.CompilerServices;
using Game.Common;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// 전투 파티클 하나(풀 항목, T24). 같은 GameObject의 ParticleSystem(자식 시스템 포함)을 처음부터 한 번 재생하고,
    /// 재생이 끝나 OnParticleSystemStopped가 오면 Finished를 1회 발행한다. 소유자(CombatVfxDirector)가 받아 풀에 돌려준다.
    /// 위치는 풀의 Get이 정한다. 정렬·색·모양은 프리팹 몫이고, 소리·셰이크·데미지 숫자·히트스톱은 Feedback(B) 몫이라 하지 않는다.
    /// Awake 설정 검증(계층의 모든 ParticleSystem, 10/4 결정). 하나라도 어긋나면 꺼진 뒤 InvalidOperationException:
    ///   Looping 켜짐 → 재생이 끝나지 않아 풀로 돌아오지 않는다.
    ///   Play On Awake 켜짐 → 풀에서 꺼낼 때(활성화) Play 전에 저절로 재생된다.
    ///   Delta Time = Unscaled → 히트스톱·일시정지(timeScale 0) 때 파티클만 움직인다(scaled 시간으로 같이 멈춰야 한다).
    ///   (자식만) Stop Action = Disable·Destroy → 첫 재생 뒤 자식이 꺼지거나 사라져 재사용 때 빠진다.
    /// 루트 시스템의 Stop Action은 코드에서 Callback으로 맞춘다(OnParticleSystemStopped를 받기 위해).
    /// ParticleSystem이 없으면 LogError 후 꺼진다. 검증 실패로 꺼진 뒤 다시 켜지거나 Play가 불리면 InvalidOperationException.
    /// 풀 훅(OnPoolGet·OnPoolRelease)은 ComponentPool 규약상 예외를 던지지 않는다. 초기화 실패는 Awake 오류와 Play 예외로 알린다.
    /// </summary>
    public sealed class VfxEffect : MonoBehaviour, IPoolable
    {
        private ParticleSystem particles;
        private bool initialized;  // Awake 연결·설정 검증을 통과했는지
        private bool playing;      // Play했고 아직 Finished를 발행하지도, 풀에 반환되지도 않았는지

        /// <summary>
        /// 재생이 끝나면 1회 발행한다. 소유자가 구독 해제 후 풀에 반환한다(구독 관리는 소유자 몫).
        /// 풀 반환·꺼내기의 Stop으로 끊긴 재생은 발행하지 않는다.
        /// </summary>
        public event Action<VfxEffect> Finished;

        /// <summary>
        /// 처음부터 한 번 재생한다(Clear 후 Play, 자식 시스템 포함). 위치는 풀의 Get이 이미 정했다.
        /// 끝난 효과를 풀에 돌려줄 곳이 있어야 하므로 Finished 구독자가 있어야 한다.
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// 초기화 전·검증 실패, 이미 재생 중(Finished 발행·풀 반환 전), 비활성 계층(재생되지 않아 Finished가 오지 않음), Finished 구독자 없음
        /// </exception>
        public void Play()
        {
            RequireInitialized();
            if (playing)
                throw new InvalidOperationException(
                    $"[Combat] 이미 재생 중인 VfxEffect {name}의 Play가 불렸습니다. 한 번 꺼낸 효과는 한 번만 재생하고, " +
                    "Finished를 받아 풀에 반환한 뒤 다시 꺼내 재생하세요. 소유자(CombatVfxDirector)의 재생 코드를 확인하세요.");
            if (!gameObject.activeInHierarchy)
                throw new InvalidOperationException(
                    $"[Combat] 비활성 계층의 VfxEffect {name}의 Play가 불렸습니다. 꺼진 파티클은 재생되지 않아 Finished가 오지 않고 풀로 돌아오지 않습니다. " +
                    "풀에서 꺼낸 효과인지, 풀 부모(CombatVfxDirector의 poolRoot)가 꺼져 있지 않은지 확인하세요.");
            if (Finished == null)
                throw new InvalidOperationException(
                    $"[Combat] Finished 구독자 없이 VfxEffect {name}의 Play가 불렸습니다. 끝난 효과를 풀에 돌려줄 곳이 없어 활성으로 남습니다. " +
                    "Play 전에 Finished를 구독하세요.");

            playing = true;
            particles.Clear(true);
            particles.Play(true);
        }

        public void OnPoolGet() => StopAndReset();

        public void OnPoolRelease() => StopAndReset();

        private void Awake()
        {
            particles = GetComponent<ParticleSystem>();
            if (particles == null)
            {
                Debug.LogError($"[Combat] VfxEffect: 같은 GameObject({name})에 ParticleSystem이 없습니다.", this);
                enabled = false;
                return;
            }

            foreach (ParticleSystem system in GetComponentsInChildren<ParticleSystem>(true))
                ValidateSettings(system, system == particles);

            ParticleSystem.MainModule main = particles.main;
            main.stopAction = ParticleSystemStopAction.Callback;
            initialized = true;
        }

        private void OnEnable()
        {
            // Awake가 검증 실패로 끈 뒤에는 Unity가 OnEnable을 부르지 않는다. 그런데도 누가 다시 켰으면 조용히 넘기지 않는다.
            RequireInitialized();
        }

        // 루트 시스템의 Stop Action이 Callback이라 계층의 모든 시스템이 끝나면 Unity가 부른다.
        private void OnParticleSystemStopped()
        {
            // 풀 반환·꺼내기의 Stop으로 멈춘 것이면 playing이 이미 false다. 끊긴 재생은 끝난 것이 아니므로 발행하지 않는다.
            if (!playing) return;
            playing = false;
            Action<VfxEffect> handler = Finished;
            // 재생 중에 소유자가 구독을 풀었으면 이 효과는 풀로 돌아가지 못하고 활성으로 남는다. 조용히 넘기지 않는다.
            if (handler == null)
                throw new InvalidOperationException(
                    $"[Combat] VfxEffect {name}의 재생이 끝났는데 Finished 구독자가 없습니다. 효과가 풀로 돌아가지 못하고 활성으로 남습니다. " +
                    "소유자가 풀에 반환하기 전에 구독을 풀지 않았는지 확인하세요.");
            handler(this);
        }

        // 꺼내기·반환 공통. playing을 먼저 내려 Stop이 OnParticleSystemStopped를 부르더라도 Finished가 나가지 않게 한다.
        private void StopAndReset()
        {
            playing = false;
            // 초기화에 실패했으면 Play가 막혀 재생된 적이 없으므로 멈출 것도 없다(원인은 Awake 오류·Play 예외가 알린다).
            if (!initialized) return;
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        // 계층의 시스템 하나의 설정 검증. 어긋나면 SetupError(꺼짐 + InvalidOperationException).
        private void ValidateSettings(ParticleSystem system, bool isRoot)
        {
            ParticleSystem.MainModule main = system.main;
            if (main.loop)
                throw SetupError(system, "Looping이 켜져 있습니다. 반복 재생은 끝나지 않아 Finished가 오지 않고 풀로 돌아오지 않습니다. Looping을 끄세요.");
            if (main.playOnAwake)
                throw SetupError(system, "Play On Awake가 켜져 있습니다. 풀에서 꺼낼 때 Play 전에 저절로 재생됩니다. Play On Awake를 끄세요.");
            if (main.useUnscaledTime)
                throw SetupError(system, "Delta Time이 Unscaled입니다. 히트스톱·일시정지 때 파티클도 같이 멈춰야 하므로(10/4 결정) Scaled로 바꾸세요.");
            if (!isRoot && (main.stopAction == ParticleSystemStopAction.Disable || main.stopAction == ParticleSystemStopAction.Destroy))
                throw SetupError(system, $"Stop Action이 {main.stopAction}입니다(자식 시스템). 첫 재생 뒤 꺼지거나 사라져 재사용 때 빠집니다. None으로 바꾸세요.");
        }

        // 설정 오류는 꺼 둔 뒤 예외로 알린다. 꺼 두므로 풀에서 꺼낼 때마다 OnEnable 예외가 겹쳐 쌓이지 않고, 원인은 Play 예외가 다시 알린다.
        private InvalidOperationException SetupError(ParticleSystem system, string problem)
        {
            enabled = false;
            return new InvalidOperationException(
                $"[Combat] VfxEffect {name}: ParticleSystem '{system.name}'의 {problem} 효과 프리팹의 ParticleSystem 설정을 확인하세요.");
        }

        // 초기화 여부 판정은 여기 한 곳. 초기화 전(풀에서 꺼내 활성화되기 전·프리팹 에셋)이나
        // 연결·설정 검증 실패로 꺼진 상태에서의 재생·다시 켜기는 예외로 막는다.
        private void RequireInitialized([CallerMemberName] string member = "")
        {
            if (initialized) return;
            throw new InvalidOperationException(
                $"[Combat] VfxEffect {name}가 초기화되지 않았습니다({member}). 풀에서 꺼내 활성화되기 전에 불렀거나 " +
                "ParticleSystem 연결·설정 검증에 실패해 꺼진 상태입니다. Awake의 오류 로그를 확인하세요.");
        }
    }
}

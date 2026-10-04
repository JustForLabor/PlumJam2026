using System;
using Game.Common;
using Game.Core;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// 유도탄(풀 항목). Update가 없고 FireController가 활성 미사일마다 Step(dt)을 부른다(Playing일 때만).
    /// 프리팹은 씬 오브젝트를 참조할 수 없으므로 의존성(FireController)은 Launch로 받는다.
    /// Step 순서(10/3 결정):
    ///   ⓪ dt = 0(히트스톱·일시정지)이면 아무것도 하지 않는다.
    ///   ① 목표가 없거나 죽었으면 ITargetProvider.TryGetFrontmost로 다시 고른다(복귀 중에도 매 프레임 → 적이 나타나면 즉시 추격).
    ///      목표를 잡을 때 생애 번호(ITarget.SpawnId)를 기억하고, 달라졌으면(죽어 풀로 돌아갔다가 새 적으로 다시 나옴)
    ///      죽은 목표로 보고 다시 고른다(10/4 결정: 풀에서 다시 나온 새 적을 쫓지 않음).
    ///   ② 목표가 없으면 WaitingPosition으로 복귀 비행. 도착하면 host.Requeue(Power)(대기 자리가 차 있으면 소멸) 후 종료.
    ///   ③ 목표가 있으면 Homing 규칙으로 선회·전진(2D, z 무시). 속도 = MissileSpeedRatioPerSec × 전장 높이(매 프레임 읽음).
    ///      전장 높이가 0 이하·NaN·무한대면 숨기지 않고 InvalidOperationException(Layout 쪽 오류).
    ///      선회값은 HomingTurn(10/5 T43): MissileTurnDegPerSec + MissileTurnAccelDegPerSec2 × 쫓은 시간, 쫓은 시간 ≥ MissileDirectSteerAfterSec이면
    ///      목표 방향으로 곧장 꺾는다(선회 반경이 도착 거리보다 커서 옆의 대상 주위를 맴도는 것을 막음). 복귀(②)도 같은 규칙.
    ///      쫓은 시간(ChaseTimer)은 쫓는 대상이 실제로 바뀔 때만 0(출격·이월·목표 사망 뒤 다른 적·적 ↔ 대기 위치). 복귀 중 null → null은 이어 잰다.
    ///   ④ 도착하면 ReceiveHit(Power) → MissileHit 규칙: 이월이면 Power = Overflow로 바로 다음 목표(없으면 소멸, 복귀하지 않음),
    ///      그 밖은 소멸. ①에서 살아 있는 목표만 남기고 그 사이 다른 코드가 끼지 않으므로 ReceiveHit은 살아 있는 목표에만 불린다.
    ///      그래도 Damage가 1 미만이면 ITarget 구현의 계약 위반이라 InvalidOperationException.
    /// 진행 방향으로 회전한다(스프라이트는 회전 0일 때 위(+Y)를 향한다고 가정, 출격 방향은 위).
    /// 소리·효과는 내지 않는다(Feedback이 이벤트로 처리).
    /// </summary>
    public sealed class Missile : MonoBehaviour, IPoolable
    {
        [Tooltip("선택. 꼬리 궤적. 출격·반환 때 지난 궤적을 지운다(풀 재사용 시 이전 위치에서 선이 이어지지 않게).")]
        [SerializeField] private TrailRenderer trail;

        private FireController host;
        private ITarget target;
        private int targetSpawnId;  // target을 잡을 때의 ITarget.SpawnId
        private float headingDeg;  // 0 = 위(+Y), 양수 = 반시계
        private readonly ChaseTimer chase = new ChaseTimer();  // 지금 대상(적 또는 대기 위치)을 쫓은 시간(10/5 T43)

        /// <summary>지금 위력. 이월하면 Overflow로 바뀐다. 출격 전·반환 뒤 0.</summary>
        public int Power { get; private set; }

        /// <summary>
        /// 출격. 풀에서 꺼낸 직후 FireController가 부른다. from에서 위를 향해 출발하고 목표를 바로 고른다(없으면 복귀 상태).
        /// </summary>
        /// <exception cref="ArgumentNullException">host가 null</exception>
        /// <exception cref="ArgumentOutOfRangeException">power가 1 미만</exception>
        public void Launch(FireController host, int power, Vector3 from)
        {
            if (host == null) throw new ArgumentNullException(nameof(host));
            if (power < 1) throw new ArgumentOutOfRangeException(nameof(power), power, "1 이상이어야 합니다.");

            this.host = host;
            Power = power;
            headingDeg = 0f;
            transform.SetPositionAndRotation(from, Quaternion.identity);
            if (trail != null) trail.Clear();
            chase.Reset();
            Retarget();
        }

        /// <summary>
        /// 한 프레임 구동. FireController만 Launch 뒤 풀에 돌려주기 전까지 부른다. false = 끝났으니 풀에 반환해 달라는 뜻.
        /// dt = 0(히트스톱·일시정지)이면 아무것도 하지 않고 true(이동·재지정·피격 없음, 10/3 결정).
        /// </summary>
        /// <param name="dt">경과 시간(초). scaled dt</param>
        /// <exception cref="ArgumentOutOfRangeException">dt가 0 미만이거나 NaN·무한대</exception>
        /// <exception cref="InvalidOperationException">
        /// 출격(Launch) 전이거나 풀에 반환된 뒤에 불림(호출 순서 버그), 전장 높이(IPlayfield.BattlefieldWorld.height)가 0 이하·NaN·무한대,
        /// 또는 살아 있는 목표의 ReceiveHit 결과 Damage가 1 미만(ITarget 계약 위반)
        /// </exception>
        public bool Step(float dt)
        {
            if (!(dt >= 0f) || float.IsInfinity(dt))
                throw new ArgumentOutOfRangeException(nameof(dt), dt,
                    "[Combat] Missile.Step의 dt는 0 이상의 유한한 값이어야 합니다. FireController가 Time.deltaTime을 그대로 넘기는지 확인하세요.");
            if (host == null)
                throw new InvalidOperationException(
                    $"[Combat] 출격(Launch) 전이거나 풀에 반환된 Missile {name}의 Step이 불렸습니다. " +
                    "FireController가 Launch한 미사일만 날아가는 목록에 넣고, 목록에서 뺀 뒤에 풀에 반환하는지 확인하세요.");
            if (dt == 0f) return true;

            // ①
            if (!HasLiveTarget()) Retarget();

            // ②·③ 목표가 없으면 대기 위치로 돌아간다. IPlayfield 값은 해상도에 따라 바뀌므로 매 프레임 읽는다.
            CombatConfig config = host.Config;
            Vector3 position = transform.position;
            Vector3 goal = target != null ? target.Position : host.WaitingPosition;
            // 비율은 CombatConfig.OnValidate가 0보다 크게 보장한다.
            float speed = config.MissileSpeedRatioPerSec * ReadBattlefieldHeight();
            // 같은 대상을 오래 쫓을수록 선회력을 올리고, 일정 시간이 지나면 곧장 꺾는다(10/5 T43). 값은 CombatConfig.OnValidate가 0 이상으로 보장한다.
            float turn = HomingTurn.TurnDegPerSec(config.MissileTurnDegPerSec, config.MissileTurnAccelDegPerSec2,
                                                  config.MissileDirectSteerAfterSec, chase.Elapsed, dt);
            HomingStep step = Homing.Step(position.x, position.y, headingDeg, goal.x, goal.y,
                                          speed, turn, config.ArriveDistance, dt);
            headingDeg = step.HeadingDeg;
            chase.Tick(dt);
            transform.SetPositionAndRotation(new Vector3(step.X, step.Y, position.z), Quaternion.Euler(0f, 0f, headingDeg));
            if (!step.Arrived) return true;

            if (target == null)
            {
                host.Requeue(Power);
                return false;
            }

            // ④ ①에서 살아 있고 잡을 때와 같은 생애인 목표만 남겼고 그 뒤 피격까지 다른 코드가 끼지 않으므로 ReceiveHit은 살아 있는 목표에만 불린다.
            // 피격 이벤트에서 이 미사일이 풀에 반환되면 target·Power가 비워지므로 메시지용으로 먼저 잡아 둔다.
            ITarget struck = target;
            int power = Power;
            HitResult hit = struck.ReceiveHit(power);
            if (hit.Damage < 1)
                throw new InvalidOperationException(
                    $"[Combat] 살아 있는 목표 {struck}의 ReceiveHit({power})이 Damage {hit.Damage}를 돌려줬습니다. " +
                    "ITarget 구현(Enemies)은 IsAlive가 true면 HitRule.Resolve 결과(Damage ≥ 1)를 돌려줘야 합니다. IsAlive와 ReceiveHit이 같은 HP를 보는지 확인하세요.");
            // 피격 이벤트 처리 중에 라운드가 다시 시작되는 등으로 이미 풀에 반환됐으면(host가 비워짐) 더 하지 않는다.
            if (host == null) return false;
            switch (MissileHit.Resolve(host.CarryOverEnabled, power, hit, out int nextPower))
            {
                case MissileHitOutcome.CarryOver:
                    Power = nextPower;
                    return Retarget();
                default:
                    return false;
            }
        }

        public void OnPoolGet() => ResetState();

        public void OnPoolRelease()
        {
            ResetState();
            if (trail != null) trail.Clear();
        }

        // 선두 적을 목표로 잡고 그 생애 번호를 기억한다. 목표를 얻었으면 true.
        // 쫓는 대상이 바뀌었을 때만 쫓은 시간을 0으로 돌린다(복귀 중 null → null은 유지, ChaseTimer).
        // true인데 대상이 null·파괴·죽음이면 ITargetProvider 계약 위반이라 FrontmostTarget이 예외를 낸다(조용히 '적 없음'으로 보지 않음).
        private bool Retarget()
        {
            if (FrontmostTarget.TryGet(host.Targets, out ITarget next))
            {
                target = next;
                targetSpawnId = next.SpawnId;
                chase.Follow(target, targetSpawnId);
                return true;
            }
            target = null;
            targetSpawnId = 0;
            chase.Follow(null, 0);
            return false;
        }

        // 목표가 살아 있고 잡을 때와 같은 생애인지. SpawnId가 바뀌었으면 같은 오브젝트라도 풀에서 다시 나온 다른 적이다.
        private bool HasLiveTarget() => IsAlive(target) && target.SpawnId == targetSpawnId;

        // 미사일 속도의 기준. 0 이하면 미사일이 멈추고 NaN·무한대면 위치가 망가지므로 값이 생기는 곳(Layout)의 오류로 막는다.
        private float ReadBattlefieldHeight()
        {
            float height = host.Field.BattlefieldWorld.height;
            if (!(height > 0f) || float.IsInfinity(height))
                throw new InvalidOperationException(
                    $"[Combat] 전장 높이(IPlayfield.BattlefieldWorld.height)가 {height}입니다. 미사일 속도를 정하려면 0보다 큰 유한한 값이어야 합니다. " +
                    "Layout 계산 전이거나 FireController의 playfield(PlayfieldBounds) 연결 오류입니다.");
            return height;
        }

        private void ResetState()
        {
            host = null;
            target = null;
            targetSpawnId = 0;
            Power = 0;
            headingDeg = 0f;
            chase.Reset();
        }

        // 파괴된 MonoBehaviour(풀 없이 Destroy된 적 등)는 C# null이 아니므로 Unity의 == null로도 확인한다.
        private static bool IsAlive(ITarget candidate) =>
            candidate != null && !(candidate is UnityEngine.Object unityObject && unityObject == null) && candidate.IsAlive;
    }
}

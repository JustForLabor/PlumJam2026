using Game.Core;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// 피격 깜빡임(10/29 피드백). 적 프리팹 루트에 붙이는 IEnemyHook: 살아남은 타격마다 visual을 flashSeconds 동안 flashColor로 바꾸고
    /// punchScale만큼 살짝 키웠다가 되돌린다(unscaled라 히트스톱 중에도 보임). 처치 타격은 사망 효과가 대신하므로 하지 않는다.
    /// 스폰·퇴장 때 원래 색·크기로 되돌린다(풀 재사용).
    /// </summary>
    public sealed class EnemyHitFlash : MonoBehaviour, IEnemyHook
    {
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private Color flashColor = Color.white;
        [Min(0.01f)] [SerializeField] private float flashSeconds = 0.08f;
        [Tooltip("깜빡이는 동안 visual 크기 배율(1 = 그대로)")]
        [Min(1f)] [SerializeField] private float punchScale = 1.12f;

        private Color _baseColor;
        private Vector3 _baseScale;
        private float _remaining;

        private void Awake()
        {
            if (visual == null)
            {
                Debug.LogError("[Enemies] EnemyHitFlash: visual을 연결하세요.", this);
                enabled = false;
                return;
            }
            _baseColor = visual.color;
            _baseScale = visual.transform.localScale;
        }

        public void OnSpawned(Enemy enemy) => Restore();

        public void OnHit(Enemy enemy, HitResult result)
        {
            if (!enabled || !enemy.IsAlive) return;
            _remaining = flashSeconds;
            visual.color = flashColor;
            visual.transform.localScale = _baseScale * punchScale;
        }

        public void OnExit(Enemy enemy, EnemyExit reason) => Restore();

        private void Update()
        {
            if (_remaining <= 0f) return;
            _remaining -= Time.unscaledDeltaTime;
            if (_remaining <= 0f) Restore();
        }

        private void Restore()
        {
            if (visual == null) return;
            _remaining = 0f;
            visual.color = _baseColor;
            visual.transform.localScale = _baseScale;
        }
    }
}

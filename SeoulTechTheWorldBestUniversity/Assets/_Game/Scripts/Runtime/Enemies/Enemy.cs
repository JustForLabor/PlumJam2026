using System;
using System.Collections.Generic;
using Game.Common;
using Game.Core;
using TMPro;
using UnityEngine;

namespace Game.Enemies
{
    public sealed class Enemy : MonoBehaviour, ITarget, IPoolable
    {
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private TMP_Text hpLabel;
        private IPlayfield field;
        private ILineContactRule contact = new PointContactRule();
        private readonly List<IEnemyHook> hooks = new List<IEnemyHook>();
        private float spawnY, speedScale;
        private bool resolvingHit;
        private bool despawnPending;
        public EnemyData Data { get; private set; }
        public int MaxHp { get; private set; }
        public bool IsBoss => Data != null && Data.IsBoss;
        public Vector3 Position => transform.position;
        public int Hp { get; private set; }
        public bool IsAlive { get; private set; }
        public event Action<Enemy> Ended;
        private void Awake()
        {
            if (visual == null) visual = GetComponentInChildren<SpriteRenderer>(true);
            if (hpLabel == null) hpLabel = GetComponentInChildren<TMP_Text>(true);
            foreach (var component in GetComponentsInChildren<MonoBehaviour>(true))
                if (component is IEnemyHook hook && component.GetComponentInParent<Enemy>() == this) hooks.Add(hook);
        }
        public void Init(EnemyData data, IPlayfield field, Vector3 position, float hpScale = 1, float speedScale = 1)
        {
            if (data == null || field == null || !WaveRules.Positive(hpScale) || !WaveRules.Positive(speedScale))
                throw new ArgumentException("Invalid enemy initialization.");
            Data = data; this.field = field; this.speedScale = speedScale; spawnY = position.y;
            transform.position = position;
            MaxHp = Hp = (int)Math.Max(1, Math.Min(int.MaxValue, Math.Round((double)data.Hp * hpScale, MidpointRounding.ToEven)));
            IsAlive = true; resolvingHit = despawnPending = false; SetContactRule(null); UpdateLabel();
            CallHooks(h => h.OnSpawned(this));
        }
        public void SetContactRule(ILineContactRule rule) => contact = rule ?? new PointContactRule();
        public HitResult ReceiveHit(int power)
        {
            if (!IsAlive || resolvingHit) return default;
            var result = HitRule.Resolve(power, Hp);
            resolvingHit = true;
            Hp -= result.Damage;
            // Claim lethal exit before callbacks, so reentrant hits cannot award twice.
            if (Hp == 0) IsAlive = false;
            UpdateLabel();
            CallHooks(h => h.OnHit(this, result));
            EventManager.RaiseEnemyHit(Position, result.Damage, Hp);
            resolvingHit = false;
            if (Hp == 0) Finish(EnemyExit.Killed);
            else if (despawnPending) Despawn();
            return result;
        }
        public void Step(float dt)
        {
            if (!IsAlive) return;
            var position = Position;
            position.y = FallRule.Step(position.y, Data.SpeedRatioPerSec * speedScale, Math.Max(0, spawnY - field.DefenseLineY), dt);
            transform.position = position;
            if (contact.HasReached(position.y, visual != null ? visual.bounds.extents.y : 0, field.DefenseLineY))
            { IsAlive = false; Finish(EnemyExit.ReachedLine); }
        }
        public void Despawn()
        {
            if (!IsAlive) return;
            if (resolvingHit) { despawnPending = true; return; }
            IsAlive = false; Finish(EnemyExit.Despawned);
        }
        private void Finish(EnemyExit reason)
        {
            CallHooks(h => h.OnExit(this, reason));
            if (reason == EnemyExit.Killed) EventManager.RaiseEnemyKilled(Position, Data.Reward, IsBoss);
            else if (reason == EnemyExit.ReachedLine) EventManager.RaiseEnemyReachedLine(Data.LineDamage);
            var handlers = Ended;
            if (handlers != null) foreach (Action<Enemy> handler in handlers.GetInvocationList())
                try { handler(this); } catch (Exception e) { Debug.LogException(e, this); }
            gameObject.SetActive(false);
        }
        private void CallHooks(Action<IEnemyHook> action)
        { foreach (var hook in hooks) try { action(hook); } catch (Exception e) { Debug.LogException(e, this); } }
        private void UpdateLabel() { if (hpLabel != null) hpLabel.SetText("{0}", Hp); }
        public void OnPoolGet() { IsAlive = false; }
        public void OnPoolRelease()
        {
            StopAllCoroutines(); Ended = null; IsAlive = false; resolvingHit = despawnPending = false;
            Data = null; field = null; Hp = MaxHp = 0; speedScale = spawnY = 0;
            SetContactRule(null); UpdateLabel();
        }
    }
}

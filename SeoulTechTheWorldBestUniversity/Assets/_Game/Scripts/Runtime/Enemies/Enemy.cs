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
        private readonly List<IEnemyHook> hooks = new List<IEnemyHook>();
        private IPlayfield field;
        private ILineContactRule contactRule = new PointContactRule();
        private float progress, normalizedX, spawnOffsetRatio, speed;
        private bool configured;
        public EnemyData Data { get; private set; }
        public int MaxHp { get; private set; }
        public bool IsBoss => Data != null && Data.IsBoss;
        public Vector3 Position => transform.position;
        public int Hp { get; private set; }
        public bool IsAlive { get; private set; }
        // Life number: bumped on every Init and never reset on pool release, so a reused actor never repeats it.
        public int SpawnId { get; private set; }
        public IEnemySpawner Spawner { get; internal set; }
        public event Action<Enemy> Ended;
        internal bool IsTargetable => IsAlive && field != null && field.BattlefieldWorld.Contains((Vector2)Position);

        private void Awake()
        {
            configured = visual != null && hpLabel != null;
            if (!configured) { Debug.LogError("[Enemies] Enemy requires Visual and HpLabel.", this); enabled = false; return; }
            foreach (var component in GetComponentsInChildren<MonoBehaviour>(true))
                if (component is IEnemyHook hook && component.GetComponentInParent<Enemy>() == this) hooks.Add(hook);
        }
        public void Init(EnemyData data, IPlayfield playfield, Vector3 position, float hpScale = 1f, float speedScale = 1f)
        {
            if (!configured) throw new InvalidOperationException("Enemy prefab is not configured.");
            if (data == null || playfield == null) throw new ArgumentNullException(data == null ? nameof(data) : nameof(playfield));
            data.Validate(); ValidateScale(hpScale); ValidateScale(speedScale);
            Rect bounds = playfield.BattlefieldWorld;
            if (bounds.width <= 0f || bounds.height <= 0f) throw new ArgumentException("Playfield must have positive size.");
            Data = data; field = playfield; progress = 0f;
            normalizedX = (position.x - bounds.xMin) / bounds.width;
            spawnOffsetRatio = (position.y - bounds.yMax) / bounds.height;
            speed = data.SpeedRatioPerSec * speedScale;
            if (float.IsInfinity(speed)) throw new ArgumentOutOfRangeException(nameof(speedScale));
            MaxHp = (int)Math.Max(1d, Math.Min(int.MaxValue, Math.Round((double)data.Hp * hpScale, MidpointRounding.ToEven)));
            Hp = MaxHp; SpawnId++; IsAlive = true; transform.position = position;
            SetContactRule(null); Show(true); UpdateLabel();
            NotifySpawned();
        }
        public void SetContactRule(ILineContactRule rule) => contactRule = rule ?? new PointContactRule();
        public HitResult ReceiveHit(int power)
        {
            if (!IsAlive) return default;
            var result = HitRule.Resolve(power, Hp, Data.WeakHitRatio); // 약한 탄 피해 비율은 EnemyData 값(기본 0.5 = 반감, 10/5 T46)
            Hp -= result.Damage; UpdateLabel();
            bool killed = Hp == 0;
            if (killed) IsAlive = false; // Seal the exit before any reentrant hook or event.
            Vector3 position = Position; int reward = Data.Reward; bool boss = IsBoss;
            NotifyHit(result);
            EventManager.RaiseEnemyHit(position, result.Damage, Hp);
            if (killed)
            {
                NotifyExit(EnemyExit.Killed);
                EventManager.RaiseEnemyKilled(position, reward, boss);
                FinishExit();
            }
            return result;
        }
        public void Step(float dt)
        {
            if (!IsAlive) return;
            progress = FallRule.Advance(progress, speed, dt);
            Rect bounds = field.BattlefieldWorld;
            float spawnY = bounds.yMax + spawnOffsetRatio * bounds.height;
            transform.position = new Vector3(bounds.xMin + normalizedX * bounds.width,
                FallRule.ToWorldY(progress, spawnY, field.DefenseLineY), Position.z);
            if (!contactRule.HasReached(Position.y, visual.bounds.extents.y, field.DefenseLineY)) return;
            IsAlive = false; int damage = LineDamageRule.For(IsBoss, Data.LineDamage);   // 보스는 즉사(10/30)
            NotifyExit(EnemyExit.ReachedLine); EventManager.RaiseEnemyReachedLine(damage); FinishExit();
        }
        public void Despawn()
        {
            if (!IsAlive) return;
            IsAlive = false; NotifyExit(EnemyExit.Despawned); FinishExit();
        }
        private void FinishExit()
        {
            Show(false);
            var listeners = Ended;
            if (listeners == null) return;
            foreach (Action<Enemy> listener in listeners.GetInvocationList())
                try { listener(this); } catch (Exception exception) { Debug.LogException(exception, this); }
        }
        private void NotifySpawned()
        {
            foreach (var hook in hooks) try { hook.OnSpawned(this); } catch (Exception exception) { Debug.LogException(exception, this); }
        }
        private void NotifyHit(HitResult hit)
        {
            foreach (var hook in hooks) try { hook.OnHit(this, hit); } catch (Exception exception) { Debug.LogException(exception, this); }
        }
        private void NotifyExit(EnemyExit reason)
        {
            foreach (var hook in hooks) try { hook.OnExit(this, reason); } catch (Exception exception) { Debug.LogException(exception, this); }
        }
        private void Show(bool value) { visual.enabled = value; hpLabel.enabled = value; }
        private void UpdateLabel() => hpLabel.text = NumberFormat.Compact(Hp);
        private static void ValidateScale(float value)
        {
            if (value <= 0f || float.IsNaN(value) || float.IsInfinity(value)) throw new ArgumentOutOfRangeException(nameof(value));
        }
        public void OnPoolGet() { IsAlive = false; }
        public void OnPoolRelease()
        {
            StopAllCoroutines(); Ended = null; IsAlive = false; Data = null; field = null; Spawner = null;
            Hp = MaxHp = 0; progress = normalizedX = spawnOffsetRatio = speed = 0f;
            contactRule = new PointContactRule(); if (configured) { hpLabel.text = ""; Show(false); }
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace Game.Common
{
    /// <summary>Main-thread component pool. maxSize limits retained items, not active items.
    /// Dispose destroys all objects created by the pool without calling IPoolable.OnPoolRelease on active items.</summary>
    public sealed class ComponentPool<T> : IDisposable where T : Component
    {
        private readonly ObjectPool<T> pool;
        private readonly HashSet<T> active = new HashSet<T>();
        private readonly List<T> buffer = new List<T>();
        private readonly Transform storage;
        private bool disposed;
        public int CountActive => active.Count;
        public int CountInactive => pool.CountInactive;
        public ComponentPool(T prefab, Transform parent, int prewarm = 0, int maxSize = 256)
        {
            if (prefab == null) throw new ArgumentNullException(nameof(prefab));
            if (maxSize < 1) throw new ArgumentOutOfRangeException(nameof(maxSize));
            if (prewarm < 0 || prewarm > maxSize) throw new ArgumentOutOfRangeException(nameof(prewarm));
            // An inactive staging parent prevents OnEnable before spawn position is assigned.
            var root = new GameObject(prefab.name + " Pool");
            storage = root.transform; storage.SetParent(parent, false); root.SetActive(false);
            pool = new ObjectPool<T>(() => UnityEngine.Object.Instantiate(prefab, storage), null,
                item => { item.gameObject.SetActive(false); item.transform.SetParent(storage, false); },
                item => { if (item != null) UnityEngine.Object.Destroy(item.gameObject); }, true, Math.Max(1, prewarm), maxSize);
            for (int i = 0; i < prewarm; i++) buffer.Add(pool.Get());
            foreach (var item in buffer) pool.Release(item);
            buffer.Clear();
        }
        public T Get() => Get(Vector3.zero, Quaternion.identity);
        public T Get(Vector3 position, Quaternion rotation)
        {
            ThrowIfDisposed();
            var item = pool.Get(); active.Add(item);
            item.transform.SetPositionAndRotation(position, rotation);
            item.transform.SetParent(storage.parent, true);
            item.gameObject.SetActive(true);
            if (item is IPoolable p) p.OnPoolGet();
            return item;
        }
        public void Release(T item)
        {
            ThrowIfDisposed();
            if (item == null || !active.Remove(item)) throw new InvalidOperationException("Item is not active in this pool.");
            // Prewarming never invokes lifecycle callbacks: no matching Get occurred.
            try { if (item is IPoolable p) p.OnPoolRelease(); }
            finally { pool.Release(item); }
        }
        public void ReleaseAll()
        {
            ThrowIfDisposed();
            buffer.Clear(); buffer.AddRange(active);
            foreach (var item in buffer)
            {
                if (item == null) { active.Remove(item); continue; }
                Release(item);
            }
            buffer.Clear();
        }
        /// <summary>Destroys inactive items only. Active items can still be returned.</summary>
        public void Clear() { ThrowIfDisposed(); pool.Clear(); }
        public void Dispose()
        {
            if (disposed) return;
            foreach (var item in active)
                if (item != null) UnityEngine.Object.Destroy(item.gameObject);
            active.Clear();
            pool.Clear();
            if (storage != null) UnityEngine.Object.Destroy(storage.gameObject);
            disposed = true;
        }
        private void ThrowIfDisposed()
        {
            if (disposed) throw new ObjectDisposedException(nameof(ComponentPool<T>));
        }
    }
}

using System;
using Game.Common;
using UnityEngine;

public sealed class PoolProbe : MonoBehaviour, IPoolable
{
    public int Gets, Releases;
    public bool ActiveOnGet, ActiveOnRelease;
    public void OnPoolGet() { Gets++; ActiveOnGet = gameObject.activeInHierarchy; }
    public void OnPoolRelease() { Releases++; ActiveOnRelease = gameObject.activeInHierarchy; }
}

public static class VerifyComponentPool
{
    private static void Check(bool value, string message) { if (!value) throw new Exception(message); }
    private static void Throws<T>(Action action) where T : Exception
    {
        try { action(); } catch (T) { return; }
        throw new Exception("Expected " + typeof(T).Name);
    }
    public static string Main()
    {
        if (!Application.isPlaying) throw new Exception("Run T07 verification in Play mode.");
        var root = new GameObject("T07 verification");
        var template = new GameObject("Probe");
        template.SetActive(false);
        var prefab = template.AddComponent<PoolProbe>();
        ComponentPool<PoolProbe> pool = null, other = null;
        try
        {
            Throws<ArgumentNullException>(() => new ComponentPool<PoolProbe>(null, root.transform));
            Throws<ArgumentOutOfRangeException>(() => new ComponentPool<PoolProbe>(prefab, root.transform, -1));
            Throws<ArgumentOutOfRangeException>(() => new ComponentPool<PoolProbe>(prefab, root.transform, 0, 0));
            Throws<ArgumentOutOfRangeException>(() => new ComponentPool<PoolProbe>(prefab, root.transform, 3, 2));
            pool = new ComponentPool<PoolProbe>(prefab, root.transform, 2, 2);
            other = new ComponentPool<PoolProbe>(prefab, root.transform);
            Check(pool.CountActive == 0 && pool.CountInactive == 2, "Prewarm count");
            var pos = new Vector3(3, 4, 5);
            var rotation = Quaternion.Euler(0, 0, 30);
            var first = pool.Get(pos, rotation);
            Check(first.Gets == 1 && first.Releases == 0 && first.ActiveOnGet, "Prewarm/lifecycle");
            Check(first.transform.position == pos && Quaternion.Angle(first.transform.rotation, rotation) < 0.01f, "Spawn pose");
            Throws<InvalidOperationException>(() => other.Release(first));
            pool.Release(first);
            Check(first.Releases == 1 && first.ActiveOnRelease && !first.gameObject.activeSelf, "Return lifecycle");
            Throws<InvalidOperationException>(() => pool.Release(first));
            var reused = pool.Get();
            Check(ReferenceEquals(first, reused) && reused.Gets == 2, "Reuse");
            pool.Get(); pool.Get();
            Check(pool.CountActive == 3, "maxSize must not cap active objects");
            pool.ReleaseAll();
            Check(pool.CountActive == 0 && pool.CountInactive == 2, "ReleaseAll/retention cap");
            var held = pool.Get();
            pool.Clear();
            Check(pool.CountActive == 1 && pool.CountInactive == 0 && held.gameObject.activeSelf, "Clear preserves active");
            pool.Release(held);
            pool.Dispose(); pool.Dispose();
            Throws<ObjectDisposedException>(() => pool.Get());
            Throws<ObjectDisposedException>(() => pool.ReleaseAll());
            // Consumers without IPoolable are supported too.
            using (var plain = new ComponentPool<Transform>(template.transform, root.transform, 1))
            { var item = plain.Get(); plain.Release(item); Check(plain.CountInactive == 1, "Plain component"); }
            return "PASS T07: validation, distinct prewarm, callback order, pose, reuse, foreign/double return, active growth, retention cap, ReleaseAll, Clear, IDisposable and plain Component.";
        }
        finally
        {
            pool?.Dispose(); other?.Dispose();
            UnityEngine.Object.Destroy(root);
            UnityEngine.Object.Destroy(template);
        }
    }
}

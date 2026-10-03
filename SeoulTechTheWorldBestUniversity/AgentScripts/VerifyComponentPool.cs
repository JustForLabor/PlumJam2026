using System;
using Game.Common;
using UnityEditor;
using UnityEngine;

public sealed class PoolProbe : MonoBehaviour, IPoolable
{
    public int Gets, Releases;
    public bool ActiveOnGet, ActiveOnRelease;
    public void OnPoolGet() { Gets++; ActiveOnGet = gameObject.activeInHierarchy; }
    public void OnPoolRelease() { Releases++; ActiveOnRelease = gameObject.activeInHierarchy; }
}

public sealed class PoolOwnerProbe : MonoBehaviour
{
    private ComponentPool<PoolProbe> pool;
    public void Configure(PoolProbe prefab)
    {
        pool = new ComponentPool<PoolProbe>(prefab, transform);
        pool.Get(); pool.Get(); pool.Get();
    }
    private void OnDestroy() => pool?.Dispose();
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
            using (var destroyedReturn = new ComponentPool<PoolProbe>(prefab, root.transform))
            {
                var doomed = destroyedReturn.Get(); destroyedReturn.Get(); destroyedReturn.Get();
                UnityEngine.Object.DestroyImmediate(doomed.gameObject);
                Throws<InvalidOperationException>(() => destroyedReturn.Release(doomed));
                destroyedReturn.ReleaseAll();
                Check(destroyedReturn.CountActive == 0 && destroyedReturn.CountInactive == 2, "Destroyed ReleaseAll: 0 active, 2 inactive");
            }
            var disposeRoot = new GameObject("T07 destroyed Dispose");
            var destroyedDispose = new ComponentPool<PoolProbe>(prefab, disposeRoot.transform);
            var storage = disposeRoot.transform.GetChild(0).gameObject;
            var doomedDispose = destroyedDispose.Get(); var survivorA = destroyedDispose.Get(); var survivorB = destroyedDispose.Get();
            UnityEngine.Object.DestroyImmediate(doomedDispose.gameObject);
            SessionState.SetInt("PlumJam.T07.SurvivorA", survivorA.gameObject.GetInstanceID());
            SessionState.SetInt("PlumJam.T07.SurvivorB", survivorB.gameObject.GetInstanceID());
            SessionState.SetInt("PlumJam.T07.Storage", storage.GetInstanceID());
            destroyedDispose.Dispose(); destroyedDispose.Dispose();
            Check(destroyedDispose.CountActive == 0 && destroyedDispose.CountInactive == 0, "Destroyed Dispose counts");
            Check(survivorA.Releases == 0 && survivorB.Releases == 0, "Dispose must not invoke return hooks");
            UnityEngine.Object.Destroy(disposeRoot);
            // Keep active actors in the personal scene for the subsequent Play-stop teardown check.
            var owner = new GameObject("T07 Play-stop owner"); owner.AddComponent<PoolOwnerProbe>().Configure(prefab);
            return "PASS T07: existing lifecycle/pose/reuse/foreign/double return/cap/Clear checks, destroyed ReleaseAll (active=0, inactive=2), destroyed Dispose (twice, no return hooks). Three active actors remain for Play-stop verification.";
        }
        finally
        {
            pool?.Dispose(); other?.Dispose();
            UnityEngine.Object.Destroy(root);
            UnityEngine.Object.Destroy(template);
        }
    }
    public static string VerifyDeferredDestruction()
    {
        if (!Application.isPlaying) throw new Exception("Run after another Play frame.");
        foreach (var key in new[] { "SurvivorA", "SurvivorB", "Storage" })
            Check(EditorUtility.InstanceIDToObject(SessionState.GetInt("PlumJam.T07." + key, 0)) == null, "Dispose destroyed " + key);
        return "PASS T07: both remaining active actors and storage root destroyed on the next frame.";
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

// Assignment 14-15, part B: one ObjectPool per prefab, living in the current scene.
// Bullets and boss projectiles are re-used instead of Instantiate/Destroy on every shot,
// so firing no longer allocates managed memory (check Profiler > GC Alloc).
public class SakuraPool : MonoBehaviour
{
    static SakuraPool instance;
    readonly Dictionary<GameObject, ObjectPool<GameObject>> pools = new Dictionary<GameObject, ObjectPool<GameObject>>();
    readonly Dictionary<GameObject, ObjectPool<GameObject>> owner = new Dictionary<GameObject, ObjectPool<GameObject>>();

    public static int CreatedCount { get; private set; }
    public static int ReusedCount { get; private set; }

    static SakuraPool Instance
    {
        get
        {
            // The pool belongs to the scene: when a level unloads, its pooled objects go with it.
            if (instance == null) instance = new GameObject("SakuraPool").AddComponent<SakuraPool>();
            return instance;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { instance = null; CreatedCount = 0; ReusedCount = 0; }

    ObjectPool<GameObject> PoolFor(GameObject prefab)
    {
        if (pools.TryGetValue(prefab, out var pool)) return pool;
        ObjectPool<GameObject> created = null;
        created = new ObjectPool<GameObject>(
            createFunc: () =>
            {
                var go = Instantiate(prefab);
                go.SetActive(false);
                owner[go] = created;
                CreatedCount++;
                return go;
            },
            actionOnGet: null,                              // Spawn() places the object first, then activates it
            actionOnRelease: go => go.SetActive(false),
            actionOnDestroy: go => { owner.Remove(go); if (go != null) Destroy(go); },
            collectionCheck: false,                         // Release() already guards against double release
            defaultCapacity: 16,
            maxSize: 64);
        pools[prefab] = created;
        return created;
    }

    public static void Prewarm(GameObject prefab, int count)
    {
        if (prefab == null) return;
        var pool = Instance.PoolFor(prefab);
        var temp = new List<GameObject>(count);
        for (int i = pool.CountInactive; i < count; i++) temp.Add(pool.Get());
        foreach (var go in temp) pool.Release(go);
    }

    public static GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        var pool = Instance.PoolFor(prefab);
        bool reuse = pool.CountInactive > 0;
        var go = pool.Get();
        if (reuse) ReusedCount++;
        go.transform.SetPositionAndRotation(position, rotation);
        if (go.TryGetComponent<Rigidbody2D>(out var rb)) { rb.position = position; rb.linearVelocity = Vector2.zero; }
        go.SetActive(true);
        return go;
    }

    public static void Release(GameObject go)
    {
        if (go == null || !go.activeSelf) return;
        if (instance != null && instance.owner.TryGetValue(go, out var pool)) pool.Release(go);
        else Destroy(go); // not from a pool (e.g. created by a test) — old behaviour
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
        pools.Clear();
        owner.Clear();
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace EndlessRunner
{
    /// <summary>Receives pool lifecycle callbacks.</summary>
    public interface IPoolable { void OnSpawned(); void OnDespawned(); }

    /// <summary>Remembers which prefab an instance came from.</summary>
    [DisallowMultipleComponent]
    public sealed class PooledObject : MonoBehaviour
    {
        [System.NonSerialized] public GameObject Prefab;
        [System.NonSerialized] public IPoolable[] Listeners;
        [System.NonSerialized] public bool Active;
    }

    /// <summary>Prefab keyed pool. Prewarm it and gameplay performs no Instantiate or Destroy.</summary>
    public sealed class ObjectPool : MonoBehaviour
    {
        private readonly Dictionary<GameObject, Stack<PooledObject>> free = new Dictionary<GameObject, Stack<PooledObject>>();
        /// <summary>Instances created since start. Stable after prewarm means no runtime instantiation.</summary>
        public int CreatedCount { get; private set; }

        /// <summary>Ensures at least <paramref name="count"/> idle instances exist.</summary>
        public void Prewarm(GameObject prefab, int count)
        {
            if (prefab == null) return;
            var s = StackFor(prefab);
            while (s.Count < count) s.Push(Create(prefab));
        }

        /// <summary>Activates an instance at a position.</summary>
        public GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation)
        {
            if (prefab == null) return null;
            var s = StackFor(prefab);
            var p = s.Count > 0 ? s.Pop() : Create(prefab);
            p.transform.SetPositionAndRotation(position, rotation);
            p.Active = true; p.gameObject.SetActive(true);
            for (int i = 0; i < p.Listeners.Length; i++) p.Listeners[i].OnSpawned();
            return p.gameObject;
        }

        /// <summary>Returns an instance. Double returns are ignored.</summary>
        public void Despawn(GameObject go)
        {
            if (go == null || !go.TryGetComponent(out PooledObject p) || !p.Active) return;
            for (int i = 0; i < p.Listeners.Length; i++) p.Listeners[i].OnDespawned();
            p.Active = false; go.SetActive(false);
            StackFor(p.Prefab).Push(p);
        }

        private Stack<PooledObject> StackFor(GameObject prefab)
        {
            if (!free.TryGetValue(prefab, out var s)) free[prefab] = s = new Stack<PooledObject>(16);
            return s;
        }

        private PooledObject Create(GameObject prefab)
        {
            var go = Instantiate(prefab, transform); CreatedCount++;
            if (!go.TryGetComponent(out PooledObject p)) p = go.AddComponent<PooledObject>();
            p.Prefab = prefab; p.Listeners = go.GetComponentsInChildren<IPoolable>(true); p.Active = false;
            go.SetActive(false); return p;
        }
    }
}

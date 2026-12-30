using System;
using System.Collections.Generic;
using UnityEngine;

namespace EndlessRunner
{
    /// <summary>Animates, attracts and collects every active coin from one place.</summary>
    public sealed class CoinField
    {
        private sealed class Coin { public GameObject Go; public Transform T; public Vector3 Pos; public bool Pulled; }
        private readonly List<Coin> active = new List<Coin>(256); private readonly Stack<Coin> spare = new Stack<Coin>(256);
        private readonly ObjectPool pool; private readonly GameObject prefab; private float spin;
        public CoinField(ObjectPool p, GameObject coinPrefab) { pool = p; prefab = coinPrefab; }

        /// <summary>Raised with the coin's position.</summary>
        public event Action<Vector3> Collected;
        public int Count => active.Count;

        public void Spawn(float x, float y, float z)
        {
            var c = spare.Count > 0 ? spare.Pop() : new Coin();
            c.Pos = new Vector3(x, y, z); c.Pulled = false; c.Go = pool.Spawn(prefab, c.Pos, Quaternion.identity); c.T = c.Go.transform; active.Add(c);
        }

        public void Tick(Vector3 player, float height, bool magnet, float despawnZ, float dt)
        {
            spin = Mathf.Repeat(spin + dt * 190f, 360f);
            var centre = player + Vector3.up * (height * 0.5f);
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var c = active[i]; float dz = c.Pos.z - player.z;
                if (c.Pos.z < despawnZ) { Release(i); continue; }
                if (dz > 75f) continue;
                if (magnet && !c.Pulled && dz < 16f && dz > -2f) c.Pulled = true;
                if (c.Pulled) c.Pos = Vector3.MoveTowards(c.Pos, centre, (30f + 26f * (1f - Mathf.Clamp01(dz / 16f))) * dt);
                bool near = c.Pulled ? (c.Pos - centre).sqrMagnitude < 0.5f
                    : Mathf.Abs(dz) < 0.75f && Mathf.Abs(c.Pos.x - player.x) < 0.95f && c.Pos.y > player.y - 0.35f && c.Pos.y < player.y + height + 0.55f;
                if (near) { var at = c.Pos; Release(i); Collected?.Invoke(at); continue; }
                float bob = c.Pulled ? 0f : Mathf.Sin((spin * 2f + c.Pos.z * 24f) * Mathf.Deg2Rad) * 0.07f;
                c.T.SetPositionAndRotation(new Vector3(c.Pos.x, c.Pos.y + bob, c.Pos.z), Quaternion.Euler(0f, spin + c.Pos.z * 14f, 0f));
            }
        }

        public void Clear() { for (int i = active.Count - 1; i >= 0; i--) Release(i); }
        private void Release(int i)
        {
            var c = active[i]; int last = active.Count - 1; active[i] = active[last]; active.RemoveAt(last);
            pool.Despawn(c.Go); c.Go = null; c.T = null; spare.Push(c);
        }
    }
}

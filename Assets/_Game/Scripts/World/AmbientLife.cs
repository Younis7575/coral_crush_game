using System.Collections.Generic;
using UnityEngine;

namespace EndlessRunner
{
    /// <summary>Keeps a few pooled animals swimming beside and above the track. They never touch gameplay.</summary>
    public sealed class AmbientLife : MonoBehaviour
    {
        private struct Animal { public GameObject Go; public Transform T; public Creature C; public Vector3 Pos, Heading; public float Phase; }
        [SerializeField] private ObjectPool pool;
        [SerializeField] private float ahead = 95f, behind = 12f;
        private readonly List<Animal> active = new List<Animal>(24); private int limit = 10; private float nextZ; private ThemeConfig theme; private bool menu;

        /// <summary>Largest number of animals at a time, set by the quality tier.</summary>
        public void SetLimit(int count) => limit = count;
        public void Initialize(GameCatalog c) { foreach (var t in c.themes) foreach (var p in t.creatures) pool.Prewarm(p, 4); }
        public void SetTheme(ThemeConfig t) => theme = t;

        /// <summary>Removes every animal and fills the view again.</summary>
        public void Restart(float playerZ, bool inMenu)
        {
            for (int i = active.Count - 1; i >= 0; i--) pool.Despawn(active[i].Go); active.Clear(); menu = inMenu; nextZ = playerZ + 14f; if (theme == null || theme.creatures.Length == 0) return;
            if (inMenu) for (int i = 0; i < Mathf.Min(limit, 7); i++) Spawn(playerZ - 7f - i * 3.4f, true); else while (nextZ < playerZ + ahead && active.Count < limit) Spawn(nextZ, false);
        }

        public void Tick(float playerZ, float dt)
        {
            if (theme == null) return; float time = Time.time;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var a = active[i]; a.Pos += a.Heading * (a.C.speed * dt); active[i] = a;
                if (menu ? Mathf.Abs(a.Pos.x) > 19f : a.Pos.z < playerZ - behind || Mathf.Abs(a.Pos.x) > 26f) { pool.Despawn(a.Go); active[i] = active[active.Count - 1]; active.RemoveAt(active.Count - 1); if (menu) Spawn(a.Pos.z, true, a.Pos.x > 0f ? -17f : 17f); continue; }
                a.T.position = a.Pos + Vector3.up * (Mathf.Sin(time * a.C.bobRate + a.Phase) * a.C.bob);
            }
            if (!menu && active.Count < limit && playerZ + ahead > nextZ && theme.creatures.Length > 0) Spawn(playerZ + ahead, false);
        }

        private void Spawn(float z, bool across, float side = 0f)
        {
            var prefab = theme.creatures[Random.Range(0, theme.creatures.Length)]; var go = pool.Spawn(prefab, Vector3.zero, Quaternion.identity); var c = go.GetComponent<Creature>(); float s = Random.value < 0.5f ? -1f : 1f, angle = across ? 90f : Random.Range(20f, c.turn);
            float x = across ? side != 0f ? side : Random.Range(-14f, 14f) : s * Random.Range(c.minSide, c.maxSide); if (across && side != 0f) s = Mathf.Sign(side);
            // Animals swim against the runner and gently toward or away from the track.
            var heading = across ? new Vector3(-s, 0f, 0f) : Quaternion.Euler(0f, 180f + s * angle, 0f) * Vector3.forward; var pos = new Vector3(x, Random.Range(c.minHeight, c.maxHeight), z);
            if (!across && Mathf.Sign(heading.x) == -Mathf.Sign(x)) heading.x *= 0.25f; go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(heading));
            active.Add(new Animal { Go = go, T = go.transform, C = c, Pos = pos, Heading = heading, Phase = Random.value * 6f }); nextZ = Mathf.Max(nextZ, z) + ahead / Mathf.Max(1, limit) * Random.Range(0.7f, 1.3f);
        }
    }
}

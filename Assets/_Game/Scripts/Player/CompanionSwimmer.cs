using UnityEngine;

namespace EndlessRunner
{
    /// <summary>Moves the equipped companion beside the runner. It never touches gameplay.</summary>
    public sealed class CompanionSwimmer : MonoBehaviour
    {
        private const float Side = 1.0f, SwitchAt = 0.7f;
        private CompanionData shown; private GameObject model; private Vector3 offset; private float side = 1f, time;

        /// <summary>Shows a companion, or none for null.</summary>
        public void Show(CompanionData c)
        {
            if (c == shown) return; shown = c; if (model != null) Destroy(model); model = c != null && c.prefab != null ? Instantiate(c.prefab, transform) : null;
        }

        /// <summary>Follows the runner. While a shop sheet covers the lower half it swims higher. It stays on the side with more room.</summary>
        public void Tick(Vector3 runner, bool menu, bool sheet, float dt)
        {
            if (model == null) return; time += dt; float wave = Mathf.Sin(time * shown.bobRate) * shown.bob; Vector3 want;
            if (menu) want = new Vector3(-0.48f + Mathf.Sin(time * 0.7f) * 0.06f, (sheet ? 1.25f : 0.82f) + wave, 0.5f + Mathf.Cos(time * 0.7f) * 0.1f);
            else { if (runner.x > SwitchAt) side = -1f; else if (runner.x < -SwitchAt) side = 1f; want = new Vector3(side * Side + Mathf.Sin(time * 1.3f) * 0.08f, 1.5f + wave, -0.15f + Mathf.Sin(time * 0.9f) * 0.12f); }
            var before = offset; offset = Vector3.Lerp(offset, want, 1f - Mathf.Exp(-5f * dt)); float drift = dt > 0f ? (offset.x - before.x) / dt : 0f;
            transform.SetPositionAndRotation(runner + offset, menu ? Quaternion.Euler(0f, 100f + Mathf.Sin(time * 0.7f) * 25f, 0f) : Quaternion.Euler(-wave * 60f, Mathf.Clamp(drift * 14f, -50f, 50f), Mathf.Clamp(-drift * 8f, -30f, 30f)));
        }
        /// <summary>Appears at its place at once, for example at the start of a run.</summary>
        public void Snap(bool menu) => offset = menu ? new Vector3(-0.48f, 0.82f, 0.5f) : new Vector3(side = 1f, 1.5f, -0.15f);
    }
}

using System;
using UnityEngine;

namespace EndlessRunner
{
    /// <summary>
    /// The great shark attacks from behind. The lanes it is going to use light up first, and at least one lane always stays safe.
    /// </summary>
    public sealed class SharkHunt : MonoBehaviour
    {
        public const float Lunge = 0.62f, Behind = 15f, Ahead = 34f, Pause = 0.45f;
        [SerializeField] private Transform[] sharks = Array.Empty<Transform>();
        [SerializeField] private Transform[] warnings = Array.Empty<Transform>();
        private System.Random rng = new System.Random(1); private float timer, warnTime; private int mask, stage; private bool bitten;
        /// <summary>Lanes (bit mask) that are marked or under attack.</summary>
        public int Danger => stage > 0 ? mask : 0;
        public bool Active { get; private set; }
        public int Bites { get; private set; }
        /// <summary>Raised when the shark reaches the runner's lane.</summary>
        public event Action Bitten;
        /// <summary>Raised when new lanes are marked.</summary>
        public event Action Warned;

        /// <summary>Warning time in seconds: always enough to cross two lanes.</summary>
        public static float WarnTime(float difficulty) => Mathf.Lerp(1.15f, 0.8f, difficulty);
        public void Begin(int seed) { rng = new System.Random(seed); Active = true; Bites = 0; stage = 0; timer = 1.3f; gameObject.SetActive(true); Hide(); }
        public void End() { Active = false; stage = 0; Hide(); gameObject.SetActive(false); }
        private void Hide() { foreach (var s in sharks) if (s != null) s.gameObject.SetActive(false); foreach (var w in warnings) if (w != null) w.gameObject.SetActive(false); }

        /// <summary>Picks lanes around the runner. Never all three.</summary>
        public static int Pick(System.Random rng, int lane, float difficulty)
        {
            int m = 1 << lane; if (rng.NextDouble() < 0.2 + 0.6 * difficulty) m |= 1 << (lane + 1 + rng.Next(2)) % 3; return m;
        }

        /// <param name="attack">False near the end of the section, so that no attack is cut off.</param>
        public void Tick(PlayerMotor m, float difficulty, bool attack, float dt)
        {
            if (!Active) return; timer -= dt;
            if (stage == 0) { if (timer > 0f || !attack) return; mask = Pick(rng, m.Lane, difficulty); stage = 1; timer = warnTime = WarnTime(difficulty); Show(m); Warned?.Invoke(); }
            if (stage == 1)
            {
                float k = 1f - Mathf.Clamp01(timer / warnTime);
                for (int i = 0; i < warnings.Length; i++) if (warnings[i].gameObject.activeSelf) { warnings[i].position = new Vector3(warnings[i].position.x, 0.06f, m.Z - 3f); warnings[i].localScale = new Vector3(0.55f + 0.45f * k, 1f, 1f); }
                if (timer <= 0f) { stage = 2; timer = Lunge; bitten = false; for (int i = 0; i < sharks.Length; i++) sharks[i].gameObject.SetActive((mask & 1 << i) != 0); }
            }
            if (stage != 2) return;
            float t = 1f - Mathf.Clamp01(timer / Lunge), z = Mathf.Lerp(-Behind, Ahead, t);
            for (int i = 0; i < sharks.Length; i++)
            {
                if (warnings[i].gameObject.activeSelf) warnings[i].position = new Vector3(warnings[i].position.x, 0.06f, m.Z - 3f); if (!sharks[i].gameObject.activeSelf) continue;
                sharks[i].SetPositionAndRotation(new Vector3(m.LaneX(i), 0.35f + Mathf.Sin(t * Mathf.PI) * 0.5f, m.Z + z), Quaternion.Euler(Mathf.Lerp(-8f, 10f, t), 0f, Mathf.Sin(t * 14f) * 5f));
                if (!bitten && z > -2.6f && z < 1.4f && !m.Flying && Mathf.Abs(m.X - m.LaneX(i)) < 1.05f) { bitten = true; Bites++; Bitten?.Invoke(); }
            }
            if (timer <= 0f) { Hide(); stage = 0; timer = Pause; }
        }
        private void Show(PlayerMotor m) { for (int i = 0; i < warnings.Length; i++) { bool on = (mask & 1 << i) != 0; warnings[i].gameObject.SetActive(on); if (on) warnings[i].position = new Vector3(m.LaneX(i), 0.06f, m.Z - 3f); } }
    }
}

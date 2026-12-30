using UnityEngine;

namespace EndlessRunner
{
    /// <summary>Security drone that closes in after a stumble and catches the player after a second one.</summary>
    public sealed class ChaserController : MonoBehaviour
    {
        [SerializeField] private Transform model;
        [SerializeField] private float farDistance = 14f, nearDistance = 2.4f;
        private float threat, gap = 14f, x, window; private bool caught;
        /// <summary>True while another stumble would end the run.</summary>
        public bool Threatening => threat > 0f;

        public void ResetChase(float stumbleWindow) { window = stumbleWindow; threat = stumbleWindow * 0.7f; gap = nearDistance; x = 0f; caught = false; gameObject.SetActive(true); }
        /// <summary>Registers a stumble; returns true when the player is caught.</summary>
        public bool OnStumble() { bool lost = Threatening && gap < farDistance * 0.75f; threat = window; return lost; }
        public void OnCrash() => caught = true;
        public void Release() { caught = false; threat = 0f; gap = farDistance; }

        public void Tick(PlayerMotor m, float dt)
        {
            threat = Mathf.Max(0f, threat - dt);
            float target = caught ? 1.7f : Threatening ? nearDistance : farDistance;
            gap = Mathf.MoveTowards(gap, target, dt * (caught ? 9f : target < gap ? 16f : 3.5f)); x = Mathf.Lerp(x, m.X, 1f - Mathf.Exp(-5f * dt));
            float t = Time.time; float side = Mathf.Lerp(1.5f, 0f, Mathf.InverseLerp(2.4f, 1.7f, gap)); // stays beside the runner, never between them and the camera
            transform.position = new Vector3(x + (x > 0.5f ? -side : side), 1.75f + Mathf.Sin(t * 3f) * 0.14f + (m.Flying ? 0f : m.Y * 0.8f), m.Z - gap);
            if (model != null) model.localRotation = Quaternion.Euler(12f, Mathf.Sin(t * 1.7f) * 8f, (m.X - x) * -14f);
        }
    }
}

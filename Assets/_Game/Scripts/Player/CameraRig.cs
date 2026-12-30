using UnityEngine;

namespace EndlessRunner
{
    /// <summary>Damped chase camera with speed FOV, shake, crash framing and a menu orbit.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraRig : MonoBehaviour
    {
        [SerializeField] private Vector3 offset = new Vector3(0f, 3.5f, -6.2f);
        [SerializeField] private Vector3 lookOffset = new Vector3(0f, 1.25f, 6f);
        [SerializeField] private Vector3 menuPosition = new Vector3(1.1f, 1.45f, 4.3f);
        [SerializeField] private Vector3 menuLook = new Vector3(0f, 1.0f, 0f);
        [SerializeField] private float baseFov = 58f, maxFov = 70f, damping = 9f;
        private Camera cam; private float shake, blend = 1f, x, y; private Vector3 fromPos; private Quaternion fromRot;

        private void Awake() => cam = GetComponent<Camera>();
        /// <summary>Adds an impact shake, 0 to 1.</summary>
        public void Shake(float amount) { if (!ReducedMotion) shake = Mathf.Max(shake, amount); }
        /// <summary>Turns off shake and speed zoom.</summary>
        public bool ReducedMotion { get; set; }
        /// <summary>Blends smoothly from the current view into the next mode.</summary>
        public void BeginBlend() { blend = 0f; fromPos = transform.position; fromRot = transform.rotation; }
        /// <summary>Clears follow damping when the player is teleported.</summary>
        public void Snap(PlayerMotor m) { x = m.X; y = m.Y; }

        /// <summary>Raises the character on screen while a bottom sheet is open.</summary>
        public bool SheetOpen { get; set; }
        private float sheet, wide;
        /// <summary>Moves back to show what comes from behind.</summary>
        public bool Wide { get; set; }

        public void TickMenu(Vector3 focus, float dt)
        {
            sheet = Mathf.Lerp(sheet, SheetOpen ? 1f : 0f, 1f - Mathf.Exp(-7f * dt)); var menuLook = this.menuLook + Vector3.down * (sheet * 0.98f);
            var p = focus + menuPosition + new Vector3(Mathf.Sin(Time.unscaledTime * 0.35f) * 0.12f, 0f, 0f);
            Apply(p, Quaternion.LookRotation(focus + menuLook - p), 42f, dt);
        }

        public void TickRun(PlayerMotor m, float speed01, bool crashed, float dt)
        {
            float k = 1f - Mathf.Exp(-damping * dt);
            x = Mathf.Lerp(x, m.X * 0.78f, k); y = Mathf.Lerp(y, m.Y * (m.Flying ? 0.92f : 0.62f), k * 0.6f);
            wide = Mathf.MoveTowards(wide, Wide && !crashed ? 1f : 0f, dt * 1.2f); var focus = new Vector3(x, y, m.Z);
            var p = focus + (crashed ? new Vector3(1.6f, 2.0f, -4.2f) : offset + new Vector3(0f, 1.6f, -3.2f) * wide);
            var look = focus + (crashed ? new Vector3(0f, 0.6f, 0.4f) : lookOffset);
            Apply(p, Quaternion.LookRotation(look - p), Mathf.Lerp(baseFov, maxFov, ReducedMotion ? 0f : speed01), dt);
        }

        private void Apply(Vector3 p, Quaternion r, float fov, float dt)
        {
            if ((fromPos - p).sqrMagnitude > 1600f) blend = 1f; // after a long run a flight back would only show empty water
            if (blend < 1f)
            {
                blend = Mathf.Min(1f, blend + dt / 0.8f); float t = Mathf.SmoothStep(0f, 1f, blend);
                p = Vector3.Lerp(fromPos, p, t); r = Quaternion.Slerp(fromRot, r, t);
            }
            shake = Mathf.MoveTowards(shake, 0f, dt * 2.2f);
            if (shake > 0f)
            {
                float t = Time.unscaledTime * 28f, a = shake * shake * 0.35f;
                p += r * new Vector3((Mathf.PerlinNoise(t, 0f) - 0.5f) * 2f * a, (Mathf.PerlinNoise(0f, t) - 0.5f) * 2f * a, 0f);
            }
            transform.SetPositionAndRotation(p, r);
            // Portrait phones: hold horizontal coverage so all three lanes stay visible on tall screens.
            float widen = Mathf.Clamp(0.5625f / Mathf.Max(0.3f, cam.aspect), 1f, 1.3f);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, Mathf.Min(85f, fov * widen), 1f - Mathf.Exp(-6f * dt));
        }
    }
}

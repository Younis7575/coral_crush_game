using UnityEngine;

namespace EndlessRunner
{
    /// <summary>A ring, bubble, crystal, lantern or pearl on the track.</summary>
    public sealed class TrackSpecial : MonoBehaviour
    {
        [SerializeField] private SpecialKind kind;
        [SerializeField] private Transform model;
        public SpecialKind Kind => kind;
        public void Configure(SpecialKind k, Transform m) { kind = k; model = m; }
        public void Animate(float time)
        {
            if (model == null) return;
            switch (kind)
            {
                case SpecialKind.Ring: model.localRotation = Quaternion.Euler(0f, 0f, time * 60f); break;
                case SpecialKind.Bounce: float s = 1f + Mathf.Sin(time * 5f) * 0.05f; model.localScale = new Vector3(s, 2f - s, s); break;
                default: model.localPosition = new Vector3(0f, Mathf.Sin(time * 3f) * 0.12f, 0f); model.localRotation = Quaternion.Euler(0f, time * 100f, 0f); break;
            }
        }
        /// <summary>True when a runner of this size touches it.</summary>
        public bool Touches(Vector3 offset, PlayerMotor m) => kind switch
        {
            SpecialKind.Ring => Mathf.Abs(offset.x) < 1.15f && Mathf.Abs(offset.y - 0.8f) < 1.15f,
            SpecialKind.Bounce => Mathf.Abs(offset.x) < 1.05f && m.Y < 0.5f && !m.Flying,
            _ => Mathf.Abs(offset.x) < 1f && offset.y > -0.6f && offset.y < m.Height + 0.7f,
        };
    }
}

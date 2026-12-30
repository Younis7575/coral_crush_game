using UnityEngine;

namespace EndlessRunner
{
    /// <summary>Visual and type of a power-up lying on the track.</summary>
    public sealed class PowerUpPickup : MonoBehaviour
    {
        [SerializeField] private PowerUpType type;
        [SerializeField] private Transform model;
        public PowerUpType Type => type;
        public void Configure(PowerUpType t, Transform m) { type = t; model = m; }
        /// <summary>Floats and spins the model.</summary>
        public void Animate(float time) { if (model == null) return; model.localPosition = new Vector3(0f, Mathf.Sin(time * 3f) * 0.12f, 0f); model.localRotation = Quaternion.Euler(0f, time * 110f, 0f); }
    }
}

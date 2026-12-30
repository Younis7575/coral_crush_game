using System;
using UnityEngine;

namespace EndlessRunner
{
    /// <summary>Pooled obstacle. Its boxes are relative to the pivot at the centre of the near edge.</summary>
    public sealed class Obstacle : MonoBehaviour, IPoolable
    {
        /// <summary>Authoring data for one collision box or ramp.</summary>
        [Serializable]
        public struct Box { public float z, halfWidth, length, bottom, top; public bool ramp; }

        [SerializeField] private CellType type;
        [SerializeField] private Box[] boxes = Array.Empty<Box>();
        [Tooltip("Spun while the vehicle moves.")]
        [SerializeField] private Transform[] wheels = Array.Empty<Transform>();
        private ObstacleVolume[] volumes; private ObstacleField field; private float meetZ, ratio, range, drop; private bool fell;

        public CellType Type => type;
        public Box[] Boxes => boxes;
        /// <summary>Track position after which the obstacle can be recycled.</summary>
        public float EndZ { get; private set; }

        /// <summary>Used by the scene builder.</summary>
        public void Configure(CellType t, Box[] b, Transform[] w) { type = t; boxes = b; wheels = w ?? Array.Empty<Transform>(); }

        /// <summary>
        /// Registers collision. Moving vehicles are positioned from the player's distance to the meeting
        /// point, so they always arrive exactly where the generator planned, at any speed or frame rate.
        /// </summary>
        public void Place(ObstacleField f, float x, float z, float moveRatio, float moveRange, float dropFrom = 0f)
        {
            field = f; meetZ = z; ratio = moveRatio; range = moveRange; EndZ = z; drop = dropFrom; fell = dropFrom <= 0f; if (!fell) Hang(0f);
            if (volumes == null) { volumes = new ObstacleVolume[boxes.Length]; for (int i = 0; i < volumes.Length; i++) volumes[i] = new ObstacleVolume(); }
            for (int i = 0; i < boxes.Length; i++)
            {
                var b = boxes[i]; var v = volumes[i];
                v.X = x; v.Z = z + b.z; v.HalfWidth = b.halfWidth; v.Length = b.length; v.Bottom = b.bottom; v.Top = b.top; v.IsRamp = b.ramp;
                EndZ = Mathf.Max(EndZ, v.Z + v.Length); field.Add(v);
            }
        }

        private void Hang(float k) { var p = transform.position; p.y = drop * (1f - k * k); transform.SetPositionAndRotation(p, Quaternion.Euler(0f, 0f, 24f * (1f - k))); }
        /// <summary>
        /// Lets a hanging obstacle fall. It is on the ground long before the runner arrives; collision counts from the start.
        /// Returns true in the frame in which it lands.
        /// </summary>
        public bool TickFall(float playerZ, float speed) { if (fell) return false; float eta = (meetZ - playerZ) / Mathf.Max(1f, speed), k = Mathf.Clamp01((2.1f - eta) / 0.85f); Hang(k); return fell = k >= 1f; }
        /// <summary>Moves an oncoming vehicle.</summary>
        public void TickMovement(float playerZ, float dt)
        {
            if (ratio <= 0f) return;
            float z = meetZ + Mathf.Min(range, meetZ - playerZ) * ratio, moved = transform.position.z - z;
            var p = transform.position; p.z = z; transform.position = p;
            for (int i = 0; i < boxes.Length; i++) volumes[i].Z = z + boxes[i].z;
            for (int i = 0; i < wheels.Length; i++) wheels[i].Rotate(moved * 150f, 0f, 0f, Space.Self);
        }

        public void OnSpawned() { }
        public void OnDespawned() { if (field == null || volumes == null) return; for (int i = 0; i < volumes.Length; i++) field.Remove(volumes[i]); field = null; }
    }
}

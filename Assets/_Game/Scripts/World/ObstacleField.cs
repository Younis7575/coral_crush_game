using System.Collections.Generic;
using UnityEngine;

namespace EndlessRunner
{
    /// <summary>Axis aligned obstacle volume. Z is the near edge.</summary>
    public sealed class ObstacleVolume
    {
        public float X, Z, HalfWidth = 1f, Length = 1f, Bottom, Top = 1f;
        /// <summary>A ramp rises from ground level at Z to Top at Z + Length.</summary>
        public bool IsRamp;
        /// <summary>Set once the player has been allowed through.</summary>
        public bool Ignored;
        /// <summary>Set once the player is past the near edge.</summary>
        public bool Passed;
        public float SurfaceAt(float z) => IsRamp ? Top * Mathf.Clamp01((z - Z) / Length) : Top;
    }

    /// <summary>Outcome of a collision query.</summary>
    public enum HitKind { None, Front, Side }

    /// <summary>
    /// Deterministic collision world. Lane runners need only boxes and ramps, so this replaces
    /// rigidbodies: no physics step, no allocations and identical behaviour in tests.
    /// </summary>
    public sealed class ObstacleField : IGroundProvider
    {
        private const float PlayerHalfWidth = 0.28f, PlayerHalfDepth = 0.22f, RampSideTolerance = 0.9f;
        private readonly List<ObstacleVolume> volumes = new List<ObstacleVolume>(64);
        public int Count => volumes.Count;
        /// <summary>Active volumes, for tools and automated play.</summary>
        public IReadOnlyList<ObstacleVolume> Volumes => volumes;
        public void Add(ObstacleVolume v) { v.Ignored = v.Passed = false; volumes.Add(v); }
        public void Remove(ObstacleVolume v) => volumes.Remove(v);
        public void Clear() => volumes.Clear();

        /// <summary>Highest walkable surface under a point that can be stepped onto from <paramref name="feetY"/>.</summary>
        public float GroundHeight(float x, float z, float feetY, float step)
        {
            float best = 0f;
            for (int i = 0; i < volumes.Count; i++)
            {
                var v = volumes[i];
                if (v.Ignored || Mathf.Abs(x - v.X) > v.HalfWidth || z < v.Z - 0.1f || z > v.Z + v.Length) continue;
                float top = v.SurfaceAt(z);
                if (top <= feetY + (v.IsRamp ? RampSideTolerance : step) && top > best) best = top;
            }
            return best;
        }

        /// <summary>Tests the player's box and reports whether it was hit head on or from the side.</summary>
        public HitKind Test(float x, float z, float feetY, float height, float step, bool changingLane, out ObstacleVolume hit)
        {
            for (int i = 0; i < volumes.Count; i++)
            {
                var v = volumes[i];
                if (v.Ignored || !Overlaps(v, x, z)) continue;
                if (feetY >= v.SurfaceAt(z) - (v.IsRamp ? RampSideTolerance : step) || feetY + height <= v.Bottom) continue;
                hit = v;
                return changingLane && z > v.Z + 0.55f ? HitKind.Side : HitKind.Front;
            }
            hit = null; return HitKind.None;
        }

        /// <summary>Lets the player leave every volume around them, used when invulnerability ends or a board breaks.</summary>
        public void IgnoreNear(float z, float behind, float ahead)
        {
            for (int i = 0; i < volumes.Count; i++)
                if (volumes[i].Z <= z + ahead && volumes[i].Z + volumes[i].Length >= z - behind) volumes[i].Ignored = true;
        }

        private static bool Overlaps(ObstacleVolume v, float x, float z) =>
            Mathf.Abs(x - v.X) < v.HalfWidth + PlayerHalfWidth && z + PlayerHalfDepth > v.Z && z - PlayerHalfDepth < v.Z + v.Length;
    }
}

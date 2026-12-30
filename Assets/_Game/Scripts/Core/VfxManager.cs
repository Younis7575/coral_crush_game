using System;
using UnityEngine;

namespace EndlessRunner
{
    /// <summary>Every one-shot effect.</summary>
    public enum VfxId { Coin, PowerUp, BoardOn, BoardBreak, Land, Step, Crash, Celebrate, Gem, ShieldBreak }

    /// <summary>Emits from one shared particle system per effect, so nothing is instantiated in play.</summary>
    public sealed class VfxManager : MonoBehaviour
    {
        [Serializable] public sealed class Entry { public VfxId id; public ParticleSystem system; public int count = 12; }
        [SerializeField] private Entry[] entries;
        [SerializeField] private ParticleSystem jetFlames, speedLines, boardTrail, runTrail, boostTrail;
        [Tooltip("Bubbles and plankton that fill the water around the camera.")]
        [SerializeField] private ParticleSystem[] water;
        private float density = 1f; private bool reduced; private float[] waterRates;
        public void SetDensity(float d)
        {
            density = d; if (waterRates == null) { waterRates = new float[water.Length]; for (int i = 0; i < water.Length; i++) waterRates[i] = water[i].emission.rateOverTime.constant; }
            for (int i = 0; i < water.Length; i++) { var e = water[i].emission; e.rateOverTime = waterRates[i] * d; }
        }
        /// <summary>Hides speed lines for players who prefer less motion.</summary>
        public void SetReducedMotion(bool on) { reduced = on; if (on) SetSpeedLines(false); }
        public void Play(VfxId id, Vector3 position)
        {
            for (int i = 0; i < entries.Length; i++)
            {
                if (entries[i].id != id || entries[i].system == null) continue;
                // Moving a world space system before Emit avoids the per particle override path.
                entries[i].system.transform.position = position; entries[i].system.Emit(Mathf.Max(1, Mathf.RoundToInt(entries[i].count * density)));
            }
        }
        public void SetJet(bool on) => Toggle(jetFlames, on);
        public void SetBoost(bool on) => Toggle(boostTrail, on);
        public void SetSpeedLines(bool on) => Toggle(speedLines, on && !reduced);
        public void SetBoardTrail(bool on, Color c) { if (boardTrail != null) { var m = boardTrail.main; m.startColor = c; } Toggle(boardTrail, on); }
        /// <summary>Applies the equipped trail.</summary>
        public void SetTrail(TrailData t) { if (runTrail == null || t == null) return; var m = runTrail.main; m.startColor = new ParticleSystem.MinMaxGradient(t.colorA, t.colorB); m.startSize = new ParticleSystem.MinMaxCurve(t.size * 0.4f, t.size); var e = runTrail.emission; e.rateOverTime = t.rate; }
        public void SetRunning(bool on) => Toggle(runTrail, on);
        private static void Toggle(ParticleSystem p, bool on) { if (p == null || p.isEmitting == on) return; if (on) p.Play(true); else p.Stop(true, ParticleSystemStopBehavior.StopEmitting); }
    }
}

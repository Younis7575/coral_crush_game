using System;
using UnityEngine;

namespace EndlessRunner
{
    /// <summary>Every one-shot effect.</summary>
    public enum VfxId { Coin, PowerUp, BoardOn, BoardBreak, Land, Step, Crash, Celebrate }

    /// <summary>Emits from one shared particle system per effect, so nothing is instantiated in play.</summary>
    public sealed class VfxManager : MonoBehaviour
    {
        [Serializable] public sealed class Entry { public VfxId id; public ParticleSystem system; public int count = 12; }
        [SerializeField] private Entry[] entries;
        [SerializeField] private ParticleSystem jetFlames, speedLines, boardTrail;
        private float density = 1f;
        public void SetDensity(float d) => density = d;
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
        public void SetSpeedLines(bool on) => Toggle(speedLines, on);
        public void SetBoardTrail(bool on, Color c) { if (boardTrail != null) { var m = boardTrail.main; m.startColor = c; } Toggle(boardTrail, on); }
        private static void Toggle(ParticleSystem p, bool on) { if (p == null || p.isEmitting == on) return; if (on) p.Play(true); else p.Stop(true, ParticleSystemStopBehavior.StopEmitting); }
    }
}

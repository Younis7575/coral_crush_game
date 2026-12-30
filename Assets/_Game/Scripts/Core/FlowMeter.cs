using System;

namespace EndlessRunner
{
    /// <summary>
    /// Fills up through skilful play: close calls, rings and long coin streaks. A full meter starts the Ocean Rush, which
    /// doubles the score and pulls in coins for a few seconds.
    /// </summary>
    public sealed class FlowMeter
    {
        private const float Fade = 0.012f;
        private readonly float seconds; private float left;
        public FlowMeter(float rushSeconds) => seconds = rushSeconds;
        /// <summary>0 to 1. While the rush is on it shows the time that is left.</summary>
        public float Value { get; private set; }
        public bool Active => left > 0f;
        /// <summary>Multiplies everything that is added.</summary>
        public float Gain { get; set; } = 1f;
        /// <summary>Raised with true when the rush begins and false when it ends.</summary>
        public event Action<bool> Changed;
        public void Add(float amount) { if (Active || amount <= 0f) return; Value = Math.Min(1f, Value + amount * Gain); if (Value < 1f) return; left = seconds; Changed?.Invoke(true); }
        public void Tick(float dt)
        {
            if (!Active) { Value = Math.Max(0f, Value - Fade * dt); return; }
            left = Math.Max(0f, left - dt); Value = left / seconds; if (left <= 0f) Changed?.Invoke(false);
        }
        /// <summary>Empties the meter without an event, for a new run.</summary>
        public void Clear() { left = Value = 0f; }
    }

    /// <summary>Recognises obstacles that were avoided at the last moment.</summary>
    public static class CloseCalls
    {
        /// <summary>Counts the obstacles that the runner has just passed closely. Call once per frame after moving.</summary>
        public static int Check(ObstacleField field, PlayerMotor m, float window)
        {
            int n = 0; var list = field.Volumes;
            for (int i = 0; i < list.Count; i++)
            {
                var v = list[i]; if (v.Passed || v.Z > m.Z) continue; v.Passed = true; if (v.Ignored || v.IsRamp || m.Flying) continue;
                bool inLane = Math.Abs(m.X - v.X) < v.HalfWidth + 0.28f;
                if (inLane ? v.Length < 1f && m.SinceVertical < window * 0.78f : m.SinceLane < window && Math.Abs(v.X - m.LaneX(m.PreviousLane)) < 0.1f) n++;
            }
            return n;
        }
    }
}

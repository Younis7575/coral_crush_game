using UnityEngine;

namespace EndlessRunner
{
    /// <summary>Forward speed and difficulty as a function of run time.</summary>
    public sealed class SpeedManager
    {
        private readonly GameplayConfig cfg;
        private float time;
        private float stumble;
        public SpeedManager(GameplayConfig config) { cfg = config; Reset(); }
        /// <summary>Current forward speed in metres per second.</summary>
        public float Speed { get; private set; }
        /// <summary>0 at the start of a run, approaching 1.</summary>
        public float Difficulty { get; private set; }

        public void Reset() { time = 0f; stumble = 0f; Tick(0f); }
        public void Tick(float dt)
        {
            time += dt; stumble = Mathf.MoveTowards(stumble, 0f, dt * 1.2f);
            Difficulty = 1f - Mathf.Exp(-time / cfg.speedRampTime);
            Speed = Mathf.Lerp(cfg.startSpeed, cfg.maxSpeed, Difficulty) * (1f - 0.35f * stumble);
        }
        /// <summary>Briefly slows the runner.</summary>
        public void Stumble() => stumble = 1f;
        /// <summary>Eases difficulty after a revive.</summary>
        public void EaseAfterRevive() { time *= 0.7f; Tick(0f); }
    }
}

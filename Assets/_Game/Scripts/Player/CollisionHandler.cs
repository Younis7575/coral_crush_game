using System;

namespace EndlessRunner
{
    /// <summary>Converts overlaps into crash, stumble or shield events.</summary>
    public sealed class CollisionHandler
    {
        private readonly ObstacleField field; private readonly PlayerMotor motor; private readonly GameplayConfig cfg;
        private bool wasProtected;
        public CollisionHandler(ObstacleField f, PlayerMotor m, GameplayConfig c) { field = f; motor = m; cfg = c; }

        public event Action Crashed;
        public event Action Stumbled;
        /// <summary>A hit absorbed by the hoverboard or the shield.</summary>
        public event Action ShieldHit;

        /// <summary>Checks the player's current box.</summary>
        public void Tick(bool invulnerable, bool shielded)
        {
            if (motor.Flying || invulnerable) { wasProtected = true; return; }
            // Never punish the player for being inside something when protection runs out.
            if (wasProtected) { wasProtected = false; field.IgnoreNear(motor.Z, 1f, 1f); }
            var kind = field.Test(motor.X, motor.Z, motor.Y, motor.Height, cfg.stepHeight, motor.ChangingLane, out var hit);
            if (kind == HitKind.None) return;
            if (shielded) { field.IgnoreNear(motor.Z, 2f, 12f); ShieldHit?.Invoke(); }
            else if (kind == HitKind.Side) { motor.BounceBack(); hit.Ignored = true; Stumbled?.Invoke(); }
            else Crashed?.Invoke();
        }
    }
}

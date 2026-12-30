using System;
using UnityEngine;

namespace EndlessRunner
{
    /// <summary>Supplies walkable surfaces to the motor.</summary>
    public interface IGroundProvider { float GroundHeight(float x, float z, float feetY, float step); }

    /// <summary>Lane, jump and slide simulation, independent of visuals and of Unity physics.</summary>
    public sealed class PlayerMotor
    {
        private readonly GameplayConfig cfg;
        private readonly IGroundProvider ground;
        private float laneTimer, fromX, slideTimer, bufferTimer, airTime;
        private int previousLane = 1;
        private bool slideOnLand, jumping;
        private PlayerCommand buffered;

        public PlayerMotor(GameplayConfig config, IGroundProvider provider) { cfg = config; ground = provider; Reset(); }

        /// <summary>Target lane, 0 to 2.</summary>
        public int Lane { get; private set; }
        public float X { get; private set; }
        public float Y { get; private set; }
        public float Z { get; private set; }
        public float VelocityY { get; private set; }
        public bool Grounded { get; private set; }
        public bool Sliding => slideTimer > 0f;
        public bool ChangingLane => laneTimer < cfg.laneChangeTime;
        public bool Flying { get; private set; }
        /// <summary>Enables the high jump boots.</summary>
        public bool Boots { get; set; }
        /// <summary>Height of the collision box.</summary>
        public float Height => Sliding ? cfg.slideHeight : cfg.standHeight;

        public event Action Jumped;
        /// <summary>Raised on touchdown with the impact speed.</summary>
        public event Action<float> Landed;
        /// <summary>Raised when a slide starts; true when it follows a fast fall and should roll.</summary>
        public event Action<bool> SlideStarted;
        public event Action SlideEnded;
        /// <summary>Raised with -1 or +1.</summary>
        public event Action<int> LaneChanged;

        /// <summary>True inside an ocean current, where up and down change the depth.</summary>
        public bool Swimming { get; private set; }
        /// <summary>Depth in a current, 0 (low) to 2 (high).</summary>
        public int Depth { get; private set; }
        public int PreviousLane => previousLane;
        /// <summary>Seconds since the last lane change and since the last jump or slide.</summary>
        public float SinceLane { get; private set; }
        public float SinceVertical { get; private set; }
        /// <summary>Raised with -1 or +1 when the depth changes.</summary>
        public event Action<int> DepthChanged;
        public float SwimHeight(int depth) => cfg.swimLowest + depth * cfg.swimStep;

        public float LaneX(int lane) => (lane - 1) * cfg.laneWidth;

        public void Reset()
        {
            Lane = previousLane = 1; X = fromX = 0f; Y = 0f; Z = 0f; VelocityY = 0f; Grounded = true; Flying = Swimming = false; Depth = 0; SinceLane = SinceVertical = 99f; Boots = false;
            laneTimer = cfg.laneChangeTime; slideTimer = bufferTimer = airTime = 0f; slideOnLand = jumping = false; buffered = PlayerCommand.None;
        }

        /// <summary>Requests an action. Jumps that are not yet possible are buffered.</summary>
        public void Command(PlayerCommand c)
        {
            if (c == PlayerCommand.Left || c == PlayerCommand.Right) { ChangeLane(c == PlayerCommand.Left ? -1 : 1); return; }
            if (Swimming && (c == PlayerCommand.Jump || c == PlayerCommand.Slide)) { int d = c == PlayerCommand.Jump ? 1 : -1; if (Depth + d < 0 || Depth + d > 2) return; Depth += d; DepthChanged?.Invoke(d); return; }
            if (Flying || c == PlayerCommand.None || c == PlayerCommand.Hoverboard) return;
            if (!TryVertical(c)) { buffered = c; bufferTimer = cfg.inputBuffer; }
        }

        /// <summary>Shortens the current jump when the key is released early.</summary>
        public void ReleaseJump() { if (jumping && VelocityY > 0f) { VelocityY *= 0.55f; jumping = false; } }

        /// <summary>Returns to the previous lane after hitting something from the side.</summary>
        public void BounceBack() { int l = previousLane; previousLane = Lane; Lane = l; fromX = X; laneTimer = 0f; }

        /// <summary>Starts or stops jetpack flight.</summary>
        public void SetFlying(bool on)
        {
            Swimming = false; Flying = on; VelocityY = 0f; if (on) { EndSlide(); Grounded = false; slideOnLand = false; buffered = PlayerCommand.None; }
        }

        /// <summary>Enters or leaves an ocean current.</summary>
        public void SetSwimming(bool on) { SetFlying(on); Swimming = on; Depth = 1; }
        /// <summary>Throws the runner into the air, for example from a bubble.</summary>
        public void Launch(float height) { if (Flying) return; EndSlide(); slideOnLand = jumping = false; Grounded = false; airTime = 99f; VelocityY = cfg.JumpVelocity(height); }

        public void Tick(float dt, float speed)
        {
            SinceLane += dt; SinceVertical += dt; Z += speed * dt;
            if (ChangingLane)
            {
                laneTimer = Mathf.Min(cfg.laneChangeTime, laneTimer + dt);
                X = Mathf.Lerp(fromX, LaneX(Lane), Mathf.SmoothStep(0f, 1f, laneTimer / cfg.laneChangeTime));
            }
            if (Flying) { Y = Mathf.Lerp(Y, Swimming ? SwimHeight(Depth) : cfg.jetpackHeight, 1f - Mathf.Exp((Swimming ? -11f : -4f) * dt)); return; }

            if (slideTimer > 0f) { slideTimer -= dt; if (slideTimer <= 0f) { slideTimer = 0f; SlideEnded?.Invoke(); } }
            float floor = ground.GroundHeight(X, Z, Y, cfg.stepHeight);
            if (Grounded)
            {
                if (floor >= Y - 0.4f) Y = floor;
                else { Grounded = false; jumping = false; VelocityY = 0f; airTime = 0f; }
            }
            if (!Grounded)
            {
                // Exact integration keeps the jump arc independent of frame rate.
                airTime += dt; Y += VelocityY * dt - 0.5f * cfg.Gravity * dt * dt; VelocityY -= cfg.Gravity * dt;
                if (VelocityY <= 0f && Y <= floor) Land(floor);
            }
            if (bufferTimer > 0f)
            {
                var c = buffered; bufferTimer -= dt;
                if (TryVertical(c)) bufferTimer = 0f;
            }
        }

        private void Land(float floor)
        {
            float impact = -VelocityY; Y = floor; VelocityY = 0f; Grounded = true; jumping = false; Landed?.Invoke(impact);
            if (slideOnLand) { slideOnLand = false; StartSlide(true); }
        }

        private bool TryVertical(PlayerCommand c)
        {
            if (c == PlayerCommand.Jump)
            {
                if (!Grounded && (airTime > cfg.coyoteTime || VelocityY > 0f || jumping)) return false;
                EndSlide(); slideOnLand = false; Grounded = false; jumping = true; airTime = 0f;
                VelocityY = cfg.JumpVelocity(Boots ? cfg.bootsJumpHeight : cfg.jumpHeight); SinceVertical = 0f; Jumped?.Invoke(); return true;
            }
            if (Grounded) { if (!Sliding) StartSlide(false); else slideTimer = cfg.slideDuration; }
            else { VelocityY = Mathf.Min(VelocityY, -cfg.fastFallSpeed); jumping = false; slideOnLand = true; }
            return true;
        }

        private void StartSlide(bool roll) { SinceVertical = 0f; slideTimer = cfg.slideDuration; SlideStarted?.Invoke(roll); }
        private void EndSlide() { if (slideTimer > 0f) { slideTimer = 0f; SlideEnded?.Invoke(); } }

        private void ChangeLane(int dir)
        {
            int next = Lane + dir; if (next < 0 || next > 2) return;
            previousLane = Lane; Lane = next; fromX = X; laneTimer = 0f; SinceLane = 0f; LaneChanged?.Invoke(dir);
        }
    }
}

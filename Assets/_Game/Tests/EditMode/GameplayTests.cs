using NUnit.Framework;
using UnityEngine;

namespace EndlessRunner.Tests
{
    public sealed class GameplayTests
    {
        private GameplayConfig cfg; private ObstacleField field; private PlayerMotor motor;
        [SetUp] public void SetUp() { cfg = ScriptableObject.CreateInstance<GameplayConfig>(); field = new ObstacleField(); motor = new PlayerMotor(cfg, field); }
        [TearDown] public void TearDown() => Object.DestroyImmediate(cfg);
        private void Run(float seconds, float speed = 10f, float fps = 60f) { int n = Mathf.RoundToInt(seconds * fps); for (int i = 0; i < n; i++) motor.Tick(1f / fps, speed); }

        [Test] public void LanesClampAtBothEdges()
        {
            motor.Command(PlayerCommand.Left); motor.Command(PlayerCommand.Left); Run(0.3f); Assert.AreEqual(0, motor.Lane); Assert.AreEqual(-cfg.laneWidth, motor.X, 1e-3f);
            for (int i = 0; i < 5; i++) motor.Command(PlayerCommand.Right); Run(0.3f); Assert.AreEqual(2, motor.Lane); Assert.AreEqual(cfg.laneWidth, motor.X, 1e-3f);
        }

        [TestCase(30f)] [TestCase(60f)] [TestCase(120f)]
        public void JumpHasConfiguredHeightAndDurationAtAnyFrameRate(float fps)
        {
            float peak = 0f, t = 0f; motor.Command(PlayerCommand.Jump);
            do { motor.Tick(1f / fps, 10f); t += 1f / fps; peak = Mathf.Max(peak, motor.Y); } while (!motor.Grounded && t < 3f);
            Assert.AreEqual(cfg.jumpHeight, peak, 0.03f); Assert.AreEqual(cfg.jumpDuration, t, 1.6f / fps); Assert.AreEqual(0f, motor.Y);
        }

        [Test] public void EarlyReleaseMakesAShorterJump() { float peak = 0f; motor.Command(PlayerCommand.Jump); Run(0.05f); motor.ReleaseJump(); for (int i = 0; i < 60; i++) { motor.Tick(1f / 60f, 10f); peak = Mathf.Max(peak, motor.Y); } Assert.Less(peak, cfg.jumpHeight * 0.75f); }
        [Test] public void JumpIsBufferedJustBeforeLanding() { int jumps = 0; motor.Jumped += () => jumps++; motor.Command(PlayerCommand.Jump); Run(cfg.jumpDuration - 0.08f); motor.Command(PlayerCommand.Jump); Run(0.2f); Assert.AreEqual(2, jumps); }
        [Test] public void BufferExpires() { int jumps = 0; motor.Jumped += () => jumps++; motor.Command(PlayerCommand.Jump); Run(0.1f); motor.Command(PlayerCommand.Jump); Run(1.2f); Assert.AreEqual(1, jumps); }
        [Test] public void SlideShrinksThenRestoresHeight() { motor.Command(PlayerCommand.Slide); Run(0.1f); Assert.AreEqual(cfg.slideHeight, motor.Height); Run(cfg.slideDuration); Assert.AreEqual(cfg.standHeight, motor.Height); }
        [Test] public void SlideInAirFallsFastThenRolls() { bool rolled = false; motor.SlideStarted += r => rolled = r; motor.Command(PlayerCommand.Jump); Run(0.25f); motor.Command(PlayerCommand.Slide); Run(0.12f); Assert.IsTrue(motor.Grounded); Assert.IsTrue(rolled); }

        private HitKind Cross(ObstacleVolume v, PlayerCommand cmd, float at, float speed)
        {
            field.Add(v); bool sent = false;
            while (motor.Z < v.Z + v.Length + 1f)
            {
                if (!sent && motor.Z >= at) { motor.Command(cmd); sent = true; }
                motor.Tick(1f / 60f, speed);
                var k = field.Test(motor.X, motor.Z, motor.Y, motor.Height, cfg.stepHeight, motor.ChangingLane, out _); if (k != HitKind.None) return k;
            }
            return HitKind.None;
        }
        private static ObstacleVolume Low() => new ObstacleVolume { Z = 40f, HalfWidth = 1f, Length = 0.6f, Top = 0.9f };
        private static ObstacleVolume High() => new ObstacleVolume { Z = 40f, HalfWidth = 1f, Length = 0.6f, Bottom = 1f, Top = 2.4f };
        [TestCase(11f)] [TestCase(18f)] [TestCase(26f)] public void JumpClearsLowBarrier(float s) => Assert.AreEqual(HitKind.None, Cross(Low(), PlayerCommand.Jump, 40.3f - s * cfg.jumpDuration * 0.5f, s));
        [TestCase(11f)] [TestCase(18f)] [TestCase(26f)] public void SlideClearsHighBarrier(float s) => Assert.AreEqual(HitKind.None, Cross(High(), PlayerCommand.Slide, 40f - s * 0.25f, s));
        [Test] public void RunningIntoBarriersCrashes() { Assert.AreEqual(HitKind.Front, Cross(Low(), PlayerCommand.None, 0f, 26f)); motor.Reset(); field.Clear(); Assert.AreEqual(HitKind.Front, Cross(High(), PlayerCommand.None, 0f, 26f)); }
        [Test] public void SteeringIntoAVehicleIsASideHit() => Assert.AreEqual(HitKind.Side, Cross(new ObstacleVolume { X = cfg.laneWidth, Z = 20f, HalfWidth = 1.05f, Length = 9f, Top = 2.6f }, PlayerCommand.Right, 23f, 14f));
        [TestCase(11f)] [TestCase(26f)] public void RampLeadsOntoTheRoofAndBackDown(float s)
        {
            field.Add(new ObstacleVolume { Z = 20f, HalfWidth = 1.05f, Length = 5f, Top = 2.6f, IsRamp = true }); field.Add(new ObstacleVolume { Z = 25f, HalfWidth = 1.05f, Length = 9f, Top = 2.6f }); float top = 0f;
            while (motor.Z < 60f) { motor.Tick(1f / 60f, s); top = Mathf.Max(top, motor.Y); Assert.AreEqual(HitKind.None, field.Test(motor.X, motor.Z, motor.Y, motor.Height, cfg.stepHeight, false, out _), "z=" + motor.Z); }
            Assert.AreEqual(2.6f, top, 0.05f); Assert.AreEqual(0f, motor.Y);
        }

        [Test] public void EveryGeneratedRowIsReachable()
        {
            for (int seed = 0; seed < 300; seed++)
            {
                var g = new PatternGenerator(cfg, seed); int mask = 2; float end = 0f, speed = cfg.startSpeed;
                for (int i = 0; i < 300; i++)
                {
                    float d = i / 299f, next = Mathf.Lerp(cfg.startSpeed, cfg.maxSpeed, d); var row = g.Next(next, d);
                    Assert.Greater(row.Z, end); Assert.IsTrue(PatternGenerator.Passable(row[row.SafeLane]), "seed " + seed + " row " + i);
                    mask = PatternGenerator.Reachable(mask, i == 0 ? 3f : (row.Z - end) / next, row, cfg);
                    Assert.AreNotEqual(0, mask & (1 << row.SafeLane), "Safe lane unreachable, seed " + seed + " row " + i); end = row.Z + row.Length; speed = next;
                }
            }
        }
        [Test] public void OncomingLanesStayClear()
        {
            for (int seed = 0; seed < 100; seed++)
            {
                var g = new PatternGenerator(cfg, seed); var until = new float[3];
                for (int i = 0; i < 300; i++) { var r = g.Next(20f, 1f); for (int l = 0; l < 3; l++) { if (r.Z < until[l]) Assert.AreEqual(CellType.Empty, r[l]); if (r[l] == CellType.MovingVehicle) until[l] = r.Z + PatternGenerator.VehicleLength + cfg.movingVehicleRange * cfg.movingVehicleRatio; } }
            }
        }
        [Test] public void SpeedRisesAndStaysBounded() { var s = new SpeedManager(cfg); Assert.AreEqual(cfg.startSpeed, s.Speed, 1e-3f); float last = 0f; for (int i = 0; i < 6000; i++) { s.Tick(0.1f); Assert.GreaterOrEqual(s.Speed, last); last = s.Speed; } Assert.LessOrEqual(last, cfg.maxSpeed); Assert.Greater(last, cfg.maxSpeed * 0.95f); }
        [Test] public void SwipesAreClassified()
        {
            Assert.AreEqual(PlayerCommand.None, InputReader.Classify(new Vector2(20, 5), 50)); Assert.AreEqual(PlayerCommand.Left, InputReader.Classify(new Vector2(-80, 30), 50)); Assert.AreEqual(PlayerCommand.Right, InputReader.Classify(new Vector2(80, 30), 50));
            Assert.AreEqual(PlayerCommand.Jump, InputReader.Classify(new Vector2(10, 80), 50)); Assert.AreEqual(PlayerCommand.Slide, InputReader.Classify(new Vector2(10, -80), 50));
        }
        [Test] public void InvulnerabilityNeverEndsInsideAnObstacle()
        {
            var c = new CollisionHandler(field, motor, cfg); int crashes = 0; c.Crashed += () => crashes++; field.Add(new ObstacleVolume { Z = 5f, Length = 9f, HalfWidth = 1f, Top = 2.6f });
            while (motor.Z < 9f) { motor.Tick(1f / 60f, 10f); c.Tick(true, false); } while (motor.Z < 20f) { motor.Tick(1f / 60f, 10f); c.Tick(false, false); } Assert.AreEqual(0, crashes);
        }
    }
}

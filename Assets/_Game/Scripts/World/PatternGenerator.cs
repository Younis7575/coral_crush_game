using System;
using UnityEngine;

namespace EndlessRunner
{
    /// <summary>One row of obstacles across the three lanes.</summary>
    public struct ObstacleRow
    {
        /// <summary>Near edge of the row and its longest obstacle.</summary>
        public float Z, Length;
        public CellType Left, Middle, Right;
        /// <summary>Lane (0 to 2) that is guaranteed to be passable and carries the coins.</summary>
        public int SafeLane;
        public CellType this[int lane]
        {
            get => lane == 0 ? Left : lane == 1 ? Middle : Right;
            set { if (lane == 0) Left = value; else if (lane == 1) Middle = value; else Right = value; }
        }
    }

    /// <summary>
    /// Builds rows that always leave a route. Gaps are measured in seconds of running, so they
    /// scale with speed and always cover a jump or slide, recovery and a two lane move.
    /// </summary>
    public sealed class PatternGenerator
    {
        public const float BarrierLength = 0.6f, BlockLength = 1.6f, VehicleLength = 9f, CarLength = 4.2f, RampLength = 5f, VehicleTop = 2.6f;
        private readonly GameplayConfig cfg;
        private System.Random rng;
        private int safeLane = 1;
        private float nextZ;
        // Hand-made sequences: three lanes and the lane that is always open. J jump, S slide, B block, V long, R ramp, dot free.
        private static readonly string[][] Patterns =
        {
            new[] { "B.B1", ".BB0", "B.B1", "BB.2" }, new[] { "VJV1", "VSV1", "VJV1" }, new[] { "JJJ1", "SSS1", "JJJ1" }, new[] { ".BJ0", "JB.2", ".BJ0" },
            new[] { "RVV0", "JBB0" }, new[] { "VRV1", "VRV1" }, new[] { "BSB1", "SBB0", "BSB1", "BBS2" }, new[] { "V.V1", "BJB1", "V.V1" }, new[] { "J.J1", ".J.0", "J.J1", ".J.2" },
            new[] { "BB.2", "B.B1", ".BB0", "JSJ1" }, new[] { "SJS1", "JSJ1", "SJS1" }, new[] { "VV.2", "BBS2", "BRB1" }, new[] { ".VV0", "SBB0", "BRB1" }, new[] { "BJB1", "JBB0", "BJB1", "BBJ2", "SSS2" },
        };
        private static readonly string[] Lessons = { ".B.0", "B.B1", "JJJ1", "SSS1", "JJJ1" };
        private string[] pattern; private int step; private bool mirror;
        /// <summary>Lesson rows that are still to come.</summary>
        public int LessonsLeft { get; private set; }
        /// <summary>Begins the track with the tutorial rows.</summary>
        public void Teach() { LessonsLeft = Lessons.Length; nextZ = 34f; }
        /// <summary>Keeps the track free up to a distance.</summary>
        public void SkipTo(float z) { nextZ = Mathf.Max(nextZ, z); pattern = null; }
        private static CellType Cell(char c) => c switch { 'J' => CellType.JumpBarrier, 'S' => CellType.SlideBarrier, 'B' => CellType.Block, 'V' => CellType.Vehicle, 'R' => CellType.RampVehicle, _ => CellType.Empty };
        private ObstacleRow Read(string s, bool flip, float speed, float gap)
        {
            var row = new ObstacleRow { Z = nextZ }; for (int i = 0; i < 3; i++) row[flip ? 2 - i : i] = Cell(s[i]); int safe = s[3] - '0'; row.SafeLane = safeLane = flip ? 2 - safe : safe; Advance(ref row, speed, gap); return row;
        }
        private void Advance(ref ObstacleRow row, float speed, float gap)
        {
            for (int i = 0; i < 3; i++) row.Length = Mathf.Max(row.Length, LengthOf(row[i])); nextZ = row.Z + row.Length + gap + (HasRamp(row) ? speed * Mathf.Sqrt(2f * VehicleTop / cfg.Gravity) : 0f);
        }
        private readonly float[] reservedUntil = new float[3];

        public PatternGenerator(GameplayConfig config, int seed) { cfg = config; Reset(seed); }

        /// <summary>Restarts generation with a new seed.</summary>
        public void Reset(int seed)
        {
            rng = new System.Random(seed); safeLane = 1; nextZ = cfg.firstRowDistance; pattern = null; LessonsLeft = 0; Array.Clear(reservedUntil, 0, 3);
        }

        /// <summary>Near edge of the next row.</summary>
        public float NextZ => nextZ;

        /// <summary>Shortest gap, in seconds, in which any required move can be completed.</summary>
        public static float MinimumGapSeconds(GameplayConfig c) => Mathf.Max(c.jumpDuration, c.slideDuration) + 2f * c.laneChangeTime + 0.05f;

        /// <summary>Clear distance that follows a row at a given speed and difficulty.</summary>
        public float Gap(float speed, float difficulty) =>
            speed * Mathf.Max(MinimumGapSeconds(cfg), Mathf.Lerp(cfg.easyGapSeconds, cfg.hardGapSeconds, difficulty));

        /// <summary>Creates the next row.</summary>
        public ObstacleRow Next(float speed, float difficulty)
        {
            if (LessonsLeft > 0) return Read(Lessons[Lessons.Length - LessonsLeft--], false, speed, speed * 2.5f);
            if (pattern == null && nextZ > cfg.firstRowDistance * 3f && nextZ >= Mathf.Max(reservedUntil[0], Mathf.Max(reservedUntil[1], reservedUntil[2])) && rng.NextDouble() < 0.4) { pattern = Patterns[rng.Next(Patterns.Length)]; step = 0; mirror = rng.Next(2) == 0; }
            if (pattern != null) { string s = pattern[step++]; if (step >= pattern.Length) pattern = null; return Read(s, mirror, speed, Gap(speed, difficulty)); }
            var row = new ObstacleRow { Z = nextZ };
            int target = Mathf.Clamp(safeLane + rng.Next(-1, 2), 0, 2);
            float moving = Mathf.Lerp(0.05f, 0.3f, difficulty), fill = Mathf.Lerp(0.45f, 0.88f, difficulty);
            for (int lane = 0; lane < 3; lane++)
            {
                if (row.Z < reservedUntil[lane]) { row[lane] = CellType.Empty; continue; }
                double r = rng.NextDouble();
                if (lane == target)
                    row[lane] = r < 0.32 ? CellType.Empty : r < 0.58 ? CellType.JumpBarrier : r < 0.82 ? CellType.SlideBarrier : CellType.RampVehicle;
                else if (r > fill) row[lane] = CellType.Empty;
                else if (rng.NextDouble() < moving) { row[lane] = CellType.MovingVehicle; reservedUntil[lane] = row.Z + VehicleLength + cfg.movingVehicleRange * cfg.movingVehicleRatio; }
                else
                {
                    int k = rng.Next(5);
                    row[lane] = k == 0 ? CellType.JumpBarrier : k == 1 ? CellType.SlideBarrier : k == 2 ? CellType.Block : CellType.Vehicle;
                }
            }
            if (row.Left == CellType.Empty && row.Middle == CellType.Empty && row.Right == CellType.Empty && row.Z >= reservedUntil[target]) row[target] = CellType.JumpBarrier;
            row.SafeLane = safeLane = target;
            Advance(ref row, speed, Gap(speed, difficulty)); return row;
        }

        public static bool HasRamp(in ObstacleRow r) => r.Left == CellType.RampVehicle || r.Middle == CellType.RampVehicle || r.Right == CellType.RampVehicle;

        /// <summary>Whether a runner in this lane can get past the cell.</summary>
        public static bool Passable(CellType c) => c == CellType.Empty || c == CellType.JumpBarrier || c == CellType.SlideBarrier || c == CellType.RampVehicle;

        /// <summary>Length a cell occupies along the track.</summary>
        public static float LengthOf(CellType c)
        {
            switch (c)
            {
                case CellType.JumpBarrier: case CellType.SlideBarrier: return BarrierLength;
                case CellType.Block: return BlockLength;
                case CellType.Vehicle: case CellType.MovingVehicle: return VehicleLength;
                case CellType.RampVehicle: return RampLength + VehicleLength;
                default: return 0f;
            }
        }

        /// <summary>Lanes (bit mask) still reachable after <paramref name="row"/>. Zero means unfair.</summary>
        public static int Reachable(int mask, float clearSeconds, in ObstacleRow row, GameplayConfig c)
        {
            float spare = clearSeconds - Mathf.Max(c.jumpDuration, c.slideDuration);
            int steps = spare < 0f ? 0 : Mathf.FloorToInt(spare / c.laneChangeTime), result = 0;
            for (int lane = 0; lane < 3; lane++)
            {
                if (!Passable(row[lane])) continue;
                for (int from = 0; from < 3; from++) if ((mask & (1 << from)) != 0 && Mathf.Abs(from - lane) <= steps) result |= 1 << lane;
            }
            return result;
        }
    }
}

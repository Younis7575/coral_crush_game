using System;
using System.Collections.Generic;
using UnityEngine;

namespace EndlessRunner
{
    /// <summary>Streams environment segments, obstacles, coins and pickups from the pool.</summary>
    public sealed class TrackSpawner : MonoBehaviour
    {
        [SerializeField] private ObjectPool pool;
        [SerializeField] private GameObject coinPrefab, gemPrefab;
        [SerializeField] private GameObject[] pickupPrefabs;
        [Tooltip("Relative chance of each pickup prefab.")]
        [SerializeField] private int[] pickupWeights;
        private struct Segment { public GameObject Go; public float EndZ; }
        private readonly Queue<Segment> segments = new Queue<Segment>(16);
        private readonly List<Obstacle> obstacles = new List<Obstacle>(64);
        private readonly List<PowerUpPickup> pickups = new List<PowerUpPickup>(8);
        private GameCatalog catalog; private GameplayConfig cfg; private PatternGenerator generator; private System.Random rng;
        private float nextSegmentZ, nextPickupZ, nextGemZ, lastRowEnd, skyFrom, skyTo; private int lastVariant = -1; private int[] route = { 0 };

        public ObstacleField Field { get; } = new ObstacleField();
        public CoinField Coins { get; private set; }
        public int ActiveObstacles => obstacles.Count;
        public event Action<PowerUpPickup> PickupCollected;

        public void Initialize(GameCatalog c)
        {
            catalog = c; cfg = c.gameplay; generator = new PatternGenerator(cfg, 1); rng = new System.Random(1); Coins = new CoinField(pool, coinPrefab, gemPrefab);
            pool.Prewarm(coinPrefab, 160); pool.Prewarm(gemPrefab, 6);
            foreach (var p in pickupPrefabs) pool.Prewarm(p, 2);
            foreach (var t in c.themes) { foreach (var s in t.obstacles) foreach (var p in s.prefabs) pool.Prewarm(p, 7); foreach (var p in t.segments) pool.Prewarm(p, 4); }
        }

        /// <summary>Theme index at a track distance.</summary>
        public int ThemeAt(float z) => route[Mathf.FloorToInt(Mathf.Max(0f, z) / cfg.themeLength) % route.Length];
        /// <summary>Order in which a run visits the worlds. Takes effect with the next <see cref="ResetTrack"/>.</summary>
        public void SetRoute(int[] themes) { if (themes != null && themes.Length > 0) route = themes; }

        /// <summary>Clears the track and lays out a new one.</summary>
        public void ResetTrack(int seed)
        {
            while (segments.Count > 0) pool.Despawn(segments.Dequeue().Go);
            for (int i = 0; i < obstacles.Count; i++) pool.Despawn(obstacles[i].gameObject);
            for (int i = 0; i < pickups.Count; i++) pool.Despawn(pickups[i].gameObject);
            obstacles.Clear(); pickups.Clear(); Coins.Clear(); Field.Clear();
            generator.Reset(seed); rng = new System.Random(seed ^ 0x5bd1e995);
            nextSegmentZ = -4f * cfg.segmentLength; nextPickupZ = cfg.powerUpInterval * 0.6f; nextGemZ = catalog.economy.gemInterval * (0.3f + 0.7f * (float)rng.NextDouble()); lastRowEnd = 14f; skyFrom = skyTo = 0f; lastVariant = -1;
            Stream(0f, cfg.startSpeed, 0f);
        }

        /// <summary>Lays a coin trail in the sky for a jetpack flight.</summary>
        public void AddSkyTrail(float from, float to) { skyFrom = Mathf.Max(from, skyTo); skyTo = to; }

        public void Tick(PlayerMotor m, float magnetRange, float speed, float difficulty, float dt)
        {
            Stream(m.Z, speed, difficulty);
            float behind = m.Z - cfg.despawnBehind;
            while (segments.Count > 0 && m.Z > 1f && segments.Peek().EndZ < behind) pool.Despawn(segments.Dequeue().Go);
            for (int i = obstacles.Count - 1; i >= 0; i--)
            {
                var o = obstacles[i]; o.TickMovement(m.Z, dt);
                if (o.EndZ < behind) { obstacles.RemoveAt(i); pool.Despawn(o.gameObject); }
            }
            var pos = new Vector3(m.X, m.Y, m.Z);
            for (int i = pickups.Count - 1; i >= 0; i--)
            {
                var p = pickups[i]; var d = p.transform.position - pos; p.Animate(Time.time);
                bool hit = Mathf.Abs(d.z) < 0.9f && Mathf.Abs(d.x) < 1f && d.y > -0.6f && d.y < m.Height + 0.7f;
                if (!hit && d.z > -cfg.despawnBehind) continue;
                pickups.RemoveAt(i); pool.Despawn(p.gameObject); if (hit) PickupCollected?.Invoke(p);
            }
            Coins.Tick(pos, m.Height, magnetRange, behind, dt);
        }

        private void Stream(float playerZ, float speed, float difficulty)
        {
            float limit = playerZ + cfg.spawnAhead;
            while (nextSegmentZ < limit) SpawnSegment();
            while (generator.NextZ < limit) SpawnRow(generator.Next(speed, difficulty), speed);
            for (; skyFrom < skyTo && skyFrom < limit; skyFrom += cfg.coinSpacing * 1.3f)
                Coins.Spawn(Mathf.Clamp(Mathf.Sin(skyFrom * 0.055f) * 1.7f, -1f, 1f) * cfg.laneWidth, cfg.jetpackHeight + 0.9f, skyFrom);
        }

        private void SpawnSegment()
        {
            var set = catalog.themes[ThemeAt(nextSegmentZ + 1f)].segments;
            if (set != null && set.Length > 0)
            {
                int v = rng.Next(set.Length); if (v == lastVariant && set.Length > 1) v = (v + 1) % set.Length;
                lastVariant = v; segments.Enqueue(new Segment { Go = pool.Spawn(set[v], new Vector3(0f, 0f, nextSegmentZ), Quaternion.identity), EndZ = nextSegmentZ + cfg.segmentLength });
            }
            nextSegmentZ += cfg.segmentLength;
        }

        private void SpawnRow(in ObstacleRow row, float speed)
        {
            for (int lane = 0; lane < 3; lane++)
            {
                var type = row[lane]; if (type == CellType.Empty) continue;
                var prefab = Choose(type, row.Z); if (prefab == null) continue;
                float x = (lane - 1) * cfg.laneWidth; bool moving = type == CellType.MovingVehicle;
                var o = pool.Spawn(prefab, new Vector3(x, 0f, row.Z + (moving ? cfg.movingVehicleRange * cfg.movingVehicleRatio : 0f)), Quaternion.identity).GetComponent<Obstacle>();
                o.Place(Field, x, row.Z, moving ? cfg.movingVehicleRatio : 0f, cfg.movingVehicleRange); obstacles.Add(o);
            }
            SpawnCoins(row, speed); lastRowEnd = row.Z + row.Length;
        }

        private GameObject Choose(CellType type, float z)
        {
            var sets = catalog.themes[ThemeAt(z)].obstacles;
            for (int i = 0; i < sets.Length; i++) if (sets[i].type == type && sets[i].prefabs.Length > 0) return sets[i].prefabs[rng.Next(sets[i].prefabs.Length)];
            return null;
        }
        private GameObject ChoosePickup()
        {
            int sum = 0; for (int i = 0; i < pickupPrefabs.Length; i++) sum += pickupWeights[i]; int r = rng.Next(sum);
            for (int i = 0; i < pickupPrefabs.Length; i++) if ((r -= pickupWeights[i]) < 0) return pickupPrefabs[i]; return pickupPrefabs[0];
        }

        private void SpawnCoins(in ObstacleRow row, float speed)
        {
            float x = (row.SafeLane - 1) * cfg.laneWidth; var cell = row[row.SafeLane];
            float arc = speed * cfg.jumpDuration, lead = cell == CellType.JumpBarrier ? arc * 0.5f + 0.5f : 1.5f;
            float from = lastRowEnd + speed * cfg.laneChangeTime * 2f + 2f, to = row.Z - lead;
            bool pickup = row.Z > nextPickupZ && to > from;
            if (pickup)
            {
                nextPickupZ = row.Z + cfg.powerUpInterval * (0.8f + 0.4f * (float)rng.NextDouble());
                var go = pool.Spawn(ChoosePickup(), new Vector3(x, 1f, (from + to) * 0.5f), Quaternion.identity); pickups.Add(go.GetComponent<PowerUpPickup>());
            }
            else if (row.Z > nextGemZ && to > from) { nextGemZ = row.Z + catalog.economy.gemInterval * (0.6f + 0.8f * (float)rng.NextDouble()); Coins.Spawn(x, 1f, (from + to) * 0.5f, true); }
            else if (rng.NextDouble() < 0.78) { int n = 0; for (float z = to; z > from && n < 9; z -= cfg.coinSpacing, n++) Coins.Spawn(x, 0.85f, z); }
            if (cell == CellType.JumpBarrier)
                for (int i = 0; i < 5; i++) { float t = (i - 2) / 2f * 0.8f; Coins.Spawn(x, 0.85f + cfg.jumpHeight * (1f - t * t), row.Z + 0.3f + t * arc * 0.5f); }
            else if (cell == CellType.RampVehicle)
                for (float z = 1.5f; z < PatternGenerator.RampLength + PatternGenerator.VehicleLength; z += cfg.coinSpacing)
                    Coins.Spawn(x, 0.85f + PatternGenerator.VehicleTop * Mathf.Clamp01(z / PatternGenerator.RampLength), row.Z + z);
            else if (cell == CellType.SlideBarrier) for (int i = -1; i <= 1; i++) Coins.Spawn(x, 0.5f, row.Z + 0.3f + i * cfg.coinSpacing);
        }
    }
}

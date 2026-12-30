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
        [Tooltip("One prefab for each SpecialKind, in order.")]
        [SerializeField] private TrackSpecial[] specialPrefabs;
        /// <summary>A stretch with its own rules.</summary>
        public struct Section { public SectionKind Kind; public float From, To; public int Rings; }
        private struct Placed { public TrackSpecial S; public Vector3 Pos; public bool Done; }
        private readonly List<Section> sections = new List<Section>(4); private readonly List<Placed> specials = new List<Placed>(48); private float nextSection, nextPearl, nextTrait; private int sectionCount; private bool noHunts;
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
        /// <summary>Raised with the thing that was touched.</summary>
        public event Action<SpecialKind, Vector3> SpecialTouched;
        /// <summary>Raised when a ring was missed.</summary>
        public event Action RingMissed;
        public event Action<Vector3> PillarFell;
        /// <summary>Raised for each obstacle that a crystal chord breaks.</summary>
        public event Action<Vector3> Shattered;
        /// <summary>Metres between pearls; smaller for treasure hunters.</summary>
        public float PearlInterval { get; set; } = 380f;
        /// <summary>Length of the next ocean currents in seconds.</summary>
        public float CurrentSeconds { get; set; } = 9f;
        public int LessonsLeft => generator.LessonsLeft;
        /// <summary>The section at a distance. Kind is None on normal track.</summary>
        public Section SectionAt(float z) { for (int i = 0; i < sections.Count; i++) if (z >= sections[i].From && z < sections[i].To) return sections[i]; return default; }
        /// <summary>Position of the next ring that has not been reached.</summary>
        public bool NextRing(float z, out Vector3 at) { at = default; bool any = false; for (int i = 0; i < specials.Count; i++) if (!specials[i].Done && specials[i].S.Kind == SpecialKind.Ring && specials[i].Pos.z > z && (!any || specials[i].Pos.z < at.z)) { at = specials[i].Pos; any = true; } return any; }
        /// <summary>The next section that has not ended.</summary>
        public Section Upcoming(float z) { for (int i = 0; i < sections.Count; i++) if (z < sections[i].To) return sections[i]; return default; }

        public void Initialize(GameCatalog c)
        {
            catalog = c; cfg = c.gameplay; generator = new PatternGenerator(cfg, 1); rng = new System.Random(1); Coins = new CoinField(pool, coinPrefab, gemPrefab);
            pool.Prewarm(coinPrefab, 160); pool.Prewarm(gemPrefab, 6);
            foreach (var s in specialPrefabs) if (s != null) pool.Prewarm(s.gameObject, s.Kind == SpecialKind.Ring ? 24 : 4);
            foreach (var p in pickupPrefabs) pool.Prewarm(p, 2);
            foreach (var t in c.themes) { foreach (var s in t.obstacles) foreach (var p in s.prefabs) pool.Prewarm(p, 7); foreach (var p in t.segments) pool.Prewarm(p, 4); }
        }

        /// <summary>Theme index at a track distance.</summary>
        public int ThemeAt(float z) => route[Mathf.FloorToInt(Mathf.Max(0f, z) / cfg.themeLength) % route.Length];
        /// <summary>Order in which a run visits the worlds. Takes effect with the next <see cref="ResetTrack"/>.</summary>
        public void SetRoute(int[] themes) { if (themes != null && themes.Length > 0) route = themes; }

        /// <summary>Clears the track and lays out a new one.</summary>
        public void ResetTrack(int seed, bool tutorial = false, bool plain = false)
        {
            while (segments.Count > 0) pool.Despawn(segments.Dequeue().Go);
            for (int i = 0; i < obstacles.Count; i++) pool.Despawn(obstacles[i].gameObject);
            for (int i = 0; i < pickups.Count; i++) pool.Despawn(pickups[i].gameObject);
            for (int i = 0; i < specials.Count; i++) pool.Despawn(specials[i].S.gameObject); specials.Clear(); sections.Clear(); sectionCount = 0; noHunts = tutorial; nextSection = plain ? float.MaxValue : tutorial ? 0f : cfg.firstSectionDistance; nextPearl = PearlInterval * 0.5f; nextTrait = 90f;
            obstacles.Clear(); pickups.Clear(); Coins.Clear(); Field.Clear();
            generator.Reset(seed); if (tutorial) generator.Teach(); rng = new System.Random(seed ^ 0x5bd1e995);
            nextSegmentZ = -4f * cfg.segmentLength; nextPickupZ = cfg.powerUpInterval * 0.6f; nextGemZ = catalog.economy.gemInterval * (0.3f + 0.7f * (float)rng.NextDouble()); lastRowEnd = 14f; skyFrom = skyTo = 0f; lastVariant = -1;
            Stream(0f, cfg.startSpeed, 0f);
        }

        /// <summary>Lays a coin trail in the sky for a jetpack flight.</summary>
        public void AddSkyTrail(float from, float to) { var next = Upcoming(from); if (next.Kind != SectionKind.None) to = Mathf.Min(to, next.From - 6f); if (to <= from) return; skyFrom = Mathf.Max(from, skyTo); skyTo = to; }

        public void Tick(PlayerMotor m, float magnetRange, float speed, float difficulty, float dt)
        {
            Stream(m.Z, speed, difficulty);
            float behind = m.Z - cfg.despawnBehind;
            while (segments.Count > 0 && m.Z > 1f && segments.Peek().EndZ < behind) pool.Despawn(segments.Dequeue().Go);
            for (int i = obstacles.Count - 1; i >= 0; i--)
            {
                var o = obstacles[i]; o.TickMovement(m.Z, dt); if (o.TickFall(m.Z, speed)) PillarFell?.Invoke(o.transform.position);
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
            for (int i = specials.Count - 1; i >= 0; i--)
            {
                var s = specials[i]; float dz = s.Pos.z - m.Z; if (dz < 90f) s.S.Animate(Time.time);
                if (!s.Done && dz < 0.8f)
                {
                    bool ring = s.S.Kind == SpecialKind.Ring, hit = (!ring || dz <= 0f) && dz > -1.4f && s.S.Touches(s.Pos - pos, m);
                    if (hit) { s.Done = true; specials[i] = s; SpecialTouched?.Invoke(s.S.Kind, s.Pos); if (i >= specials.Count) break; if (s.S.Kind != SpecialKind.Bounce) { specials.RemoveAt(i); pool.Despawn(s.S.gameObject); continue; } }
                    else if (ring && dz <= 0f) { s.Done = true; specials[i] = s; RingMissed?.Invoke(); }
                }
                if (dz < -cfg.despawnBehind) { specials.RemoveAt(i); pool.Despawn(s.S.gameObject); }
            }
            while (sections.Count > 0 && sections[0].To < behind) sections.RemoveAt(0);
            Coins.Tick(pos, m.Height, magnetRange, behind, dt);
        }

        private void Stream(float playerZ, float speed, float difficulty)
        {
            float limit = playerZ + cfg.spawnAhead;
            while (nextSegmentZ < limit) SpawnSegment();
            while (generator.NextZ < limit) if (generator.LessonsLeft == 0 && generator.NextZ >= nextSection) SpawnSection(speed, difficulty); else SpawnRow(generator.Next(speed, difficulty), speed);
            for (; skyFrom < skyTo && skyFrom < limit; skyFrom += cfg.coinSpacing * 1.3f)
                Coins.Spawn(Mathf.Clamp(Mathf.Sin(skyFrom * 0.055f) * 1.7f, -1f, 1f) * cfg.laneWidth, cfg.jetpackHeight + 0.9f, skyFrom);
        }

        /// <summary>Lays out an ocean current or keeps the track free for the shark. They take turns.</summary>
        private void SpawnSection(float speed, float difficulty)
        {
            speed = Mathf.Min(speed, cfg.maxSpeed); bool current = noHunts || sectionCount % 2 == 0; sectionCount++; noHunts = false;
            var s = new Section { Kind = current ? SectionKind.Current : SectionKind.Hunt, From = generator.NextZ + speed * 0.4f }; s.To = s.From + (current ? speed * cfg.currentSpeed * CurrentSeconds : speed * cfg.huntSeconds);
            if (current) s.Rings = LayCurrent(s, speed * cfg.currentSpeed * Mathf.Lerp(0.68f, 0.56f, difficulty), difficulty); else LayHunt(s, speed);
            sections.Add(s); lastRowEnd = s.To; generator.SkipTo(s.To + speed * 1.7f); nextSection = s.To + cfg.sectionInterval;
        }
        private int LayCurrent(in Section s, float step, float difficulty)
        {
            int lane = 1, depth = 1, n = 0; var last = Vector3.zero;
            for (float z = s.From + step * 1.5f; z < s.To - step * 0.8f; z += step, n++)
            {
                if (n > 0) { bool side = rng.Next(2) == 0, both = rng.NextDouble() < difficulty * 0.6; if (side || both) lane = Turn(lane); if (!side || both) depth = Turn(depth); }
                var p = new Vector3((lane - 1) * cfg.laneWidth, cfg.swimLowest + cfg.swimStep * depth + 0.8f, z); Special(SpecialKind.Ring, p);
                if (n > 0) for (int i = 1; i < 4; i++) { float t = i / 4f; var c = Vector3.Lerp(last, p, t); Coins.Spawn(Mathf.Lerp(last.x, p.x, Mathf.SmoothStep(0f, 1f, t)), c.y, c.z); } last = p;
            }
            Special(SpecialKind.Pearl, new Vector3(last.x, last.y, last.z + step * 0.5f)); return n;
        }
        private int Turn(int v) => v == 0 || v == 2 ? 1 : rng.Next(2) * 2;
        private void LayHunt(in Section s, float speed)
        {
            // Coins tempt the runner to stay in a lane.
            for (float z = s.From + speed; z < s.To - speed; z += speed * 1.1f) { float x = (rng.Next(3) - 1) * cfg.laneWidth; for (int i = 0; i < 6; i++) Coins.Spawn(x, 0.85f, z + i * cfg.coinSpacing); }
        }
        private void Special(SpecialKind kind, Vector3 at) { if ((int)kind >= specialPrefabs.Length || specialPrefabs[(int)kind] == null) return; specials.Add(new Placed { S = pool.Spawn(specialPrefabs[(int)kind].gameObject, at, Quaternion.identity).GetComponent<TrackSpecial>(), Pos = at }); }

        /// <summary>Breaks every obstacle in a stretch and leaves coins in its place. Returns how many there were.</summary>
        public int Shatter(float from, float to)
        {
            int n = 0; for (int i = obstacles.Count - 1; i >= 0; i--)
            {
                var o = obstacles[i]; var p = o.transform.position; if (p.z < from || p.z > to) continue; obstacles.RemoveAt(i); pool.Despawn(o.gameObject); n++; Shattered?.Invoke(new Vector3(p.x, 1f, p.z)); for (int c = 0; c < 3; c++) Coins.Spawn(p.x, 0.85f, p.z + c * cfg.coinSpacing);
            }
            return n;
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
            var trait = catalog.themes[ThemeAt(row.Z)].trait;
            for (int lane = 0; lane < 3; lane++)
            {
                var type = row[lane]; if (type == CellType.Empty) continue;
                var prefab = Choose(type, row.Z); if (prefab == null) continue;
                float x = (lane - 1) * cfg.laneWidth; bool moving = type == CellType.MovingVehicle;
                var o = pool.Spawn(prefab, new Vector3(x, 0f, row.Z + (moving ? cfg.movingVehicleRange * cfg.movingVehicleRatio : 0f)), Quaternion.identity).GetComponent<Obstacle>();
                o.Place(Field, x, row.Z, moving ? cfg.movingVehicleRatio : 0f, cfg.movingVehicleRange, type == CellType.Block && trait == WorldTrait.Falling && generator.LessonsLeft == 0 ? 11f : 0f); obstacles.Add(o);
            }
            Extras(row, speed, trait); SpawnCoins(row, speed); lastRowEnd = row.Z + row.Length;
        }

        /// <summary>Adds the pearl and the special object of the world between two rows.</summary>
        private void Extras(in ObstacleRow row, float speed, WorldTrait trait)
        {
            float clear = row.Z - lastRowEnd; if (generator.LessonsLeft > 0 || clear < speed * 0.8f || lastRowEnd < 20f) return; float x = (row.SafeLane - 1) * cfg.laneWidth, mid = (lastRowEnd + row.Z) * 0.5f;
            if (row.Z > nextPearl)
            {
                int l = row.SafeLane == 1 ? rng.Next(2) * 2 : 1; if (row[l] != CellType.MovingVehicle) { nextPearl = row.Z + PearlInterval * (0.75f + 0.5f * (float)rng.NextDouble()); Special(SpecialKind.Pearl, new Vector3((l - 1) * cfg.laneWidth, 1f, mid)); }
            }
            if (row.Z < nextTrait || trait == WorldTrait.None || trait == WorldTrait.Falling) return; float wait = 1f;
            if (trait == WorldTrait.Bubbles)
            {
                var cell = row[row.SafeLane]; if (cell != CellType.Empty && cell != CellType.JumpBarrier) return;
                // The bubble is half a flight before the row, so the runner is at the top above it.
                float half = Mathf.Sqrt(2f * cfg.bounceHeight / cfg.Gravity), z = row.Z + row.Length * 0.5f - speed * half; if (z < lastRowEnd + 1.5f) return; Special(SpecialKind.Bounce, new Vector3(x, 0f, z)); wait = 120f;
                for (int i = -4; i <= 4; i++) { float t = i / 4f * 0.8f; Coins.Spawn(x, 0.85f + cfg.bounceHeight * (1f - t * t), row.Z + row.Length * 0.5f + t * half * speed); }
            }
            else if (trait == WorldTrait.Crystals) { Special(SpecialKind.Crystal, new Vector3(x, 1f, mid)); wait = 75f; }
            else { Special(SpecialKind.Lantern, new Vector3(x, 1.1f, mid)); wait = 130f; }
            nextTrait = row.Z + wait * (0.8f + 0.4f * (float)rng.NextDouble());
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

using System;
using UnityEngine;

namespace EndlessRunner
{
    /// <summary>Composition root and state machine. Ticks every system in one explicit order.</summary>
    [DefaultExecutionOrder(-50)]
    public sealed class GameManager : MonoBehaviour
    {
        [SerializeField] private GameCatalog catalog;
        [SerializeField] private InputReader input;
        [SerializeField] private PlayerController player;
        [SerializeField] private CompanionSwimmer companion;
        [SerializeField] private TrackSpawner track;
        [SerializeField] private ChaserController chaser;
        [SerializeField] private CameraRig cameraRig;
        [SerializeField] private ThemeDirector themes;
        [SerializeField] private AmbientLife life;
        [SerializeField] private VfxManager vfx;
        [SerializeField] private AudioManager audioManager;
        [SerializeField] private QualityManager quality;
        private const float CrashDelay = 1.3f, MaxStep = 1f / 20f, HeadStartWindow = 5f;
        private float crashTimer, coinPitchTimer, headStartTimer; private int reported, cleanFrom, coinPitch, themeIndex, bestBefore; private string runId, runStarted; private bool runStarting;
        private CollisionHandler collisions;

        public GameCatalog Catalog => catalog;
        public PlayerStore Store { get; private set; }
        public EconomyService Economy { get; private set; }
        public SpeedManager Speed { get; private set; }
        public ScoreManager Score { get; private set; }
        public MissionManager Missions { get; private set; }
        public PowerUpManager PowerUps { get; private set; }
        public PlayerController Player => player;
        public CameraRig View => cameraRig;
        public TrackSpawner Track => track;
        public AudioManager Audio => audioManager;
        public ThemeConfig World => themes.Current;
        public GameState State { get; private set; } = GameState.Menu;
        public bool NewBest { get; private set; }
        public int RevivesUsed { get; private set; }
        /// <summary>Tokens needed for the next revive. Doubles within a run.</summary>
        public int ReviveCost => 1 << Mathf.Min(RevivesUsed, 6);
        public bool CanRevive => State == GameState.GameOver && Store.Quantity(ItemId.Revive) >= ReviveCost;
        /// <summary>True during the first seconds of a run while a head start can still be used.</summary>
        public bool HeadStartOffered => State == GameState.Running && headStartTimer > 0f && Store.Quantity(ItemId.HeadStart) > 0;
        /// <summary>Experience that this run is worth so far.</summary>
        public int RunXp => catalog.economy.RunXp(Score.Distance, Score.Coins, Score.Gems);
        /// <summary>Overrides the database path. Set before the scene loads; used by tests.</summary>
        public static string SavePathOverride { get; set; }
        /// <summary>Fixes the track seed when not null; used by tests.</summary>
        public static int? SeedOverride { get; set; }

        public event Action<GameState> StateChanged;
        public event Action<ThemeConfig> ThemeChanged { add => themes.Changed += value; remove => themes.Changed -= value; }

        private void Awake()
        {
            Store = new PlayerStore(catalog.economy, SavePathOverride); Economy = new EconomyService(catalog, Store); Speed = new SpeedManager(catalog.gameplay); Score = new ScoreManager(catalog.economy);
            Missions = new MissionManager(catalog, Store); PowerUps = new PowerUpManager(catalog, Economy, Store);
            track.Initialize(catalog); life.Initialize(catalog); player.Initialize(catalog.gameplay, track.Field);
            collisions = new CollisionHandler(track.Field, player.Motor, catalog.gameplay);
            Wire();
        }

        private void Start() { ApplySettings(); RefreshLoadout(); EnterMenu(); }

        private void Wire()
        {
            var m = player.Motor;
            input.Command += OnCommand; input.JumpReleased += m.ReleaseJump; input.Back += OnBack;
            m.Jumped += () => { audioManager.Play(SoundId.Jump); Missions.Report(StatType.Jumps, 1); };
            m.Landed += v => { audioManager.Play(SoundId.Land); vfx.Play(VfxId.Land, player.transform.position); if (v > 18f) cameraRig.Shake(0.25f); };
            m.SlideStarted += r => { audioManager.Play(SoundId.Slide); Missions.Report(StatType.Slides, 1); };
            m.LaneChanged += d => { audioManager.Play(SoundId.LaneChange); Missions.Report(StatType.LaneSwitches, 1); };
            player.FootDown += () => { audioManager.Play(SoundId.Footstep); vfx.Play(VfxId.Step, player.transform.position); };
            track.Coins.Collected += OnCollect; track.PickupCollected += OnPickup;
            collisions.Crashed += Crash; collisions.Stumbled += OnStumble; collisions.ShieldHit += OnShieldHit;
            PowerUps.Activated += OnPowerUp; PowerUps.Expired += OnPowerUpEnd;
            PowerUps.BoardChanged += on => { player.SetOnBoard(on); vfx.SetBoardTrail(on, catalog.Board(Store.Equipped(Slots.Board)).trail); };
            Missions.Completed += _ => Celebrate(); Store.LevelUp += _ => { audioManager.Play(SoundId.LevelUp); vfx.Play(VfxId.Celebrate, player.transform.position + Vector3.up * 2f); };
            Score.ComboReached += _ => audioManager.Play(SoundId.Combo);
            Economy.Purchased += (_, r) => { audioManager.Play(r == PurchaseResult.Success ? SoundId.Purchase : SoundId.Denied); if (r == PurchaseResult.Success) Haptics.Pulse(20, 90); };
            Economy.SelectionChanged += RefreshLoadout;
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, MaxStep);
            switch (State)
            {
                case GameState.Menu: player.TickMenu(dt); cameraRig.TickMenu(player.transform.position, dt); break;
                case GameState.Running: TickRun(dt); break;
                case GameState.Crashed:
                    chaser.Tick(player.Motor, dt); cameraRig.TickRun(player.Motor, 0f, true, dt);
                    if ((crashTimer -= dt) <= 0f) EndRun(); break;
                case GameState.GameOver: chaser.Tick(player.Motor, dt); cameraRig.TickRun(player.Motor, 0f, true, dt); break;
            }
            companion.Tick(player.transform.position, State == GameState.Menu, cameraRig.SheetOpen, dt); themes.Tick(player.Motor.Z, dt); life.Tick(player.Motor.Z, dt);
        }

        private void TickRun(float dt)
        {
            var m = player.Motor;
            Speed.Tick(dt); float speed = Speed.Speed * PowerUps.SpeedFactor; if (headStartTimer > 0f) headStartTimer -= dt;
            player.Tick(dt, speed); PowerUps.Tick(dt); collisions.Tick(PowerUps.Invulnerable, PowerUps.Protected);
            if (State != GameState.Running) return;
            track.Tick(m, PowerUps.IsActive(PowerUpType.CoinMagnet) ? PowerUps.MagnetRange : 0f, speed, Speed.Difficulty, dt);
            Score.Tick(m.Z, dt); int whole = (int)m.Z; if (whole > reported) { Missions.Report(StatType.Distance, whole - reported); Missions.Report(StatType.CleanDistance, whole - cleanFrom); reported = whole; }
            if (coinPitchTimer > 0f && (coinPitchTimer -= dt) <= 0f) coinPitch = 0;
            int theme = track.ThemeAt(m.Z + 30f); if (theme != themeIndex) EnterWorld(theme, false);
            chaser.Tick(m, dt); cameraRig.TickRun(m, PowerUps.IsActive(PowerUpType.Boost) ? 1f : Speed.Difficulty, false, dt); vfx.SetSpeedLines(speed > 19f);
        }

        /// <summary>Begins a new run from the menu or the game over screen.</summary>
        public void StartRun()
        {
            Time.timeScale = 1f; Missions.Roll(); PowerUps.Clear(); OnRunCleared(); Speed.Reset(); Score.Reset(Missions.Multiplier); player.ResetRun();
            RevivesUsed = 0; NewBest = false; reported = cleanFrom = 0; coinPitch = 0; bestBefore = Store.BestScore; runId = Guid.NewGuid().ToString("N"); runStarted = GameDatabase.Now;
            var route = Route(); track.SetRoute(route); track.ResetTrack(SeedOverride ?? Environment.TickCount); runStarting = true; EnterWorld(route[0], true); runStarting = false; life.Restart(0f, false); chaser.ResetChase(catalog.gameplay.stumbleWindow);
            companion.Snap(false); player.Visual?.OnRun(); cameraRig.Snap(player.Motor); cameraRig.BeginBlend(); audioManager.Duck(false); vfx.SetRunning(true);
            Missions.Report(StatType.Runs, 1); SetState(GameState.Running);
            float boost = Economy.Value(UpgradeId.StartBoost, 0f); if (boost > 0f) PowerUps.Activate(PowerUpType.Boost, boost); headStartTimer = HeadStartWindow;
        }

        /// <summary>The selected world first, then the other unlocked worlds in order.</summary>
        private int[] Route()
        {
            int first = catalog.WorldIndex(Store.Equipped(Slots.World)); if (!Economy.IsUnlocked(catalog.themes[first])) first = 0; var r = new System.Collections.Generic.List<int>();
            for (int i = 0; i < catalog.themes.Length; i++) { int w = (first + i) % catalog.themes.Length; if (Economy.IsUnlocked(catalog.themes[w])) r.Add(w); } return r.ToArray();
        }
        private void EnterWorld(int index, bool instant) { themeIndex = index; var w = catalog.themes[index]; themes.MenuLight = State == GameState.Menu && !runStarting; themes.Set(w, instant); life.SetTheme(w); audioManager.PlayMusic(State == GameState.Menu && !instant ? null : w.music); }

        public void Pause() { if (State != GameState.Running) return; Time.timeScale = 0f; audioManager.Duck(true); BankRun(); SetState(GameState.Paused); }
        public void Resume() { if (State != GameState.Paused) return; Time.timeScale = 1f; audioManager.Duck(false); SetState(GameState.Running); }

        /// <summary>Spends tokens and continues from the crash position.</summary>
        public bool Revive()
        {
            if (!CanRevive || !Store.Consume(ItemId.Revive, ReviveCost)) { audioManager.Play(SoundId.Denied); return false; }
            RevivesUsed++; cleanFrom = reported;
            track.Field.IgnoreNear(player.Motor.Z, 5f, 14f); PowerUps.GrantInvulnerability(catalog.gameplay.reviveInvulnerability); Speed.EaseAfterRevive(); chaser.Release(); vfx.SetRunning(true);
            player.Visual?.OnRun(); vfx.Play(VfxId.PowerUp, player.transform.position + Vector3.up); audioManager.Play(SoundId.PowerUp); audioManager.Duck(false); cameraRig.BeginBlend(); SetState(GameState.Running); return true;
        }

        /// <summary>Leaves the run. Coins and gems collected so far are kept.</summary>
        public void ToMenu() { if (State == GameState.Paused) BankRun(); Time.timeScale = 1f; EnterMenu(); }

        /// <summary>Applies settings from the profile to sound, picture and vibration.</summary>
        public void ApplySettings()
        {
            audioManager.Apply(Store.GetFloat("music", 0.7f), Store.GetFloat("sfx", 1f), Store.GetBool("muted", false)); quality.Apply((QualityTier)Mathf.Clamp(Store.GetInt("quality", 1), 0, 2));
            Haptics.Enabled = Store.GetBool("haptics", true); bool calm = Store.GetBool("reduced_motion", false); cameraRig.ReducedMotion = calm; vfx.SetReducedMotion(calm);
        }
        /// <summary>Shows the equipped character, outfit, board and trail.</summary>
        public void RefreshLoadout() { player.SetCharacter(catalog.Character(Store.Equipped(Slots.Character))); player.SetSkin(catalog.Skin(Store.Equipped(Slots.Skin))); player.SetBoardModel(catalog.Board(Store.Equipped(Slots.Board))); vfx.SetTrail(catalog.Trail(Store.Equipped(Slots.Trail))); companion.Show(catalog.Companion(Store.Equipped(Slots.Companion))); }

        /// <summary>Shows an item on the menu runner without equipping it.</summary>
        public void Preview(ShopItem i)
        {
            if (State != GameState.Menu) return; player.PoseOnBoard(i is HoverboardData); vfx.SetRunning(i is TrailData);
            if (i is CharacterData c) { player.SetCharacter(c); player.Visual?.Greet(false); } else if (i is SkinData s) { player.SetSkin(s); player.Visual?.Greet(false); } else if (i is HoverboardData b) player.SetBoardModel(b); else if (i is TrailData t) vfx.SetTrail(t); else if (i is CompanionData p) companion.Show(p);
        }
        /// <summary>Returns to the equipped look.</summary>
        public void EndPreview() { RefreshLoadout(); if (State != GameState.Menu) return; player.PoseOnBoard(false); player.FaceFront(); vfx.SetRunning(false); }

        /// <summary>Shows the selected world behind the menu.</summary>
        public void PreviewWorld()
        {
            if (State != GameState.Menu) return; int w = catalog.WorldIndex(Store.Equipped(Slots.World)); if (!Economy.IsUnlocked(catalog.themes[w])) w = 0;
            track.SetRoute(new[] { w }); track.ResetTrack(7); themeIndex = w; themes.Set(catalog.themes[w], true); life.SetTheme(catalog.themes[w]); life.Restart(0f, true);
        }

        private void EnterMenu()
        {
            PowerUps.Clear(); OnRunCleared(); player.ResetRun(); chaser.gameObject.SetActive(false); State = GameState.Menu; Missions.Roll(); themes.MenuLight = true; PreviewWorld();
            companion.Snap(true); player.Visual?.OnIdle(); cameraRig.BeginBlend(); audioManager.Duck(false); audioManager.PlayMusic(null); SetState(GameState.Menu);
        }

        private void OnRunCleared() { vfx.SetJet(false); vfx.SetBoost(false); vfx.SetSpeedLines(false); vfx.SetRunning(false); vfx.SetBoardTrail(false, Color.white); player.SetShield(false); }
        /// <summary>Lets the interface close a dialog or page first. Returns true when it did.</summary>
        public Func<bool> BackHandler { get; set; }
        private void OnBack() { if (BackHandler != null && BackHandler()) return; if (State == GameState.Running) Pause(); else if (State == GameState.Paused) Resume(); }
        private void OnCommand(PlayerCommand c)
        {
            if (State != GameState.Running) return;
            if (c == PlayerCommand.Hoverboard) UseBoard(); else player.Motor.Command(c);
        }

        /// <summary>Activates the hoverboard, also used by the HUD button.</summary>
        public void UseBoard()
        {
            if (State != GameState.Running) return;
            if (!PowerUps.TryBoard()) { audioManager.Play(SoundId.Denied); return; }
            audioManager.Play(SoundId.BoardOn); vfx.Play(VfxId.BoardOn, player.transform.position); Missions.Report(StatType.BoardsUsed, 1);
        }
        /// <summary>Uses one head start for a long boost.</summary>
        public void UseHeadStart() { if (!HeadStartOffered || !Store.Consume(ItemId.HeadStart)) return; headStartTimer = 0f; PowerUps.Activate(PowerUpType.Boost, PowerUpManager.HeadStartSeconds); }

        private void OnCollect(Vector3 at, bool gem)
        {
            if (gem) { Score.AddGem(); Missions.Report(StatType.Gems, 1); vfx.Play(VfxId.Gem, at); audioManager.Play(SoundId.Gem); Haptics.Pulse(15, 80); return; }
            Score.AddCoin(); Missions.Report(StatType.Coins, 1); Missions.Report(StatType.Combo, Score.Combo); vfx.Play(VfxId.Coin, at);
            coinPitch = Mathf.Min(coinPitch + 1, 12); coinPitchTimer = 0.6f; audioManager.Play(SoundId.Coin, 1f + coinPitch * 0.035f);
        }

        private void OnPickup(PowerUpPickup p) { PowerUps.Activate(p.Type); Missions.Report(StatType.PowerUps, 1); Haptics.Pulse(25, 110); }

        private void OnPowerUp(PowerUpType t)
        {
            audioManager.Play(t == PowerUpType.Shield ? SoundId.Shield : t == PowerUpType.Boost ? SoundId.Boost : SoundId.PowerUp); vfx.Play(VfxId.PowerUp, player.transform.position + Vector3.up);
            if (t == PowerUpType.Jetpack)
            {
                player.Motor.SetFlying(true); float speed = Speed.Speed * PowerUpManager.JetpackSpeed, z = player.Motor.Z;
                track.AddSkyTrail(z + speed * 0.9f, z + speed * (PowerUps.DurationOf(t) - 0.6f));
            }
            RefreshEffects();
        }

        private void OnPowerUpEnd(PowerUpType t)
        {
            if (t == PowerUpType.Jetpack) { player.Motor.SetFlying(false); PowerUps.GrantInvulnerability(2f); }
            if (t == PowerUpType.Boost) PowerUps.GrantInvulnerability(1.2f);
            RefreshEffects();
        }

        private void RefreshEffects()
        {
            bool jet = PowerUps.IsActive(PowerUpType.Jetpack); player.Motor.Boots = PowerUps.IsActive(PowerUpType.HighJumpBoots); Score.SetFactor(PowerUps.ScoreFactor);
            player.SetAttachments(jet, player.Motor.Boots, PowerUps.IsActive(PowerUpType.CoinMagnet)); player.SetShield(PowerUps.IsActive(PowerUpType.Shield)); vfx.SetJet(jet); vfx.SetBoost(PowerUps.IsActive(PowerUpType.Boost));
        }

        private void OnShieldHit()
        {
            if (!PowerUps.AbsorbHit(out bool board)) return; cleanFrom = reported; cameraRig.Shake(0.7f); Haptics.Pulse(60, 200);
            vfx.Play(board ? VfxId.BoardBreak : VfxId.ShieldBreak, player.transform.position + Vector3.up * (board ? 0.4f : 0.9f)); audioManager.Play(board ? SoundId.BoardBreak : SoundId.ShieldBreak);
        }

        private void OnStumble()
        {
            audioManager.Play(SoundId.Stumble); cameraRig.Shake(0.45f); player.Visual?.OnStumble(); Speed.Stumble(); cleanFrom = reported; Haptics.Pulse(40, 150);
            if (chaser.OnStumble()) Crash();
        }

        private void Crash()
        {
            if (State != GameState.Running) return;
            crashTimer = CrashDelay; player.Visual?.OnCrash(); chaser.OnCrash(); cameraRig.Shake(1f); vfx.Play(VfxId.Crash, player.transform.position + Vector3.up * 0.8f); vfx.SetSpeedLines(false); vfx.SetRunning(false);
            audioManager.Play(SoundId.Crash); audioManager.Duck(true); Haptics.Pulse(110, 255); SetState(GameState.Crashed);
        }

        private void EndRun() { BankRun(); SetState(GameState.GameOver); }
        /// <summary>Stores the run's totals. Safe to call often: the database only pays what is new.</summary>
        private void BankRun()
        {
            if (runId == null) return; Missions.Flush(); NewBest = Score.Score > bestBefore;
            Store.BankRun(runId, Score.Score, Score.Distance, Score.Coins, Score.Gems, runStarted, themes.Current.id, out _);
        }

        private void Celebrate() { audioManager.Play(SoundId.Reward); vfx.Play(VfxId.Celebrate, player.transform.position + Vector3.up * 2f); }
        private void SetState(GameState s) { State = s; StateChanged?.Invoke(s); }
        private void OnApplicationPause(bool paused) { if (!paused || Store == null) return; if (State == GameState.Running) Pause(); else if (State != GameState.Menu) BankRun(); Store.Suspend(); }
        private void OnDestroy() { Time.timeScale = 1f; Store?.Dispose(); }
    }
}

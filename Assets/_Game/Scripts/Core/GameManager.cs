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
        [SerializeField] private SharkHunt hunt;
        [SerializeField] private CurrentTunnel tunnel;
        [SerializeField] private VfxManager vfx;
        [SerializeField] private AudioManager audioManager;
        [SerializeField] private QualityManager quality;
        private const float CrashDelay = 1.3f, MaxStep = 1f / 20f, HeadStartWindow = 5f;
        private float crashTimer, coinPitchTimer, headStartTimer; private int reported, cleanFrom, coinPitch, themeIndex, bestBefore; private string runId, runStarted; private bool runStarting;
        private CollisionHandler collisions; private SectionKind section; private int rings, ringTotal, crystals, closeStreak, pearlsBanked; private float closeTimer, light, slow = 1f; private bool steadyUsed; private Perk perk;
        /// <summary>Skips the first-run lessons; used by tests.</summary>
        public static bool SkipTutorial { get; set; }
        public FlowMeter Flow { get; private set; }
        public SharkHunt Hunt => hunt;
        public SectionKind Section => section;
        /// <summary>True during the lessons of the first run.</summary>
        public bool Tutoring { get; private set; }
        /// <summary>What the player should do now, or None.</summary>
        public PlayerCommand Hint { get; private set; }
        /// <summary>Pearls found in this run.</summary>
        public int Pearls { get; private set; }
        /// <summary>Raised with a short text and true for a big moment.</summary>
        public event Action<string, bool> Moment;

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
            Flow = new FlowMeter(catalog.gameplay.flowSeconds); track.Initialize(catalog); life.Initialize(catalog); player.Initialize(catalog.gameplay, track.Field);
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
            Score.ComboReached += _ => { audioManager.Play(SoundId.Combo); Flow.Add(0.07f); };
            m.DepthChanged += _ => audioManager.Play(SoundId.LaneChange); track.SpecialTouched += OnSpecial; track.RingMissed += () => rings = 0; track.PillarFell += p => { audioManager.Play(SoundId.Pillar); vfx.Play(VfxId.Land, p); if (p.z - m.Z < 45f) cameraRig.Shake(0.22f); }; track.Shattered += p => vfx.Play(VfxId.ShieldBreak, p);
            hunt.Warned += () => { audioManager.Play(SoundId.Warning); Haptics.Pulse(20, 90); }; hunt.Bitten += OnBite; Flow.Changed += OnFlow;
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
            if (Tutoring) dt *= Guide(dt);
            Speed.Tick(dt); float speed = Speed.Speed * PowerUps.SpeedFactor * (section == SectionKind.Current ? catalog.gameplay.currentSpeed : 1f); if (headStartTimer > 0f) headStartTimer -= dt;
            player.Tick(dt, speed); PowerUps.Tick(dt); collisions.Tick(PowerUps.Invulnerable || Tutoring, PowerUps.Protected);
            if (State != GameState.Running) return;
            track.Tick(m, PowerUps.IsActive(PowerUpType.CoinMagnet) ? PowerUps.MagnetRange : Flow.Active ? 14f : 0f, speed, Speed.Difficulty, dt);
            int close = CloseCalls.Check(track.Field, m, catalog.gameplay.closeCallTime); if (!PowerUps.Invulnerable && !Tutoring) for (int i = 0; i < close; i++) OnCloseCall();
            if (closeTimer > 0f && (closeTimer -= dt) <= 0f) closeStreak = 0; Flow.Tick(dt); TickSection(m, dt); if (State != GameState.Running) return;
            Score.Tick(m.Z, dt); int whole = (int)m.Z; if (whole > reported) { Missions.Report(StatType.Distance, whole - reported); Missions.Report(StatType.CleanDistance, whole - cleanFrom); reported = whole; }
            if (coinPitchTimer > 0f && (coinPitchTimer -= dt) <= 0f) coinPitch = 0;
            int theme = track.ThemeAt(m.Z + 30f); if (theme != themeIndex) EnterWorld(theme, false);
            chaser.Tick(m, dt); cameraRig.TickRun(m, PowerUps.IsActive(PowerUpType.Boost) ? 1f : Speed.Difficulty, false, dt); vfx.SetSpeedLines(speed > 19f || Flow.Active || section == SectionKind.Current); tunnel.Tick(player.transform.position, dt);
            if (light > 0f) light -= dt; themes.Darkness = World.trait == WorldTrait.Darkness && light <= 0f && section == SectionKind.None ? perk == Perk.NightEyes ? 0.45f : 1f : 0f;
        }

        // ---------- sections ----------
        private void TickSection(PlayerMotor m, float dt)
        {
            var s = track.SectionAt(m.Z); if (s.Kind != section) { if (section != SectionKind.None) EndSection(); if (s.Kind != SectionKind.None) BeginSection(s); }
            if (section == SectionKind.Hunt) hunt.Tick(m, Speed.Difficulty, s.To - m.Z > Speed.Speed * 2.2f, dt);
        }
        private void BeginSection(in TrackSpawner.Section s)
        {
            section = s.Kind; if (s.Kind == SectionKind.Current) { PowerUps.Cancel(PowerUpType.Jetpack); player.Motor.SetSwimming(true); tunnel.On = true; rings = 0; ringTotal = s.Rings; vfx.Play(VfxId.ShieldBreak, player.transform.position + Vector3.up); audioManager.Play(SoundId.Current); Haptics.Pulse(40, 140); Moment?.Invoke("OCEAN CURRENT", true); }
            else { chaser.Release(); hunt.Begin(SeedOverride ?? Environment.TickCount); audioManager.Play(SoundId.Warning, 0.8f); cameraRig.Shake(0.4f); cameraRig.Wide = true; Moment?.Invoke("SHARK HUNT!", true); }
        }
        private void EndSection()
        {
            var was = section; section = SectionKind.None; if (was == SectionKind.Current)
            {
                player.Motor.SetSwimming(false); tunnel.On = false; PowerUps.GrantInvulnerability(2f); if (Tutoring) { Tutoring = false; Hint = PlayerCommand.None; Store.Set("tutorial", 1); Store.Flush(); Moment?.Invoke("YOU ARE READY!", true); audioManager.Play(SoundId.Reward); }
                else if (ringTotal > 0 && rings >= ringTotal) { Score.AddBonus(1500); Gem(3); Moment?.Invoke("PERFECT CURRENT!", true); audioManager.Play(SoundId.Escape); vfx.Play(VfxId.Celebrate, player.transform.position + Vector3.up * 2f); }
                return;
            }
            hunt.End(); cameraRig.Wide = false; Missions.Report(StatType.Escapes, 1); bool clean = hunt.Bites == 0; Score.AddBonus(clean ? 1500 : 500); if (clean) { Gem(2); AddPearl(); } Moment?.Invoke(clean ? "PERFECT ESCAPE!" : "YOU ESCAPED!", true); audioManager.Play(SoundId.Escape); vfx.Play(VfxId.Celebrate, player.transform.position + Vector3.up * 2f);
        }
        private void Gem(int n) { for (int i = 0; i < n; i++) Score.AddGem(); Missions.Report(StatType.Gems, n); }
        private void AddPearl() { int n = perk == Perk.Lustre ? 2 : 1; Pearls += n; Missions.Report(StatType.Pearls, n); }

        private void OnSpecial(SpecialKind k, Vector3 at)
        {
            switch (k)
            {
                case SpecialKind.Ring: rings++; Missions.Report(StatType.Rings, 1); Score.AddBonus(40 + 10 * Mathf.Min(rings, 16)); Flow.Add(0.05f); vfx.Play(VfxId.Gem, at); audioManager.Play(SoundId.Ring, 1f + Mathf.Min(rings, 14) * 0.045f); if (rings >= 3) Moment?.Invoke("RINGS x" + rings, false); break;
                case SpecialKind.Bounce: player.Motor.Launch(catalog.gameplay.bounceHeight); player.Visual?.OnJump(); audioManager.Play(SoundId.Bounce); vfx.Play(VfxId.ShieldBreak, at); Haptics.Pulse(25, 110); Flow.Add(0.05f); break;
                case SpecialKind.Pearl: AddPearl(); Score.AddBonus(150); vfx.Play(VfxId.Celebrate, at); audioManager.Play(SoundId.Pearl); Haptics.Pulse(25, 110); Moment?.Invoke(perk == Perk.Lustre ? "+2 PEARLS" : "+1 PEARL", false); break;
                case SpecialKind.Lantern: light = perk == Perk.NightEyes ? 15f : 10f; Score.AddBonus(50); vfx.Play(VfxId.Gem, at); audioManager.Play(SoundId.Lantern); break;
                case SpecialKind.Crystal:
                    crystals++; vfx.Play(VfxId.Gem, at); audioManager.Play(SoundId.Crystal, 1f + 0.122f * (crystals - 1)); if (crystals < 3) { Moment?.Invoke("CRYSTAL " + crystals + " OF 3", false); break; }
                    crystals = 0; int broken = track.Shatter(player.Motor.Z + 5f, player.Motor.Z + 85f); Score.AddBonus(100 + 60 * broken); Flow.Add(0.15f); audioManager.Play(SoundId.Resonance); cameraRig.Shake(0.5f); Haptics.Pulse(60, 200); Moment?.Invoke("CRYSTAL SONG!", true); break;
            }
        }
        private void OnCloseCall()
        {
            closeStreak = Mathf.Min(closeStreak + 1, 9); closeTimer = 6f; int points = Score.AddBonus((perk == Perk.Daring ? 90 : 60) * closeStreak); Missions.Report(StatType.CloseCalls, 1); Flow.Add(0.16f); audioManager.Play(SoundId.CloseCall, 1f + closeStreak * 0.04f); Haptics.Pulse(12, 90);
            Moment?.Invoke((closeStreak > 1 ? "CLOSE CALL x" + closeStreak : "CLOSE CALL") + "  +" + points, false);
        }
        private void OnFlow(bool on) { RefreshEffects(); if (!on) return; Missions.Report(StatType.Flows, 1); audioManager.Play(SoundId.Flow); vfx.Play(VfxId.PowerUp, player.transform.position + Vector3.up); Haptics.Pulse(50, 180); Moment?.Invoke("OCEAN RUSH!", true); }
        private void OnBite() { if (PowerUps.Invulnerable) return; if (PowerUps.Protected) { OnShieldHit(); return; } audioManager.Play(SoundId.SharkBite); cameraRig.Shake(0.8f); OnStumble(); }

        // ---------- first run ----------
        /// <summary>Finds the next lesson and slows time until the player reacts. Returns the time factor.</summary>
        private float Guide(float dt)
        {
            var m = player.Motor; Hint = PlayerCommand.None; float want = 1f;
            if (section == SectionKind.Current) { var c = track.SectionAt(m.Z); float t = (m.Z - c.From) / Mathf.Max(1f, c.To - c.From); if (t < 0.6f) Hint = t < 0.3f ? PlayerCommand.Jump : PlayerCommand.Slide; }
            else
            {
                ObstacleVolume next = null; var l = track.Field.Volumes; for (int i = 0; i < l.Count; i++) if (l[i].Z > m.Z + 0.3f && Mathf.Abs(l[i].X - m.LaneX(m.Lane)) < 1f && (next == null || l[i].Z < next.Z)) next = l[i];
                float eta = next == null ? 9f : (next.Z - m.Z) / Speed.Speed; if (eta < 1.9f)
                {
                    Hint = next.Top < 1f ? PlayerCommand.Jump : next.Bottom > 0.5f ? PlayerCommand.Slide : m.Lane == 1 ? PlayerCommand.Left : m.Lane == 0 ? PlayerCommand.Right : PlayerCommand.Left;
                    bool done = Hint == PlayerCommand.Jump ? !m.Grounded : Hint == PlayerCommand.Slide && m.Sliding; if (done) Hint = PlayerCommand.None; else if (eta < 0.36f) want = 0.1f;
                }
            }
            slow = Mathf.MoveTowards(slow, want, dt * 8f); return slow;
        }

        /// <summary>Begins a new run from the menu or the game over screen.</summary>
        public void StartRun()
        {
            Time.timeScale = 1f; Missions.Roll(); perk = catalog.Character(Store.Equipped(Slots.Character)).perk; PowerUps.Perk = perk; Flow.Clear(); Flow.Gain = perk == Perk.Flow ? 1.3f : 1f; Score.ComboFactor = perk == Perk.Rhythm ? 2 : 1; track.PearlInterval = catalog.economy.pearlInterval * (perk == Perk.Treasure ? 0.7f : 1f); track.CurrentSeconds = catalog.gameplay.currentSeconds * (perk == Perk.Tide ? 1.25f : 1f);
            Tutoring = !SkipTutorial && Store.GetInt("tutorial", Store.BestScore > 0 ? 1 : 0) != 1; slow = 1f; section = SectionKind.None; Pearls = pearlsBanked = rings = crystals = closeStreak = 0; light = 8f; steadyUsed = false; PowerUps.Clear(); OnRunCleared(); Speed.Reset(); Score.Reset(Missions.Multiplier); player.ResetRun();
            RevivesUsed = 0; NewBest = false; reported = cleanFrom = 0; coinPitch = 0; bestBefore = Store.BestScore; runId = Guid.NewGuid().ToString("N"); runStarted = GameDatabase.Now;
            var route = Route(); track.SetRoute(route); track.ResetTrack(SeedOverride ?? Environment.TickCount, Tutoring); runStarting = true; EnterWorld(route[0], true); runStarting = false; life.Restart(0f, false); chaser.ResetChase(catalog.gameplay.stumbleWindow);
            companion.Snap(false); player.Visual?.OnRun(); cameraRig.Snap(player.Motor); cameraRig.BeginBlend(); audioManager.Duck(false); vfx.SetRunning(true);
            Missions.Report(StatType.Runs, 1); SetState(GameState.Running); Moment?.Invoke(Tutoring ? "WELCOME TO THE REEF" : World.traitText, Tutoring);
            float boost = Economy.Value(UpgradeId.StartBoost, 0f); if (boost > 0f) PowerUps.Activate(PowerUpType.Boost, boost); headStartTimer = Tutoring ? 0f : HeadStartWindow; if (perk == Perk.Armoured && !Tutoring) PowerUps.Activate(PowerUpType.Shield);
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
            RevivesUsed++; cleanFrom = reported; if (section == SectionKind.Hunt) hunt.Begin(RevivesUsed);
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
            track.SetRoute(new[] { w }); track.ResetTrack(7, false, true); themeIndex = w; themes.Set(catalog.themes[w], true); life.SetTheme(catalog.themes[w]); life.Restart(0f, true);
        }

        private void EnterMenu()
        {
            PowerUps.Clear(); OnRunCleared(); player.ResetRun(); chaser.gameObject.SetActive(false); State = GameState.Menu; Missions.Roll(); themes.MenuLight = true; PreviewWorld();
            companion.Snap(true); player.Visual?.OnIdle(); cameraRig.BeginBlend(); audioManager.Duck(false); audioManager.PlayMusic(null); SetState(GameState.Menu);
        }

        private void OnRunCleared() { section = SectionKind.None; hunt.End(); tunnel.Clear(); cameraRig.Wide = false; themes.Darkness = 0f; Hint = PlayerCommand.None; vfx.SetJet(false); vfx.SetBoost(false); vfx.SetSpeedLines(false); vfx.SetRunning(false); vfx.SetBoardTrail(false, Color.white); player.SetShield(false); }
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
            if (t == PowerUpType.Jetpack && !player.Motor.Swimming)
            {
                player.Motor.SetFlying(true); float speed = Speed.Speed * PowerUpManager.JetpackSpeed, z = player.Motor.Z;
                track.AddSkyTrail(z + speed * 0.9f, z + speed * (PowerUps.DurationOf(t) - 0.6f));
            }
            RefreshEffects();
        }

        private void OnPowerUpEnd(PowerUpType t)
        {
            if (t == PowerUpType.Jetpack) { if (!player.Motor.Swimming) player.Motor.SetFlying(false); PowerUps.GrantInvulnerability(2f); }
            if (t == PowerUpType.Boost) PowerUps.GrantInvulnerability(1.2f);
            RefreshEffects();
        }

        private void RefreshEffects()
        {
            bool jet = PowerUps.IsActive(PowerUpType.Jetpack); player.Motor.Boots = PowerUps.IsActive(PowerUpType.HighJumpBoots); Score.SetFactor(PowerUps.ScoreFactor * (Flow.Active ? 2 : 1));
            player.SetAttachments(jet, player.Motor.Boots, PowerUps.IsActive(PowerUpType.CoinMagnet)); player.SetShield(PowerUps.IsActive(PowerUpType.Shield)); vfx.SetJet(jet); vfx.SetBoost(PowerUps.IsActive(PowerUpType.Boost));
        }

        private void OnShieldHit()
        {
            if (!PowerUps.AbsorbHit(out bool board)) return; cleanFrom = reported; cameraRig.Shake(0.7f); Haptics.Pulse(60, 200);
            vfx.Play(board ? VfxId.BoardBreak : VfxId.ShieldBreak, player.transform.position + Vector3.up * (board ? 0.4f : 0.9f)); audioManager.Play(board ? SoundId.BoardBreak : SoundId.ShieldBreak);
        }

        private void OnStumble()
        {
            if (perk == Perk.Steady && !steadyUsed) { steadyUsed = true; audioManager.Play(SoundId.Shield); cameraRig.Shake(0.25f); Moment?.Invoke("STEADY!", false); return; }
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
            int found = Pearls - pearlsBanked; if (found > 0 && Store.Write(() => Store.AddItem(ItemId.Pearl, found)) == PurchaseResult.Success) pearlsBanked = Pearls;
            Store.BankRun(runId, Score.Score, Score.Distance, Score.Coins, Score.Gems, runStarted, themes.Current.id, out _);
        }

        private void Celebrate() { audioManager.Play(SoundId.Reward); vfx.Play(VfxId.Celebrate, player.transform.position + Vector3.up * 2f); }
        private void SetState(GameState s) { State = s; StateChanged?.Invoke(s); }
        private void OnApplicationPause(bool paused) { if (!paused || Store == null) return; if (State == GameState.Running) Pause(); else if (State != GameState.Menu) BankRun(); Store.Suspend(); }
        private void OnDestroy() { Time.timeScale = 1f; Store?.Dispose(); }
    }
}

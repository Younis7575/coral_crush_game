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
        [SerializeField] private TrackSpawner track;
        [SerializeField] private ChaserController chaser;
        [SerializeField] private CameraRig cameraRig;
        [SerializeField] private ThemeDirector themes;
        [SerializeField] private VfxManager vfx;
        [SerializeField] private AudioManager audioManager;
        [SerializeField] private QualityManager quality;
        private const float CrashDelay = 1.3f, MaxStep = 1f / 20f;
        private float crashTimer, coinPitchTimer; private int reported, coinPitch, themeIndex;
        private CollisionHandler collisions;

        public GameCatalog Catalog => catalog;
        public SaveSystem Save { get; private set; }
        public SpeedManager Speed { get; private set; }
        public ScoreManager Score { get; private set; }
        public MissionManager Missions { get; private set; }
        public PowerUpManager PowerUps { get; private set; }
        public ShopManager Shop { get; private set; }
        public PlayerController Player => player;
        public CameraRig View => cameraRig;
        public TrackSpawner Track => track;
        public AudioManager Audio => audioManager;
        public GameState State { get; private set; } = GameState.Menu;
        public bool NewBest { get; private set; }
        public int RevivesUsed { get; private set; }
        /// <summary>Tokens needed for the next revive. Doubles within a run.</summary>
        public int ReviveCost => 1 << Mathf.Min(RevivesUsed, 6);
        public bool CanRevive => State == GameState.GameOver && Save.Data.reviveTokens >= ReviveCost;
        /// <summary>Overrides the profile path. Set before the scene loads; used by tests.</summary>
        public static string SavePathOverride { get; set; }
        /// <summary>Fixes the track seed when not null; used by tests.</summary>
        public static int? SeedOverride { get; set; }

        public event Action<GameState> StateChanged;
        public event Action<ThemeConfig> ThemeChanged { add => themes.Changed += value; remove => themes.Changed -= value; }

        private void Awake()
        {
            Save = new SaveSystem(SavePathOverride); Speed = new SpeedManager(catalog.gameplay); Score = new ScoreManager();
            Missions = new MissionManager(catalog, Save); PowerUps = new PowerUpManager(catalog, Save); Shop = new ShopManager(catalog, Save);
            track.Initialize(catalog); player.Initialize(catalog.gameplay, track.Field);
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
            m.LaneChanged += d => audioManager.Play(SoundId.LaneChange);
            player.FootDown += () => { audioManager.Play(SoundId.Footstep); vfx.Play(VfxId.Step, player.transform.position); };
            track.Coins.Collected += OnCoin; track.PickupCollected += OnPickup;
            collisions.Crashed += Crash; collisions.Stumbled += OnStumble;
            collisions.ShieldHit += () => { vfx.Play(VfxId.BoardBreak, player.transform.position + Vector3.up * 0.4f); audioManager.Play(SoundId.BoardBreak); cameraRig.Shake(0.7f); PowerUps.BreakBoard(); };
            PowerUps.Activated += OnPowerUp; PowerUps.Expired += OnPowerUpEnd;
            PowerUps.BoardChanged += on => { player.SetOnBoard(on); vfx.SetBoardTrail(on, catalog.Board(Save.Data.board).trail); };
            Missions.MissionCompleted += _ => Celebrate(); Missions.AchievementCompleted += _ => Celebrate();
            Score.ComboReached += _ => audioManager.Play(SoundId.Combo);
            Shop.Purchased += ok => audioManager.Play(ok ? SoundId.Purchase : SoundId.Denied); Shop.SelectionChanged += RefreshLoadout;
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, MaxStep);
            switch (State)
            {
                case GameState.Menu: cameraRig.TickMenu(player.transform.position, dt); break;
                case GameState.Running: TickRun(dt); break;
                case GameState.Crashed:
                    chaser.Tick(player.Motor, dt); cameraRig.TickRun(player.Motor, 0f, true, dt);
                    if ((crashTimer -= dt) <= 0f) EndRun(); break;
                case GameState.GameOver: chaser.Tick(player.Motor, dt); cameraRig.TickRun(player.Motor, 0f, true, dt); break;
            }
            themes.Tick(dt);
        }

        private void TickRun(float dt)
        {
            var m = player.Motor;
            Speed.Tick(dt); float speed = Speed.Speed * (m.Flying ? 1.35f : 1f);
            player.Tick(dt, speed); PowerUps.Tick(dt); collisions.Tick(PowerUps.Invulnerable, PowerUps.BoardActive);
            if (State != GameState.Running) return;
            track.Tick(m, PowerUps.IsActive(PowerUpType.CoinMagnet), speed, Speed.Difficulty, dt);
            Score.Tick(m.Z, dt); int whole = (int)m.Z; if (whole > reported) { Missions.Report(StatType.Distance, whole - reported); reported = whole; }
            if (coinPitchTimer > 0f && (coinPitchTimer -= dt) <= 0f) coinPitch = 0;
            int theme = track.ThemeAt(m.Z + 30f); if (theme != themeIndex) { themeIndex = theme; themes.Set(catalog.themes[theme], false); }
            chaser.Tick(m, dt); cameraRig.TickRun(m, Speed.Difficulty, false, dt); vfx.SetSpeedLines(speed > 19f);
        }

        /// <summary>Begins a new run from the menu or the game over screen.</summary>
        public void StartRun()
        {
            Time.timeScale = 1f; PowerUps.Clear(); OnRunCleared(); Speed.Reset(); Missions.TryAdvanceSet(); Score.Reset(Missions.Multiplier); player.ResetRun();
            RevivesUsed = 0; NewBest = false; reported = 0; coinPitch = 0; themeIndex = 0;
            track.ResetTrack(SeedOverride ?? Environment.TickCount); themes.Set(catalog.themes[0], true); chaser.ResetChase(catalog.gameplay.stumbleWindow);
            player.Visual?.OnRun(); cameraRig.Snap(player.Motor); cameraRig.BeginBlend(); audioManager.Duck(false); audioManager.PlayMusic(true);
            Missions.Report(StatType.Runs, 1); SetState(GameState.Running);
        }

        public void Pause() { if (State != GameState.Running) return; Time.timeScale = 0f; audioManager.Duck(true); Save.Save(); SetState(GameState.Paused); }
        public void Resume() { if (State != GameState.Paused) return; Time.timeScale = 1f; audioManager.Duck(false); SetState(GameState.Running); }

        /// <summary>Spends tokens and continues from the crash position.</summary>
        public bool Revive()
        {
            if (!CanRevive) { audioManager.Play(SoundId.Denied); return false; }
            Save.Data.reviveTokens -= ReviveCost; RevivesUsed++; Save.Save();
            track.Field.IgnoreNear(player.Motor.Z, 5f, 14f); PowerUps.GrantInvulnerability(catalog.gameplay.reviveInvulnerability); Speed.EaseAfterRevive(); chaser.Release();
            player.Visual?.OnRun(); vfx.Play(VfxId.PowerUp, player.transform.position + Vector3.up); audioManager.Play(SoundId.PowerUp); audioManager.Duck(false); cameraRig.BeginBlend(); SetState(GameState.Running); return true;
        }

        /// <summary>Leaves the run. Coins collected so far are kept.</summary>
        public void ToMenu()
        {
            if (State == GameState.Paused) BankRun();
            Time.timeScale = 1f; EnterMenu();
        }

        public void ApplySettings() { audioManager.Apply(Save.Data); quality.Apply((QualityTier)Save.Data.quality); }
        public void RefreshLoadout() { player.SetCharacter(catalog.Character(Save.Data.character)); player.SetBoardModel(catalog.Board(Save.Data.board)); }

        private void EnterMenu()
        {
            PowerUps.Clear(); OnRunCleared(); player.ResetRun(); track.ResetTrack(7); themeIndex = 0; themes.Set(catalog.themes[0], true); chaser.gameObject.SetActive(false);
            player.Visual?.OnIdle(); cameraRig.BeginBlend(); audioManager.Duck(false); audioManager.PlayMusic(false); SetState(GameState.Menu);
        }

        private void OnRunCleared() { vfx.SetJet(false); vfx.SetSpeedLines(false); vfx.SetBoardTrail(false, Color.white); }
        private void OnBack() { if (State == GameState.Running) Pause(); else if (State == GameState.Paused) Resume(); }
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

        private void OnCoin(Vector3 at)
        {
            Score.AddCoin(); Missions.Report(StatType.Coins, 1); vfx.Play(VfxId.Coin, at);
            coinPitch = Mathf.Min(coinPitch + 1, 12); coinPitchTimer = 0.6f; audioManager.Play(SoundId.Coin, 1f + coinPitch * 0.035f);
        }

        private void OnPickup(PowerUpPickup p)
        {
            // Magnet, boots and multiplier stack; a second jetpack while flying simply extends the flight.
            PowerUps.Activate(p.Type); Missions.Report(StatType.PowerUps, 1);
        }

        private void OnPowerUp(PowerUpType t)
        {
            audioManager.Play(SoundId.PowerUp); vfx.Play(VfxId.PowerUp, player.transform.position + Vector3.up);
            if (t == PowerUpType.Jetpack)
            {
                player.Motor.SetFlying(true); vfx.SetJet(true); float speed = Speed.Speed * 1.35f, z = player.Motor.Z;
                track.AddSkyTrail(z + speed * 0.9f, z + speed * (PowerUps.DurationOf(t) - 0.6f));
            }
            RefreshEffects();
        }

        private void OnPowerUpEnd(PowerUpType t)
        {
            if (t == PowerUpType.Jetpack) { player.Motor.SetFlying(false); vfx.SetJet(false); PowerUps.GrantInvulnerability(2f); }
            RefreshEffects();
        }

        private void RefreshEffects()
        {
            player.Motor.Boots = PowerUps.IsActive(PowerUpType.HighJumpBoots); Score.SetFactor(PowerUps.ScoreFactor);
            player.SetAttachments(PowerUps.IsActive(PowerUpType.Jetpack), player.Motor.Boots, PowerUps.IsActive(PowerUpType.CoinMagnet));
        }

        private void OnStumble()
        {
            audioManager.Play(SoundId.Stumble); cameraRig.Shake(0.45f); player.Visual?.OnStumble(); Speed.Stumble();
            if (PowerUps.BoardActive) return;
            if (chaser.OnStumble()) Crash();
        }

        private void Crash()
        {
            if (State != GameState.Running) return;
            crashTimer = CrashDelay; player.Visual?.OnCrash(); chaser.OnCrash(); cameraRig.Shake(1f); vfx.Play(VfxId.Crash, player.transform.position + Vector3.up * 0.8f); vfx.SetSpeedLines(false);
            audioManager.Play(SoundId.Crash); audioManager.Duck(true); SetState(GameState.Crashed);
        }

        private int bankedCoins;
        private void EndRun() { BankRun(); SetState(GameState.GameOver); }
        private void BankRun()
        {
            if (RevivesUsed == 0) bankedCoins = 0;
            Save.Data.coins += Score.Coins - bankedCoins; bankedCoins = Score.Coins;
            if (Score.Score > Save.Data.bestScore) { Save.Data.bestScore = Score.Score; NewBest = true; }
            Save.Data.bestDistance = Mathf.Max(Save.Data.bestDistance, (int)Score.Distance); Save.Save();
        }

        private void Celebrate() { audioManager.Play(SoundId.Reward); vfx.Play(VfxId.Celebrate, player.transform.position + Vector3.up * 2f); }
        private void SetState(GameState s) { State = s; StateChanged?.Invoke(s); }
        private void OnApplicationPause(bool paused) { if (!paused || Save == null) return; if (State == GameState.Running) Pause(); else Save.Save(); }
        private void OnDestroy() => Time.timeScale = 1f;
    }
}

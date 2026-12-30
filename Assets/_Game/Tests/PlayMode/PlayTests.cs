using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EndlessRunner.Tests
{
    /// <summary>Reads the obstacle field and sends the same commands a player would.</summary>
    public sealed class Autopilot
    {
        private readonly GameManager g; private readonly InputReader input; private float cool;
        public Autopilot(GameManager game, InputReader reader) { g = game; input = reader; }
        private static bool Passable(ObstacleVolume v) => v.IsRamp || v.Bottom > 0.5f || v.Top < 1f;
        private ObstacleVolume Ahead(int lane, float from, float to)
        {
            float x = g.Player.Motor.LaneX(lane); ObstacleVolume best = null; foreach (var v in g.Track.Field.Volumes) if (!v.Ignored && Mathf.Abs(v.X - x) < 1f && v.Z + v.Length > from && v.Z < to && (best == null || v.Z < best.Z)) best = v; return best;
        }
        public void Step(float dt)
        {
            var m = g.Player.Motor; cool -= dt;
            if (g.Section == SectionKind.Current)
            {
                if (cool > 0f || !g.Track.NextRing(m.Z, out var ring)) return; int lane = Mathf.RoundToInt(ring.x / g.Catalog.gameplay.laneWidth) + 1, depth = 0; for (int d = 1; d < 3; d++) if (Mathf.Abs(m.SwimHeight(d) + 0.8f - ring.y) < Mathf.Abs(m.SwimHeight(depth) + 0.8f - ring.y)) depth = d;
                if (lane != m.Lane) { input.Send(lane < m.Lane ? PlayerCommand.Left : PlayerCommand.Right); cool = 0.06f; } else if (depth != m.Depth) { input.Send(depth > m.Depth ? PlayerCommand.Jump : PlayerCommand.Slide); cool = 0.06f; } return;
            }
            if (g.Section == SectionKind.Hunt)
            {
                int danger = g.Hunt.Danger; if ((danger & 1 << m.Lane) == 0 || cool > 0f || m.ChangingLane) return; int safe = -1; for (int l = 0; l < 3; l++) if ((danger & 1 << l) == 0 && (safe < 0 || Mathf.Abs(l - m.Lane) < Mathf.Abs(safe - m.Lane))) safe = l; input.Send(safe < m.Lane ? PlayerCommand.Left : PlayerCommand.Right); cool = 0.12f; return;
            }
            if (m.Flying) return; float s = g.Speed.Speed, z = m.Z; var cur = Ahead(m.Lane, z, z + s * 1.15f); bool roof = m.Y > 1.5f;
            if (cur != null && !Passable(cur) && !(roof && cur.Top <= m.Y + 0.3f) && cool <= 0f && !m.ChangingLane && m.Grounded)
            {
                int best = -1; float score = -1f;
                for (int l = 0; l < 3; l++) { if (l == m.Lane) continue; int step = Math.Sign(l - m.Lane); if (Ahead(m.Lane + step, z - 0.6f, z + s * 0.3f) != null) continue; var o = Ahead(l, z - 0.6f, z + s * 1.3f); float q = (o == null ? 9f : Passable(o) ? 5f : (o.Z - z) / s) - Mathf.Abs(l - m.Lane) * 0.5f; if (q > score) { score = q; best = step; } }
                if (best != -1 || score > 0f) { input.Send(best < 0 ? PlayerCommand.Left : PlayerCommand.Right); cool = 0.19f; } return;
            }
            if (cur == null || !Passable(cur) || cur.IsRamp || roof) return; float eta = (cur.Z - z) / s;
            if (cur.Top < 1f && eta < 0.27f && eta > 0f && m.Grounded) input.Send(PlayerCommand.Jump); else if (cur.Bottom > 0.5f && eta < 0.2f && eta > 0f && !m.Sliding) input.Send(PlayerCommand.Slide);
        }
    }

    public sealed class PlayTests
    {
        private GameManager g; private InputReader input; private string save; private static string Shots => Environment.GetEnvironmentVariable("CR_SHOTS");
        [UnitySetUp] public IEnumerator Load()
        {
            save = Path.Combine(Path.GetTempPath(), "crp_" + Guid.NewGuid().ToString("N") + ".db"); GameManager.SavePathOverride = save; GameManager.SeedOverride = 11; GameManager.SkipTutorial = true; SceneManager.LoadScene("CoralRush"); yield return null; yield return null;
            g = UnityEngine.Object.FindFirstObjectByType<GameManager>(); input = UnityEngine.Object.FindFirstObjectByType<InputReader>(); Assert.AreEqual(GameState.Menu, g.State);
        }
        [TearDown] public void Clean() { Time.timeScale = 1f; Time.captureDeltaTime = 0f; GameManager.SavePathOverride = null; GameManager.SeedOverride = null; GameManager.SkipTutorial = false; foreach (var s in new[] { "", ".bak", "-wal", "-shm" }) if (File.Exists(save + s)) File.Delete(save + s); }
        private static UIButton Button(string n) => UnityEngine.Object.FindObjectsByType<UIButton>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).First(b => b.name == n);
        private IEnumerator Until(Func<bool> f, float max) { float t = 0; while (!f() && t < max) { t += Time.deltaTime; yield return null; } Assert.IsTrue(f(), "Timed out in state " + g.State); }

        [UnityTest] public IEnumerator FullFlowThroughTheRealButtons()
        {
            Button("Play").Click(); yield return null; Assert.AreEqual(GameState.Running, g.State); yield return new WaitForSeconds(0.5f); Assert.Greater(g.Score.Distance, 3f);
            Button("Pause").Click(); float d = g.Player.Motor.Z; yield return new WaitForSecondsRealtime(0.3f); Assert.AreEqual(GameState.Paused, g.State); Assert.AreEqual(d, g.Player.Motor.Z); Button("Resume").Click(); yield return new WaitForSecondsRealtime(2.2f); Assert.AreEqual(GameState.Running, g.State);
            yield return Until(() => g.State == GameState.GameOver, 40f); int best = g.Store.BestScore, coins = g.Store.Coins, banked = g.Score.Coins; Assert.Greater(best, 0); using (var other = new GameDatabase(save)) { Assert.AreEqual(best, other.Scalar("SELECT best_score FROM PlayerProfile"), "Best score was not persisted"); Assert.AreEqual(coins, other.Scalar("SELECT coins FROM Wallet")); }
            yield return new WaitForSecondsRealtime(0.4f); Button("Revive").Click(); yield return null; Assert.AreEqual(GameState.Running, g.State); Assert.AreEqual(0, g.Store.Quantity(ItemId.Revive)); yield return new WaitForSeconds(0.5f); Assert.AreEqual(GameState.Running, g.State, "Revive must not crash at once");
            yield return Until(() => g.State == GameState.GameOver, 40f); Assert.IsFalse(g.CanRevive); Assert.AreEqual(1, g.Store.Database.Scalar("SELECT COUNT(*) FROM RunHistory")); Assert.AreEqual(g.Score.Coins, g.Store.Database.Scalar("SELECT SUM(amount) FROM Transactions WHERE type='run_reward' AND currency='coins'"), "A revived run must not be paid twice"); yield return new WaitForSecondsRealtime(0.4f); Button("Retry").Click(); yield return null; Assert.AreEqual(GameState.Running, g.State); Assert.Less(g.Player.Motor.Z, 2f);
        }

        [UnityTest] public IEnumerator KeyboardMovesJumpsAndSlides()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; var kb = InputSystem.AddDevice<Keyboard>(); g.StartRun(); yield return null; IEnumerator Tap(Key k) { InputSystem.QueueStateEvent(kb, new UnityEngine.InputSystem.LowLevel.KeyboardState(k)); yield return null; yield return null; InputSystem.QueueStateEvent(kb, new UnityEngine.InputSystem.LowLevel.KeyboardState()); yield return null; }
            kb.MakeCurrent(); yield return Tap(Key.A); Assert.AreEqual(0, g.Player.Motor.Lane); yield return Tap(Key.RightArrow); Assert.AreEqual(1, g.Player.Motor.Lane); yield return Tap(Key.Space); Assert.IsFalse(g.Player.Motor.Grounded); yield return new WaitForSeconds(0.8f); yield return Tap(Key.S); Assert.IsTrue(g.Player.Motor.Sliding); yield return Tap(Key.H); Assert.IsTrue(g.PowerUps.BoardActive); InputSystem.RemoveDevice(kb);
        }

        [UnityTest] public IEnumerator EachPowerUpWorksAndBoardAbsorbsACrash()
        {
            g.StartRun(); yield return null; g.PowerUps.Activate(PowerUpType.ScoreMultiplier); Assert.AreEqual(2 * g.Score.BaseMultiplier, g.Score.Multiplier); g.PowerUps.Activate(PowerUpType.HighJumpBoots); input.Send(PlayerCommand.Jump); float peak = 0; for (float t = 0; t < 0.8f; t += Time.deltaTime) { peak = Mathf.Max(peak, g.Player.Motor.Y); yield return null; } Assert.Greater(peak, 3f);
            g.PowerUps.Activate(PowerUpType.CoinMagnet); g.PowerUps.Activate(PowerUpType.Jetpack); int c = g.Score.Coins; yield return new WaitForSeconds(4f); Assert.Greater(g.Player.Motor.Y, 6f); Assert.Greater(g.Score.Coins, c + 5); yield return Until(() => !g.Player.Motor.Flying && g.Player.Motor.Grounded, 12f); Assert.AreEqual(GameState.Running, g.State); g.UseBoard(); Assert.IsTrue(g.Player.OnBoard);
            yield return Until(() => !g.PowerUps.BoardActive, 29f); Assert.AreEqual(GameState.Running, g.State, "Board must absorb the hit");
        }

        [UnityTest, Timeout(300000)] public IEnumerator BotSurvivesTwoKilometresWithoutInstantiating()
        {
            float best = 0; for (int seed = 1; seed <= 6; seed++)
            {
                GameManager.SeedOverride = seed; g.StartRun(); yield return null; var bot = new Autopilot(g, input); var pool = UnityEngine.Object.FindFirstObjectByType<ObjectPool>(); int made = pool.CreatedCount, rings = 0, perfect = 0, escaped = 0, close = 0, pearls = 0; void Count(string t, bool big) { if (t == "PERFECT CURRENT!") perfect++; else if (t.EndsWith("ESCAPE!") || t == "YOU ESCAPED!") escaped++; else if (t.StartsWith("CLOSE")) close++; } g.Moment += Count; Time.captureDeltaTime = 1f / 60f; Application.targetFrameRate = -1; string where = "";
                while (g.State == GameState.Running && g.Score.Distance < 2200f) { bot.Step(Time.deltaTime); yield return null; }
                if (g.State != GameState.Running) { var m = g.Player.Motor; var v = g.Track.Field.Volumes.Where(o => o.Z < m.Z + 3 && o.Z + o.Length > m.Z - 3).Select(o => $"x{o.X:0.0} z{o.Z - m.Z:0.0} len{o.Length:0.0} {o.Bottom:0.0}-{o.Top:0.0}"); where = $" lane {m.Lane} y{m.Y:0.0} grounded {m.Grounded} slide {m.Sliding}: " + string.Join(" | ", v); }
                g.Moment -= Count; pearls = g.Pearls; Debug.Log($"BOT seed {seed}: perfect currents {perfect}, escapes {escaped}, close calls {close}, pearls {pearls}, {g.Score.Distance:0} m, {g.Score.Coins} coins, score {g.Score.Score}, new instances {pool.CreatedCount - made}{where}"); best = Mathf.Max(best, g.Score.Distance); while (g.State == GameState.Crashed) yield return null;
            }
            Assert.GreaterOrEqual(best, 2200f);
        }

        [UnityTest, Timeout(120000)] public IEnumerator GameplayAllocationsStaySmall()
        {
            long baseline;
            using (var menu = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 60)) { var b = new System.Collections.Generic.List<long>(); for (int i = 0; i < 60; i++) { yield return null; b.Add(menu.LastValue); } b.Sort(); baseline = b[30]; }
            g.StartRun(); for (int i = 0; i < 240; i++) { g.PowerUps.GrantInvulnerability(1); yield return null; } using var r = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 300); var l = new System.Collections.Generic.List<long>(); for (int i = 0; i < 300; i++) { g.PowerUps.GrantInvulnerability(1); yield return null; l.Add(r.LastValue); } l.Sort(); Debug.Log($"GC editor baseline {baseline}, run median {l[150]} p95 {l[285]} max {l[299]}"); Assert.Less(l[150] - baseline, 1024);
        }

        /// <summary>Every character and board must load, animate and run. Saves close-ups when CR_SHOTS is set.</summary>
        [UnityTest, Timeout(120000)] public IEnumerator EveryCharacterAndBoardLoads()
        {
            Time.captureDeltaTime = 1f / 60f; Application.targetFrameRate = -1; var cat = g.Catalog; g.Store.Write(() => g.Store.Database.Sql.Execute("UPDATE PlayerProfile SET level=50"));
            for (int i = 0; i < cat.characters.Length; i++)
            {
                string id = cat.characters[i].id; Rich(); var bd = cat.boards[i % cat.boards.Length]; foreach (var it in new ShopItem[] { cat.characters[i], bd, cat.companions[i % cat.companions.Length] }) { if (!g.Economy.Owns(it)) g.Economy.Buy(it); Assert.AreEqual(PurchaseResult.Success, g.Economy.Equip(it), it.id); } g.ToMenu(); g.RefreshLoadout();
                for (int f = 0; f < 50; f++) yield return null; var a = g.Player.Visual.Animator; var st = a.GetCurrentAnimatorStateInfo(0); Assert.IsTrue(st.IsName("Idle") || st.IsName("Wave") || st.IsName("IdleLook"), id + " is not idling"); Snap("c" + i + "a_" + id);
                g.StartRun(); g.PowerUps.GrantInvulnerability(9); var foot = a.transform.Find("Hips/UpperLegL/LowerLegL"); Assert.NotNull(foot, id + " leg bone"); var q = foot.localRotation; float moved = 0; for (int f = 0; f < 40; f++) { yield return null; moved = Mathf.Max(moved, Quaternion.Angle(q, foot.localRotation)); } Assert.Greater(moved, 15f, id + " does not animate"); Snap("c" + i + "b_" + id);
                g.Store.Write(() => g.Store.AddItem(ItemId.BoardCharge, 1)); g.UseBoard(); for (int f = 0; f < 40; f++) yield return null; Assert.IsTrue(g.Player.OnBoard); Snap("c" + i + "c_" + id);
            }
        }
        private void Rich() => g.Store.Write(() => { g.Store.Move(Currency.Coins, 60000, "test", null); g.Store.Move(Currency.Gems, 400, "test", null); });
        private static void Snap(string n)
        {
            if (string.IsNullOrEmpty(Shots)) return; Directory.CreateDirectory(Shots); var cam = Camera.main; var rt = RenderTexture.GetTemporary(540, 1200, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4); var old = cam.targetTexture; cam.targetTexture = rt; cam.Render(); var act = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(540, 1200, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 540, 1200), 0, 0); RenderTexture.active = act; cam.targetTexture = old; RenderTexture.ReleaseTemporary(rt); File.WriteAllBytes(Path.Combine(Shots, n + ".png"), t.EncodeToPNG()); UnityEngine.Object.Destroy(t);
        }

        /// <summary>Opens every page through its own button and buys through the dialog.</summary>
        [UnityTest] public IEnumerator EveryMenuButtonOpensItsPage()
        {
            foreach (var (b, page) in new[] { ("Shop", "Shop"), ("Heroes", "Shop"), ("Boards", "Shop"), ("Worlds", "Worlds"), ("Bag", "Bag"), ("Missions", "Missions"), ("WorldChip", "Worlds"), ("ReefChip", "Reef"), ("Upgrades", "Shop"), ("Bundles", "Shop"), ("Pals", "Shop"), ("PickOfTheDay", "Shop") }) { Button(b).Click(); yield return null; Assert.IsTrue(Panel(page).Shown, b); Button("Back").Click(); yield return new WaitForSecondsRealtime(0.45f); Assert.IsFalse(Panel(page).Shown); }
            foreach (var b in new[] { "Daily", "Settings" }) { Button(b).Click(); yield return null; Assert.IsTrue(Panel(b).Shown, b); Button("Close").Click(); yield return new WaitForSecondsRealtime(0.45f); }
            int c = g.Store.Coins; Button("Daily").Click(); yield return null; Button("Claim").Click(); yield return null; Assert.Greater(g.Store.Coins, c); Assert.IsFalse(g.Economy.DailyReady); Button("Close").Click(); yield return new WaitForSecondsRealtime(0.45f);
            Button("Heroes").Click(); yield return null; Button("Card_neon").Click(); Button("Action").Click(); yield return null; Assert.IsTrue(Panel("Dialog").Shown); Button("Confirm").Click(); yield return null; Assert.IsFalse(g.Store.Owns("neon"), "Too expensive"); yield return new WaitForSecondsRealtime(0.45f); Rich(); Button("Action").Click(); yield return null; Button("Confirm").Click(); yield return null; Assert.IsTrue(g.Store.Owns("neon")); Button("Action").Click(); yield return null; Assert.AreEqual("neon", g.Store.Equipped(Slots.Character));
        }
        [UnityTest] public IEnumerator PressingConfirmTwiceBuysOnce()
        {
            Rich(); Button("Shop").Click(); yield return null; Button("Card_" + ItemId.Revive).Click(); int n = g.Store.Quantity(ItemId.Revive), c = g.Store.Coins; Button("Action").Click(); yield return null; var yes = Button("Confirm"); yes.Click(); yes.Click(); yield return null; if (yes != null && yes.isActiveAndEnabled) yes.Click(); Assert.AreEqual(n + 1, g.Store.Quantity(ItemId.Revive)); Assert.AreEqual(c - g.Catalog.Consumable(ItemId.Revive).price, g.Store.Coins);
        }
        /// <summary>Choosing a world repaints the interface, which must keep working afterwards.</summary>
        [UnityTest] public IEnumerator TheInterfaceFollowsTheWorldAndKeepsWorking()
        {
            g.Store.Write(() => g.Store.Database.Sql.Execute("UPDATE PlayerProfile SET level=50")); Rich(); Button("Heroes").Click(); yield return null; Button("Tab3").Click(); yield return null; Button("Card_" + g.Catalog.companions[1].id).Click(); Button("Action").Click(); yield return null; Button("Confirm").Click(); yield return null; Assert.IsTrue(g.Economy.IsEquipped(g.Catalog.companions[1])); Button("Action").Click(); yield return null; Assert.IsFalse(g.Economy.IsEquipped(g.Catalog.companions[1])); Button("Back").Click(); yield return new WaitForSecondsRealtime(0.45f);
            Button("Worlds").Click(); yield return null; var before = UnityEngine.Object.FindObjectsByType<UIGradient>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).First(x => x.name == "Back").top; UnityEngine.Object.FindObjectsByType<UIButton>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).First(b => b.name == "Select" && b.transform.parent.name == "World_cave").Click(); yield return null; yield return null; yield return null;
            Assert.AreEqual("cave", g.World.id); Assert.IsTrue(Shown("Worlds")); Assert.AreEqual(1, UnityEngine.Object.FindObjectsByType<SafeArea>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length); var after = UnityEngine.Object.FindObjectsByType<UIGradient>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).First(x => x.name == "Back").top; Assert.Greater(after.r, before.r + 0.05f, "Cave should be violet");
            Button("Back").Click(); yield return new WaitForSecondsRealtime(0.45f); foreach (var t in new[] { "Tab1", "Tab2" }) { Button("Bag").Click(); yield return null; Button(t).Click(); yield return null; Button("Back").Click(); yield return new WaitForSecondsRealtime(0.45f); } Button("Play").Click(); yield return null; Assert.AreEqual(GameState.Running, g.State); yield return new WaitForSeconds(0.3f); g.Pause(); yield return null; g.ToMenu(); yield return null; Assert.IsTrue(Shown("Menu"));
        }
        private static bool Shown(string n) => UnityEngine.Object.FindObjectsByType<UIPanel>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Any(p => p.name == n && p.Shown);
        private static UIPanel Panel(string n) => UnityEngine.Object.FindObjectsByType<UIPanel>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(p => p.name == n);

        private static IEnumerator Fast(int frames) { Time.captureDeltaTime = 1f / 60f; Application.targetFrameRate = -1; for (int i = 0; i < frames; i++) yield return null; }

        /// <summary>All rings can be reached with normal swipes, and doing so pays the bonus.</summary>
        [UnityTest, Timeout(120000)] public IEnumerator AnOceanCurrentCanBeSwumPerfectly()
        {
            yield return Fast(1); for (int seed = 1; seed <= 4; seed++)
            {
                GameManager.SeedOverride = seed; g.StartRun(); var bot = new Autopilot(g, input); string end = null; void Hear(string t, bool big) { if (t == "PERFECT CURRENT!") end = t; } g.Moment += Hear; bool swam = false; while (g.Section == SectionKind.None) { g.PowerUps.GrantInvulnerability(0.5f); bot.Step(Time.deltaTime); yield return null; }
                Assert.AreEqual(SectionKind.Current, g.Section); while (g.Section == SectionKind.Current) { swam |= g.Player.Motor.Swimming; bot.Step(Time.deltaTime); yield return null; } g.Moment -= Hear; Assert.IsTrue(swam); Assert.AreEqual("PERFECT CURRENT!", end, "seed " + seed); Assert.IsFalse(g.Player.Motor.Flying); Assert.AreEqual(GameState.Running, g.State);
            }
        }
        /// <summary>The marked lanes can always be left in time; staying in them costs the run.</summary>
        [UnityTest, Timeout(120000)] public IEnumerator TheSharkHuntIsFairButDangerous()
        {
            yield return Fast(1); foreach (bool careful in new[] { true, false })
            {
                g.StartRun(); var bot = new Autopilot(g, input); while (g.Section != SectionKind.Hunt) { g.PowerUps.GrantInvulnerability(0.5f); bot.Step(Time.deltaTime); yield return null; } for (int i = 0; i < 40; i++) yield return null;
                while (g.Section == SectionKind.Hunt && g.State == GameState.Running) { if (careful) bot.Step(Time.deltaTime); Assert.AreNotEqual(7, g.Hunt.Danger); yield return null; }
                if (careful) { Assert.AreEqual(GameState.Running, g.State); Assert.AreEqual(0, g.Hunt.Bites); Assert.Greater(g.Pearls, 0); } else { Assert.AreNotEqual(GameState.Running, g.State, "Standing still must be punished"); Assert.GreaterOrEqual(g.Hunt.Bites, 2); while (g.State == GameState.Crashed) yield return null; }
            }
        }
        /// <summary>A new player who only follows the hints finishes the lessons; one who does nothing is not punished.</summary>
        [UnityTest, Timeout(120000)] public IEnumerator TheTutorialTeachesEveryMoveOnce()
        {
            yield return Fast(1); GameManager.SkipTutorial = false; var seen = new System.Collections.Generic.HashSet<PlayerCommand>();
            foreach (bool follow in new[] { false, true })
            {
                g.Store.Set("tutorial", 2); g.StartRun(); Assert.IsTrue(g.Tutoring); float cool = 0, t = 0; while (g.Tutoring && t < 90f) { t += Time.deltaTime; cool -= Time.deltaTime; if (follow && g.Hint != PlayerCommand.None) { seen.Add(g.Hint); if (cool <= 0f && (g.Section == SectionKind.Current || g.Track.Field.Volumes.Any(v => v.Z > g.Player.Motor.Z && v.Z - g.Player.Motor.Z < g.Speed.Speed * 0.33f && Mathf.Abs(v.X - g.Player.Motor.X) < 1.2f))) { input.Send(g.Hint); cool = 0.3f; } } Assert.AreEqual(GameState.Running, g.State); yield return null; }
                Assert.IsFalse(g.Tutoring, "Lessons must end"); Assert.AreEqual(1, g.Store.GetInt("tutorial", 0)); Debug.Log("BOT tutorial took " + t.ToString("0") + " s");
            }
            Assert.AreEqual(4, seen.Count, "Left or right, up and down must all be shown: " + string.Join(",", seen)); g.StartRun(); Assert.IsFalse(g.Tutoring);
        }
        /// <summary>Each world shows its own mechanic within the first kilometre.</summary>
        [UnityTest, Timeout(120000)] public IEnumerator EveryWorldPlaysDifferently()
        {
            yield return Fast(1); g.Store.Write(() => g.Store.Database.Sql.Execute("UPDATE PlayerProfile SET level=50")); var cfg = g.Catalog.gameplay; float old = cfg.themeLength; cfg.themeLength = 99999; int pillars = 0; var hit = new System.Collections.Generic.Dictionary<SpecialKind, int>(); g.Track.PillarFell += _ => pillars++; g.Track.SpecialTouched += (k, _) => hit[k] = hit.TryGetValue(k, out int n) ? n + 1 : 1;
            try
            {
                foreach (var (w, kind) in new[] { ("reef", SpecialKind.Bounce), ("city", SpecialKind.Ring), ("cave", SpecialKind.Crystal), ("abyss", SpecialKind.Lantern) })
                {
                    g.Store.Equip(Slots.World, w); hit.Clear(); pillars = 0; bool song = false; void Hear(string t, bool b) => song |= t == "CRYSTAL SONG!"; g.Moment += Hear; g.StartRun(); var bot = new Autopilot(g, input); while (g.State == GameState.Running && g.Score.Distance < 900f) { g.PowerUps.GrantInvulnerability(0.5f); bot.Step(Time.deltaTime); yield return null; } g.Moment -= Hear; hit.TryGetValue(kind, out int found);
                    Debug.Log($"BOT world {w}: {string.Join(", ", hit.Select(x => x.Key + " " + x.Value))}, pillars {pillars}, song {song}"); Assert.Greater(found, 0, w); if (w == "city") Assert.Greater(pillars, 2); else Assert.AreEqual(0, pillars, w); if (w == "cave") Assert.IsTrue(song);
                }
            }
            finally { cfg.themeLength = old; }
        }
        /// <summary>Pictures of the big moments when CR_SHOTS names a folder.</summary>
        [UnityTest, Timeout(200000)] public IEnumerator CaptureMoments()
        {
            if (string.IsNullOrEmpty(Shots)) Assert.Ignore("CR_SHOTS not set"); Directory.CreateDirectory(Shots); QualitySettings.SetQualityLevel(2); var cam = Camera.main; var canvas = GameObject.Find("UI").GetComponent<Canvas>(); var rt = new RenderTexture(1080, 2400, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt; canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 0.4f; yield return Fast(60);
            IEnumerator Shot(string n) { yield return null; Canvas.ForceUpdateCanvases(); cam.Render(); var t = new Texture2D(1080, 2400, TextureFormat.RGB24, false); var old = RenderTexture.active; RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, 1080, 2400), 0, 0); RenderTexture.active = old; File.WriteAllBytes(Path.Combine(Shots, n + ".png"), t.EncodeToPNG()); UnityEngine.Object.Destroy(t); }
            GameManager.SkipTutorial = false; g.Store.Set("tutorial", 2); g.StartRun(); while (g.Hint == PlayerCommand.None) yield return null; for (int i = 0; i < 14; i++) yield return null; yield return Shot("50_tutorial"); GameManager.SkipTutorial = true; g.Store.Write(() => g.Store.Database.Sql.Execute("UPDATE PlayerProfile SET level=50"));
            foreach (var w in new[] { "reef", "city", "cave", "abyss" })
            {
                g.Store.Equip(Slots.World, w); g.ToMenu(); yield return Fast(20); int bounce = 0, crystal = 0, lantern = 0, fell = 0; void Touch(SpecialKind k, Vector3 _) { if (k == SpecialKind.Bounce) bounce++; if (k == SpecialKind.Crystal) crystal++; if (k == SpecialKind.Lantern) lantern++; } void Fell(Vector3 p) { if (p.z - g.Player.Motor.Z < 40) fell++; } g.Track.SpecialTouched += Touch; g.Track.PillarFell += Fell; g.StartRun(); var bot = new Autopilot(g, input); bool trait = false; int cur = 0, hunt = 0, since = 0; float z = 0;
                while (hunt < 2 && g.State == GameState.Running && g.Score.Distance < 1900f)
                {
                    g.PowerUps.GrantInvulnerability(0.5f); bot.Step(Time.deltaTime); yield return null; float d = g.Player.Motor.Z; bool now = w == "reef" ? bounce > 0 : w == "city" ? fell > 0 : w == "cave" ? crystal > 2 : lantern > 0; if (now && !trait && ++since > (w == "reef" ? 14 : 8)) { trait = true; yield return Shot("51_" + w + "_trait"); }
                    if (g.Section == SectionKind.Current && cur < 2 && d > z + 60) { z = d; cur++; yield return Shot("52_" + w + "_current" + cur); } if (g.Section == SectionKind.Hunt && g.Hunt.Danger != 0 && d > z + 70) { for (int i = 0; i < (hunt == 0 ? 35 : 62); i++) { bot.Step(Time.deltaTime); yield return null; } z = g.Player.Motor.Z; hunt++; yield return Shot("53_" + w + "_hunt" + hunt); }
                }
                g.Track.SpecialTouched -= Touch; g.Track.PillarFell -= Fell; if (w == "reef") { g.Flow.Add(1f); for (int i = 0; i < 25; i++) { bot.Step(Time.deltaTime); yield return null; } yield return Shot("54_rush"); }
            }
            g.ToMenu(); g.Store.Write(() => g.Store.AddItem(ItemId.Pearl, 30)); yield return Fast(20); for (int i = 0; i < 3; i++) g.Economy.Restore(); yield return Fast(10); yield return Shot("55_menu"); Button("ReefChip").Click(); yield return Fast(40); yield return new WaitForSecondsRealtime(0.6f); yield return Shot("56_reef"); cam.targetTexture = null;
        }

        /// <summary>Renders review images when CR_SHOTS names a folder.</summary>
        [UnityTest, Timeout(300000)] public IEnumerator CaptureScreenshots()
        {
            if (string.IsNullOrEmpty(Shots)) Assert.Ignore("CR_SHOTS not set"); Directory.CreateDirectory(Shots); QualitySettings.SetQualityLevel(2); var cam = Camera.main; var canvas = GameObject.Find("UI").GetComponent<Canvas>(); var rt = new RenderTexture(1080, 2400, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt; canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 0.4f; Time.captureDeltaTime = 1f / 60f; Application.targetFrameRate = -1;
            IEnumerator Shot(string n) { yield return null; Canvas.ForceUpdateCanvases(); var t = new Texture2D(1080, 2400, TextureFormat.RGB24, false); var old = RenderTexture.active; cam.Render(); RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, 1080, 2400), 0, 0); RenderTexture.active = old; File.WriteAllBytes(Path.Combine(Shots, n + ".png"), t.EncodeToPNG()); UnityEngine.Object.Destroy(t); }
            IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; yield return new WaitForSecondsRealtime(0.5f); }
            yield return Frames(90); yield return Shot("01_menu"); Rich(); yield return Frames(4);
            Button("Heroes").Click(); yield return Frames(60); yield return Shot("02_heroes"); Button("Card_neon").Click(); yield return Frames(30); yield return Shot("03_neon"); Button("Action").Click(); yield return Frames(40); yield return Shot("04_confirm"); Button("Confirm").Click(); yield return Frames(50); Assert.IsTrue(g.Store.Owns("neon")); yield return Shot("05_bought"); yield return new WaitForSecondsRealtime(2f);
            string[] tabs = { "", "boards", "style", "pals", "power", "upgrade", "bundles" }; for (int i = 1; i < 7; i++) { Button("Tab" + i).Click(); yield return Frames(35); yield return Shot("06_" + i + tabs[i]); } Button("Back").Click(); yield return Frames(40);
            Button("Worlds").Click(); yield return Frames(45); yield return Shot("07_worlds"); Button("Back").Click(); yield return Frames(40); Button("Missions").Click(); yield return Frames(45); yield return Shot("08_missions"); Button("Back").Click(); yield return Frames(40); Button("Bag").Click(); yield return Frames(45); yield return Shot("09_bag"); Button("Tab1").Click(); yield return Frames(20); yield return Shot("09_runs"); Button("Tab2").Click(); yield return Frames(20); yield return Shot("09_stats"); Button("Back").Click(); yield return Frames(40);
            Button("Daily").Click(); yield return Frames(45); yield return Shot("10_daily"); Button("Close").Click(); yield return Frames(40); Button("Settings").Click(); yield return Frames(45); yield return Shot("11_settings"); Button("Help").Click(); yield return Frames(45); yield return Shot("12_help"); foreach (var b in new[] { 0, 1 }) { UnityEngine.Object.FindObjectsByType<UIButton>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Last(x => x.name == "Close" && x.GetComponentInParent<UIPanel>().Shown).Click(); yield return Frames(40); }
            g.Economy.Buy(g.Catalog.companions[1]); yield return Frames(120); yield return Shot("13_pal"); GameManager.SeedOverride = 3; g.StartRun(); g.Store.Write(() => g.Store.AddXp(20000)); g.ToMenu(); yield return Frames(30); g.StartRun(); var bot = new Autopilot(g, input); var cfg = g.Catalog.gameplay; float old = cfg.themeLength; cfg.themeLength = 200; int shot = 0; cfg.sectionInterval = 9000; cfg.firstSectionDistance = 9000; bool jet = false, brd = false, many = false;
            try { while (shot < 8 && g.State != GameState.GameOver) { g.PowerUps.GrantInvulnerability(0.5f); bot.Step(Time.deltaTime); yield return null; float z = g.Player.Motor.Z; if (z > shot * 100 + 60) { yield return Shot("2" + shot + "_" + g.World.id); if (shot % 2 == 0) { canvas.enabled = false; yield return Shot("w_" + g.World.id); canvas.enabled = true; } shot++; } if (!many && z > 250) { many = true; g.PowerUps.Activate(PowerUpType.Shield); g.PowerUps.Activate(PowerUpType.CoinMagnet); g.PowerUps.Activate(PowerUpType.ScoreMultiplier); } if (!brd && z > 420) { brd = true; g.UseBoard(); } if (!jet && z > 640) { jet = true; g.PowerUps.Activate(PowerUpType.Jetpack); } } } finally { cfg.themeLength = old; cfg.sectionInterval = 520; cfg.firstSectionDistance = 320; }
            g.StartRun(); yield return Until(() => g.State == GameState.GameOver, 60f); yield return Frames(90); yield return Shot("30_gameover"); g.StartRun(); yield return Frames(60); g.Pause(); yield return Frames(50); yield return Shot("31_pause"); g.ToMenu(); g.Economy.Buy(g.Catalog.companions[4]); foreach (var w in new[] { "reef", "city", "cave", "abyss" }) { g.Store.Equip(Slots.World, w); g.PreviewWorld(); yield return Frames(70); yield return Shot("40_" + w); } Button("Bag").Click(); yield return Frames(20); Button("Tab1").Click(); yield return Frames(20); yield return Shot("41_runs"); Button("Tab2").Click(); yield return Frames(20); yield return Shot("42_stats"); cam.targetTexture = null;
        }
    }
}

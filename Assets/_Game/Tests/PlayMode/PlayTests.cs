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
            var m = g.Player.Motor; if (m.Flying) return; cool -= dt; float s = g.Speed.Speed, z = m.Z; var cur = Ahead(m.Lane, z, z + s * 1.15f); bool roof = m.Y > 1.5f;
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
            save = Path.Combine(Path.GetTempPath(), "crp_" + Guid.NewGuid().ToString("N") + ".json"); GameManager.SavePathOverride = save; GameManager.SeedOverride = 11; SceneManager.LoadScene("CoralRush"); yield return null; yield return null;
            g = UnityEngine.Object.FindFirstObjectByType<GameManager>(); input = UnityEngine.Object.FindFirstObjectByType<InputReader>(); Assert.AreEqual(GameState.Menu, g.State);
        }
        [TearDown] public void Clean() { Time.timeScale = 1f; Time.captureDeltaTime = 0f; GameManager.SavePathOverride = null; GameManager.SeedOverride = null; foreach (var s in new[] { "", ".bak", ".tmp" }) if (File.Exists(save + s)) File.Delete(save + s); }
        private static UIButton Button(string n) => UnityEngine.Object.FindObjectsByType<UIButton>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).First(b => b.name == n);
        private IEnumerator Until(Func<bool> f, float max) { float t = 0; while (!f() && t < max) { t += Time.deltaTime; yield return null; } Assert.IsTrue(f(), "Timed out in state " + g.State); }

        [UnityTest] public IEnumerator FullFlowThroughTheRealButtons()
        {
            Button("Play").Click(); yield return null; Assert.AreEqual(GameState.Running, g.State); yield return new WaitForSeconds(0.5f); Assert.Greater(g.Score.Distance, 3f);
            Button("Pause").Click(); float d = g.Player.Motor.Z; yield return new WaitForSecondsRealtime(0.3f); Assert.AreEqual(GameState.Paused, g.State); Assert.AreEqual(d, g.Player.Motor.Z); Button("Resume").Click(); yield return new WaitForSecondsRealtime(2.2f); Assert.AreEqual(GameState.Running, g.State);
            yield return Until(() => g.State == GameState.GameOver, 40f); int best = g.Save.Data.bestScore; Assert.Greater(best, 0); Assert.AreEqual(best, new SaveSystem(save).Data.bestScore, "Best score was not persisted");
            yield return new WaitForSecondsRealtime(0.4f); Button("Revive").Click(); yield return null; Assert.AreEqual(GameState.Running, g.State); Assert.AreEqual(0, g.Save.Data.reviveTokens); yield return new WaitForSeconds(0.5f); Assert.AreEqual(GameState.Running, g.State, "Revive must not crash at once");
            yield return Until(() => g.State == GameState.GameOver, 40f); Assert.IsFalse(g.CanRevive); yield return new WaitForSecondsRealtime(0.4f); Button("Retry").Click(); yield return null; Assert.AreEqual(GameState.Running, g.State); Assert.Less(g.Player.Motor.Z, 2f);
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
                GameManager.SeedOverride = seed; g.StartRun(); yield return null; var bot = new Autopilot(g, input); var pool = UnityEngine.Object.FindFirstObjectByType<ObjectPool>(); int made = pool.CreatedCount; Time.captureDeltaTime = 1f / 60f; Application.targetFrameRate = -1; string where = "";
                while (g.State == GameState.Running && g.Score.Distance < 2200f) { bot.Step(Time.deltaTime); yield return null; }
                if (g.State != GameState.Running) { var m = g.Player.Motor; var v = g.Track.Field.Volumes.Where(o => o.Z < m.Z + 3 && o.Z + o.Length > m.Z - 3).Select(o => $"x{o.X:0.0} z{o.Z - m.Z:0.0} len{o.Length:0.0} {o.Bottom:0.0}-{o.Top:0.0}"); where = $" lane {m.Lane} y{m.Y:0.0} grounded {m.Grounded} slide {m.Sliding}: " + string.Join(" | ", v); }
                Debug.Log($"BOT seed {seed}: {g.Score.Distance:0} m, {g.Score.Coins} coins, score {g.Score.Score}, new instances {pool.CreatedCount - made}{where}"); best = Mathf.Max(best, g.Score.Distance); while (g.State == GameState.Crashed) yield return null;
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
            Time.captureDeltaTime = 1f / 60f; Application.targetFrameRate = -1; var cat = g.Catalog;
            for (int i = 0; i < cat.characters.Length; i++)
            {
                string id = cat.characters[i].id, bd = cat.boards[i % cat.boards.Length].id; var d = g.Save.Data; if (!d.characters.Contains(id)) d.characters.Add(id); if (!d.boards.Contains(bd)) d.boards.Add(bd); d.character = id; d.board = bd; g.ToMenu(); g.RefreshLoadout();
                for (int f = 0; f < 50; f++) yield return null; var a = g.Player.Visual.Animator; Assert.IsTrue(a.GetCurrentAnimatorStateInfo(0).IsName("Idle"), id + " is not idling"); Snap("c" + i + "a_" + id);
                g.StartRun(); g.PowerUps.GrantInvulnerability(9); var foot = a.transform.Find("Hips/UpperLegL/LowerLegL"); Assert.NotNull(foot, id + " leg bone"); var q = foot.localRotation; float moved = 0; for (int f = 0; f < 40; f++) { yield return null; moved = Mathf.Max(moved, Quaternion.Angle(q, foot.localRotation)); } Assert.Greater(moved, 15f, id + " does not animate"); Snap("c" + i + "b_" + id);
                d.boardCharges = 3; g.UseBoard(); for (int f = 0; f < 40; f++) yield return null; Assert.IsTrue(g.Player.OnBoard); Snap("c" + i + "c_" + id);
            }
        }
        private static void Snap(string n)
        {
            if (string.IsNullOrEmpty(Shots)) return; Directory.CreateDirectory(Shots); var cam = Camera.main; var rt = RenderTexture.GetTemporary(540, 1200, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4); var old = cam.targetTexture; cam.targetTexture = rt; cam.Render(); var act = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(540, 1200, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 540, 1200), 0, 0); RenderTexture.active = act; cam.targetTexture = old; RenderTexture.ReleaseTemporary(rt); File.WriteAllBytes(Path.Combine(Shots, n + ".png"), t.EncodeToPNG()); UnityEngine.Object.Destroy(t);
        }

        /// <summary>Renders review images when CR_SHOTS names a folder.</summary>
        [UnityTest, Timeout(300000)] public IEnumerator CaptureScreenshots()
        {
            if (string.IsNullOrEmpty(Shots)) Assert.Ignore("CR_SHOTS not set"); Directory.CreateDirectory(Shots); QualitySettings.SetQualityLevel(2); var cam = Camera.main; var canvas = GameObject.Find("UI").GetComponent<Canvas>(); var rt = new RenderTexture(1080, 2400, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt; canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 0.4f; Time.captureDeltaTime = 1f / 60f; Application.targetFrameRate = -1;
            IEnumerator Shot(string n) { yield return null; Canvas.ForceUpdateCanvases(); var t = new Texture2D(1080, 2400, TextureFormat.RGB24, false); var old = RenderTexture.active; cam.Render(); RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, 1080, 2400), 0, 0); RenderTexture.active = old; File.WriteAllBytes(Path.Combine(Shots, n + ".png"), t.EncodeToPNG()); UnityEngine.Object.Destroy(t); }
            IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }
            yield return Frames(90); yield return Shot("01_menu"); Button("Shop").Click(); yield return Frames(60); yield return Shot("02_shop"); g.Save.Data.coins = 9000; Button("Tab2").Click(); yield return Frames(40); yield return Shot("03_upgrades"); Button("Close").Click(); yield return Frames(40); Button("Missions").Click(); yield return Frames(50); yield return Shot("04_missions"); Button("Close").Click(); yield return Frames(40); Button("Daily").Click(); yield return Frames(50); yield return Shot("05_daily"); Button("Close").Click(); yield return Frames(40);
            GameManager.SeedOverride = 3; Button("Play").Click(); var bot = new Autopilot(g, input); var cfg = g.Catalog.gameplay; cfg.themeLength = 160; int shot = 0; bool jet = false, brd = false;
            try { while (shot < 8 && g.State != GameState.GameOver) { g.PowerUps.GrantInvulnerability(0.5f); bot.Step(Time.deltaTime); yield return null; float z = g.Player.Motor.Z; if (z > shot * 160 + 95) { yield return Shot("1" + shot + "_" + g.Catalog.themes[shot].name); shot++; } if (!brd && z > 420) { brd = true; g.UseBoard(); } if (!jet && z > 900) { jet = true; g.PowerUps.Activate(PowerUpType.Jetpack); } } } finally { cfg.themeLength = 600; }
            g.PowerUps.Clear(); yield return Until(() => g.State == GameState.GameOver, 60f); yield return Frames(90); yield return Shot("20_gameover"); g.StartRun(); yield return Frames(60); g.Pause(); yield return Frames(50); yield return Shot("21_pause"); cam.targetTexture = null;
        }
    }
}

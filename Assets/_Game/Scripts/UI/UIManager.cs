using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EndlessRunner
{
    /// <summary>Creates every screen and reacts to game events.</summary>
    public sealed class UIManager : MonoBehaviour
    {
        [SerializeField] private GameManager game;
        [SerializeField] private UITheme theme;
        private UIKit k; private RectTransform safe; private HudView hud; private ShopView shop; private MissionsView missions; private WorldsView worlds; private BagView bag; private DailyView daily; private SettingsView settings; private DialogView dialog; private UIPanel menu, pause, over, banner, toast;
        private TextMeshProUGUI menuCoins, menuGems, menuLevel, menuXp, menuBest, menuWorld, bannerText, bannerShadow, toastText, overTitle, overShadow, overScore, overBest, overCoins, overGems, overDistance, overXp, overLevel, missionCount; private RectTransform menuXpBar, overXpBar, overGoals; private Image avatar; private UIButton revive; private GameObject dailyDot, missionDot;
        private readonly Queue<string> toasts = new Queue<string>(8); private float toastTime, bannerTime, shownScore; private bool resuming;

        private void Start()
        {
            k = new UIKit(theme, () => game.Audio.Play(SoundId.Click)); safe = UIKit.Fill(transform, "Safe"); safe.gameObject.AddComponent<SafeArea>();
            BuildMenu(); hud = new HudView(k, safe, game); BuildPause(); BuildOver(); var pages = UIKit.Fill(safe, "Pages"); var top = UIKit.Fill(safe, "Top"); dialog = new DialogView(k, top, game); shop = new ShopView(k, pages, game, dialog, Toast); missions = new MissionsView(k, pages, game, Toast); worlds = new WorldsView(k, pages, game, Toast); bag = new BagView(k, pages, game, shop.OpenTab); daily = new DailyView(k, pages, game, Toast, RefreshMenu); settings = new SettingsView(k, pages, game); BuildToasts(top);
            foreach (var v in new PageView[] { shop, missions, worlds, bag }) v.Closed += BackToMenu;
            foreach (var p in new[] { menu, hud.Panel, pause, over, shop.Panel, missions.Panel, worlds.Panel, bag.Panel, daily.Panel, settings.Panel, settings.Info, dialog.Panel, banner, toast }) p.Show(false, true);
            game.StateChanged += OnState; game.ThemeChanged += OnTheme; game.Store.Changed += RefreshMenu; game.Store.LevelUp += OnLevel; game.Missions.Completed += OnGoal; game.BackHandler = CloseTop; OnState(game.State);
            if (!game.Store.Persistent) dialog.Tell("STORAGE PROBLEM", "Your progress cannot be saved on this device right now. Free some storage and start the game again."); else if (game.Store.Database.Recovered) Toast("Progress restored from backup");
        }
        private void OnDestroy() { if (game == null) return; game.StateChanged -= OnState; game.ThemeChanged -= OnTheme; if (game.Store != null) { game.Store.Changed -= RefreshMenu; game.Store.LevelUp -= OnLevel; } if (game.Missions != null) game.Missions.Completed -= OnGoal; }
        /// <summary>Android back: closes the topmost dialog or page.</summary>
        private bool CloseTop()
        {
            if (resuming) return true; foreach (var p in new[] { dialog.Panel, settings.Info, settings.Panel, daily.Panel }) if (p.Shown) { p.Show(false); return true; }
            foreach (var v in new PageView[] { shop, missions, worlds, bag }) if (v.Open) { v.Close(); return true; } if (game.State == GameState.GameOver) { game.ToMenu(); return true; } return false;
        }
        private void OnLevel(int l) => Toast("Level " + l + "!  +" + game.Catalog.economy.LevelCoins(l) + " coins  +" + game.Catalog.economy.LevelGems(l) + " gems");
        private void OnGoal(MissionData m) => Toast("Done: " + m.Text);
        private void BackToMenu() { menu.Show(game.State == GameState.Menu); RefreshMenu(); }
        private void Go(PageView v) { menu.Show(false); v.Show(); }
        private void GoShop(int tab) { menu.Show(false); shop.OpenTab(tab); }

        private void BuildMenu()
        {
            menu = k.Layer(safe, "Menu", 0f); var p = menu.transform; var card = UIKit.At(p, "Player", 0, 1, 204, -92, 372, 128); k.Dark(card, 44); var face = UIKit.At(card, "Face", 0, 0.5f, 66, 0, 112, 112); UIKit.Gradient(k.Paint(UIKit.Fill(face, "Bg"), "ui_circle", Color.white), theme.aqua, theme.blue); avatar = k.Paint(UIKit.Fill(face, "Picture", 6, 6, 6, 6), null, Color.white); avatar.preserveAspect = true;
            menuLevel = k.Text(card, "", 38, theme.text, 0, 0.5f, 244, 24, 226, 48, TextAlignmentOptions.Left); menuXpBar = k.Bar(card, theme.gold, 0, 0.5f, 244, -26, 226, 30); menuXp = k.Text(card, "", 22, theme.text, 0, 0.5f, 244, -26, 210, 28);
            menuCoins = k.Pill(p, Currency.Coins, 1, 1, -474, -68, 236); menuGems = k.Pill(p, Currency.Gems, 1, 1, -252, -68, 184); k.Button(p, "Settings", null, "ic_gear", theme.blue, 1, 1, -78, -78, 108, 108, () => settings.Show());
            var logo = UIKit.At(p, "Logo", 0.5f, 1, 0, -350, 940, 330); logo.localRotation = Quaternion.Euler(0, 0, 3f); k.Paint(UIKit.Fill(logo, "Glow", -160, -120, -160, -120), "ui_glow", UIKit.A(theme.blue, 0.55f)); k.Title(logo, "CORAL", 178, Color.white, theme.aqua, 0.5f, 0.5f, 0, 74, 920, 210, out _); k.Title(logo, "RUSH", 178, UITheme.Hex("FFE66B"), theme.orange, 0.5f, 0.5f, 0, -72, 920, 210, out _); var sub = UIKit.At(logo, "Sub", 0.5f, 0, 0, -22, 560, 66); k.Glass(sub, 30, theme.blue, theme.navy, theme.aqua, false, false); k.Text(sub, "ENDLESS UNDERWATER ADVENTURE", 28, theme.text, 0.5f, 0.5f, 0, 0, 520, 44);
            dailyDot = Side(p, "Daily", "Daily", "ic_gift", theme.coral, 0, 92, -640, () => daily.Show()); missionDot = Side(p, "Missions", "Missions", "ic_mission", theme.orange, 0, 92, -830, () => Go(missions)); missionCount = missionDot.GetComponentInChildren<TextMeshProUGUI>(); Side(p, "Upgrades", "Upgrades", "ic_up", theme.green, 1, -92, -640, () => GoShop(ShopView.Upgrades)).SetActive(false); Side(p, "Bundles", "Bundles", "ic_bundle", theme.purple, 1, -92, -830, () => GoShop(ShopView.Bundles)).SetActive(false);
            var bestBox = UIKit.At(p, "Best", 0.5f, 0, 0, 596, 560, 68); k.Dark(bestBox, 34); menuBest = k.Text(bestBox, "", 36, theme.text, 0.5f, 0.5f, 0, 0, 510, 50); k.Button(p, "Play", "PLAY", "ic_play", theme.green, 0.5f, 0, 0, 450, 640, 188, () => { menu.Show(false); game.StartRun(); }, 96).Pulse = true;
            var w = k.Button(p, "WorldChip", "", "ic_globe", theme.navy, 0.5f, 0, 0, 302, 560, 82, () => Go(worlds), 36); menuWorld = w.Label;
            string[] n = { "Shop", "Heroes", "Boards", "Worlds", "Bag" }, ic = { "ic_shop", "ic_user", "ic_board", "ic_globe", "ic_bag" }; Color[] c = { theme.gold, theme.aqua, theme.orange, theme.purple, theme.pink }; System.Action[] act = { () => GoShop(ShopView.Supplies), () => GoShop(ShopView.Heroes), () => GoShop(ShopView.Boards), () => Go(worlds), () => Go(bag) };
            var nav = UIKit.Rect(p, "Nav", Vector2.zero, new Vector2(1, 0), new Vector2(0, 122), new Vector2(-32, 200)); k.Panel(nav); for (int i = 0; i < 5; i++) { float x = (i - 2) * 202f; var b = k.Button(nav, n[i], null, ic[i], c[i], 0.5f, 0.5f, x, 18, 176, 124, act[i]); k.Text(nav, n[i], 30, theme.text, 0.5f, 0, x, 28, 190, 40); }
        }
        /// <summary>Round button at the edge of the menu; returns its notification dot.</summary>
        private GameObject Side(Transform p, string id, string label, string icon, Color c, float ax, float x, float y, System.Action act) { var b = k.Button(p, id, null, icon, c, ax, 1, x, y, 136, 132, act); k.Text(p, label, 30, theme.text, ax, 1, x, y - 92, 170, 40); var d = UIKit.At(b.transform, "Dot", 1, 1, -8, -8, 52, 52); k.Paint(d, "ui_circle", theme.coral); k.Text(d, "!", 34, Color.white, 0.5f, 0.5f, 0, 0, 44, 44); return d.gameObject; }

        private void BuildPause()
        {
            pause = k.Layer(safe, "Pause", 0.66f); var r = k.Modal(pause, 820, 900, "PAUSED"); k.Button(r, "Resume", "RESUME", "ic_play", theme.green, 0.5f, 1, 0, -230, 640, 156, () => { if (!resuming) StartCoroutine(ResumeAfterCountdown()); }, 58); k.Button(r, "Options", "SETTINGS", "ic_gear", theme.blue, 0.5f, 1, 0, -434, 640, 156, () => settings.Show(), 58); k.Button(r, "Quit", "MAIN MENU", "ic_home", theme.coral, 0.5f, 1, 0, -638, 640, 156, game.ToMenu, 58); k.Text(r, "Coins and gems from this run are safe", 32, theme.muted, 0.5f, 0, 0, 80, 700, 46);
        }
        private IEnumerator ResumeAfterCountdown()
        {
            resuming = true; pause.Show(false); hud.Panel.Show(true); for (int i = 3; i > 0; i--) { hud.Countdown(i); game.Audio.Play(SoundId.Click); yield return new WaitForSecondsRealtime(0.55f); if (game.State != GameState.Paused) break; }
            hud.Countdown(0); resuming = false; game.Resume();
        }

        private void BuildOver()
        {
            over = k.Layer(safe, "GameOver", 0.6f); overTitle = k.Title(over.transform, "", 120, UITheme.Hex("FFE66B"), theme.orange, 0.5f, 0.5f, 0, 800, 1000, 150, out overShadow); var r = UIKit.At(over.transform, "Card", 0.5f, 0.5f, 0, -60, 960, 1500); k.Panel(r); over.Slide = r;
            k.Text(r, "SCORE", 42, theme.aqua, 0.5f, 1, 0, -64, 400, 54); overScore = k.Text(r, "0", 138, theme.text, 0.5f, 1, 0, -166, 860, 160); overBest = k.Text(r, "", 38, theme.gold, 0.5f, 1, 0, -270, 760, 50);
            overDistance = Stat(r, 0, -380, k.T.Find("pic_run"), "ic_run", theme.aqua); overCoins = Stat(r, 1, -380, theme.Find("pic_coin"), "ic_coin", theme.gold); overGems = Stat(r, 2, -380, theme.Find("pic_gem"), "ic_gem", theme.pink);
            overLevel = k.Text(r, "", 38, theme.text, 0, 1, 260, -486, 420, 50, TextAlignmentOptions.Left); overXp = k.Text(r, "", 38, theme.gold, 1, 1, -250, -486, 400, 50, TextAlignmentOptions.Right); overXpBar = k.Bar(r, theme.gold, 0.5f, 1, 0, -540, 860, 36); overGoals = UIKit.Rect(r, "Goals", new Vector2(0, 1), Vector2.one, new Vector2(0, -588), new Vector2(-80, 420), new Vector2(0.5f, 1));
            revive = k.Button(r, "Revive", "REVIVE", "ic_heart", theme.orange, 0.5f, 0, 0, 340, 860, 150, () => game.Revive(), 54); k.Button(r, "Home", null, "ic_home", theme.blue, 0.5f, 0, -340, 142, 180, 164, game.ToMenu); k.Button(r, "Retry", "RUN AGAIN", "ic_retry", theme.green, 0.5f, 0, 105, 142, 650, 164, game.StartRun, 60);
        }
        private TextMeshProUGUI Stat(Transform r, int i, float y, Sprite pic, string icon, Color c) { var s = UIKit.At(r, "Stat", 0.5f, 1, (i - 1) * 290, y, 276, 112); k.Dark(s, 34); k.Picture(s, pic, icon, c, 0, 0.5f, 54, 0, 78, 78); return k.Text(s, "0", 44, theme.text, 0.5f, 0.5f, 42, 0, 164, 60); }

        private void BuildToasts(Transform root)
        {
            toast = k.Layer(root, "Toast", 0f); var r = UIKit.At(toast.transform, "Card", 0.5f, 1, 0, -230, 820, 112); k.Glass(r, 44, theme.blue, theme.navy, theme.gold, true, false); k.Icon(r, "ic_star", theme.gold, 0, 0.5f, 66, 0, 66); toastText = k.Text(r, "", 40, theme.text, 0.5f, 0.5f, 38, 0, 660, 66); toast.Slide = r; toast.SlideDistance = -80;
            banner = k.Layer(safe, "Banner", 0f); var h = UIKit.At(banner.transform, "Holder", 0.5f, 0.7f, 0, 0, 1000, 150); bannerText = k.Title(h, "", 104, Color.white, theme.aqua, 0.5f, 0.5f, 0, 0, 1000, 150, out bannerShadow); banner.Slide = h;
        }
        private void Toast(string s) { if (toasts.Count < 6) toasts.Enqueue(s); }
        private void OnTheme(ThemeConfig t) { if (game.State != GameState.Running) return; bannerText.text = bannerShadow.text = t.displayName.ToUpperInvariant(); banner.Show(true); bannerTime = 1.8f; }

        private void OnState(GameState s)
        {
            menu.Show(s == GameState.Menu); hud.Panel.Show(s == GameState.Running || s == GameState.Crashed || s == GameState.Paused && resuming); pause.Show(s == GameState.Paused && !resuming); over.Show(s == GameState.GameOver); if (s == GameState.Running) hud.Begin();
            if (s != GameState.Running) { banner.Show(false); bannerTime = 0f; }
            if (s != GameState.Menu) { shop.Panel.Show(false); missions.Panel.Show(false); worlds.Panel.Show(false); bag.Panel.Show(false); daily.Panel.Show(false); game.View.SheetOpen = false; }
            if (s != GameState.Paused) { settings.Panel.Show(false); settings.Info.Show(false); }
            if (s == GameState.Menu) RefreshMenu(); if (s == GameState.GameOver) ShowSummary();
        }
        private void ShowSummary()
        {
            var st = game.Store; overTitle.text = overShadow.text = game.NewBest ? "NEW RECORD!" : "GREAT RUN!"; shownScore = 0f; overScore.text = "0"; overBest.text = "Best  " + st.BestScore.ToString("N0"); overDistance.text = ((int)game.Score.Distance).ToString("N0") + " m"; overCoins.text = "+" + game.Score.Coins.ToString("N0"); overGems.text = "+" + game.Score.Gems.ToString("N0");
            overLevel.text = "Level " + st.Level; overXp.text = "+" + game.RunXp.ToString("N0") + " XP"; UIKit.SetBar(overXpBar, (float)st.Xp / game.Catalog.economy.XpForNext(st.Level)); UIKit.Clear(overGoals); var l = game.Missions.Daily;
            for (int i = 0; i < Mathf.Min(3, l.Count); i++) { var g = l[i]; var r = UIKit.Row(overGoals, "Goal", i * 136, 122); k.Paint(UIKit.Fill(r, "Bg"), "ui_round", UIKit.A(theme.navy, 0.85f), false, 1.5f); k.Icon(r, g.Done ? "ic_check" : MissionsView.IconOf(g.Data.stat), g.Done ? theme.green : theme.aqua, 0, 0.5f, 62, 0, 66); k.Text(r, g.Data.Text, 36, theme.text, 0, 1, 420, -36, 600, 50, TextAlignmentOptions.Left); UIKit.SetBar(k.Bar(r, theme.gold, 0, 0, 420, 32, 600, 28), (float)g.Progress / g.Data.target); k.Text(r, g.Progress.ToString("N0") + "/" + g.Data.target.ToString("N0"), 30, theme.muted, 1, 0.5f, -76, 0, 134, 50); }
            revive.gameObject.SetActive(game.CanRevive); revive.Label.text = "REVIVE  (" + game.ReviveCost + " of " + st.Quantity(ItemId.Revive) + ")";
        }
        private void RefreshMenu()
        {
            if (game.State != GameState.Menu) return; var s = game.Store; menuCoins.text = s.Coins.ToString("N0"); menuGems.text = s.Gems.ToString("N0"); menuLevel.text = "Level " + s.Level; int need = game.Catalog.economy.XpForNext(s.Level); menuXp.text = s.Xp.ToString("N0") + " / " + need.ToString("N0"); UIKit.SetBar(menuXpBar, (float)s.Xp / need); var c = game.Catalog.Character(s.Equipped(Slots.Character)); avatar.sprite = c.portrait; avatar.enabled = c.portrait != null;
            menuBest.text = s.BestScore > 0 ? "Best score  " + s.BestScore.ToString("N0") : "Swipe, jump and slide!"; menuWorld.text = game.World != null ? game.World.displayName : ""; dailyDot.SetActive(game.Economy.DailyReady); int n = game.Missions.Claimable; missionDot.SetActive(n > 0); missionCount.text = n.ToString();
            if (shop != null && shop.Open) shop.Refresh();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime; hud.Tick(dt);
            if (over.Shown && shownScore < game.Score.Score) { shownScore = Mathf.Min(game.Score.Score, shownScore + Mathf.Max(60f, game.Score.Score) * dt / 0.9f); overScore.text = ((int)shownScore).ToString("N0"); }
            if (bannerTime > 0f && (bannerTime -= dt) <= 0f) banner.Show(false);
            if (toastTime > 0f) { if ((toastTime -= dt) <= 0f) toast.Show(false); } else if (toasts.Count > 0 && !toast.gameObject.activeSelf) { toast.SetHome(new Vector2(0, game.State == GameState.Running ? -330 : -230)); toastText.text = toasts.Dequeue(); toast.Show(true); toastTime = 1.7f; }
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EndlessRunner
{
    /// <summary>Creates every screen from the design system and reacts to game events.</summary>
    public sealed class UIManager : MonoBehaviour
    {
        [SerializeField] private GameManager game;
        [SerializeField] private UITheme theme;
        private UIKit k; private RectTransform safe; private HudView hud; private ShopView shop; private UIPanel menu, pause, over, missions, daily, settings, banner, toast;
        private TextMeshProUGUI menuCoins, menuTokens, bannerText, bannerShadow, toastText, overTitle, overScore, overBest, overCoins, overDistance, reviveLabel, bestLabel, dailyTitle, shopCoins; private UIButton revive, claim; private GameObject dailyDot;
        private readonly TextMeshProUGUI[] goalText = new TextMeshProUGUI[6]; private readonly RectTransform[] goalBar = new RectTransform[6]; private RectTransform achievements; private readonly Image[] dayCards = new Image[7];
        private readonly Queue<string> toasts = new Queue<string>(8); private float toastTime, bannerTime, shownScore; private bool resuming; private readonly List<(UIGradient g, int i)> qualityButtons = new List<(UIGradient, int)>();

        private void Start()
        {
            k = new UIKit(theme, () => game.Audio.Play(SoundId.Click)); safe = UIKit.Fill(transform, "Safe"); safe.gameObject.AddComponent<SafeArea>();
            BuildMenu(); hud = new HudView(k, safe, game); BuildPause(); BuildOver(); shop = new ShopView(k, safe, game); shop.Closed += () => { menu.Show(true); RefreshMenu(); }; BuildCurrency(); BuildMissions(); BuildDaily(); BuildSettings(); BuildToasts();
            foreach (var p in new[] { menu, hud.Panel, pause, over, shop.Panel, missions, daily, settings, banner, toast }) p.Show(false, true);
            game.StateChanged += OnState; game.ThemeChanged += OnTheme; game.Save.Changed += RefreshMenu;
            game.Missions.MissionCompleted += m => Toast("Mission complete!  +" + m.reward); game.Missions.AchievementCompleted += m => Toast("Achievement!  +" + m.reward); game.Missions.SetCompleted += m => Toast("Score multiplier x" + m);
            OnState(game.State);
        }
        private void OnDestroy() { if (game == null) return; game.StateChanged -= OnState; game.ThemeChanged -= OnTheme; if (game.Save != null) game.Save.Changed -= RefreshMenu; }

        private void BuildMenu()
        {
            menu = k.Panel(safe, "Menu", 0f); var p = menu.transform; menuCoins = k.Pill(p, "ic_coin", theme.gold, 0, 1, 168, -84, 270); menuTokens = k.Pill(p, "ic_heart", theme.coral, 0, 1, 420, -84, 190); k.Button(p, "Settings", null, "ic_gear", theme.purple, 1, 1, -88, -88, 116, 116, () => settings.Show(true));
            var logo = UIKit.At(p, "Logo", 0.5f, 1, 0, -300, 900, 300); logo.localRotation = Quaternion.Euler(0, 0, 3f); Logo(logo, "CORAL", 172, 66, theme.gold, theme.coral); Logo(logo, "RUSH", 172, -84, Color.white, theme.cyan);
            bestLabel = k.Text(p, "", 40, Color.white, 0.5f, 0, 0, 640, 700, 56);
            k.Button(p, "Play", "PLAY", "ic_play", theme.coral, 0.5f, 0, 0, 480, 620, 196, () => { menu.Show(false); game.StartRun(); }, 92).Pulse = true;
            string[] n = { "Shop", "Upgrades", "Missions", "Daily" }, ic = { "ic_shop", "ic_up", "ic_mission", "ic_gift" }; Color[] c = { theme.turquoise, theme.purple, theme.orange, theme.gold };
            for (int i = 0; i < 4; i++)
            {
                int q = i; float x = (i - 1.5f) * 236f; var b = k.Button(p, n[i], null, ic[i], c[i], 0.5f, 0, x, 236, 188, 168, () => { if (q == 0) { menu.Show(false); shop.Open(0); } else if (q == 1) { menu.Show(false); shop.Open(2); } else if (q == 2) { RefreshMissions(); missions.Show(true); } else { RefreshDaily(); daily.Show(true); } });
                k.Text(p, n[i], 36, Color.white, 0.5f, 0, x, 116, 220, 48); if (i == 3) { var d = UIKit.At(b.transform, "Dot", 1, 1, -12, -12, 46, 46); k.Paint(d, "ui_circle", theme.coral); dailyDot = d.gameObject; }
            }
        }
        private void Logo(Transform p, string s, float size, float y, Color a, Color b)
        {
            var back = k.Text(p, s, size, theme.purpleDeep, 0.5f, 0.5f, 6, y - 12, 900, 200); back.fontStyle = FontStyles.Bold | FontStyles.Italic; back.characterSpacing = 2; var t = k.Text(p, s, size, Color.white, 0.5f, 0.5f, 0, y, 900, 200); t.fontStyle = FontStyles.Bold | FontStyles.Italic; t.characterSpacing = 2; t.enableVertexGradient = true; t.colorGradient = new VertexGradient(a, a, b, b);
        }
        /// <summary>Balance shown above the shop, where the menu is hidden.</summary>
        private void BuildCurrency() => shopCoins = k.Pill(shop.Panel.transform, "ic_coin", theme.gold, 0, 1, 168, -84, 270);

        private RectTransform Modal(UIPanel p, float w, float h, string title) { var r = UIKit.At(p.transform, "Card", 0.5f, 0.5f, 0, 0, w, h); k.Card(r, theme.card); p.Slide = r; k.Text(r, title, 68, theme.ink, 0.5f, 1, 0, -92, w - 260, 90); return r; }
        private void CloseButton(RectTransform r, UIPanel p) => k.Button(r, "Close", null, "ic_close", theme.coral, 1, 1, -80, -84, 104, 104, () => p.Show(false));

        private void BuildPause()
        {
            pause = k.Panel(safe, "Pause", 0.62f); var r = Modal(pause, 800, 860, "PAUSED"); k.Button(r, "Resume", "RESUME", "ic_play", theme.turquoise, 0.5f, 1, 0, -270, 600, 150, () => { if (!resuming) StartCoroutine(ResumeAfterCountdown()); }, 58);
            k.Button(r, "Options", "SETTINGS", "ic_gear", theme.purple, 0.5f, 1, 0, -460, 600, 150, () => settings.Show(true), 58); k.Button(r, "Quit", "MAIN MENU", "ic_home", theme.coral, 0.5f, 1, 0, -650, 600, 150, game.ToMenu, 58);
        }
        private IEnumerator ResumeAfterCountdown()
        {
            resuming = true; pause.Show(false); hud.Panel.Show(true); for (int i = 3; i > 0; i--) { hud.Countdown(i); game.Audio.Play(SoundId.Click); yield return new WaitForSecondsRealtime(0.55f); if (game.State != GameState.Paused) break; }
            hud.Countdown(0); resuming = false; game.Resume();
        }

        private void BuildOver()
        {
            over = k.Panel(safe, "GameOver", 0.5f); var r = Modal(over, 920, 1420, ""); overTitle = r.GetComponentInChildren<TextMeshProUGUI>(); var hero = UIKit.At(r, "Hero", 0.5f, 1, 0, -300, 800, 280); UIKit.Gradient(k.Paint(UIKit.Fill(hero, "Bg"), "ui_round", Color.white), theme.purple, theme.purpleDeep);
            k.Text(hero, "SCORE", 40, theme.gold, 0.5f, 1, 0, -48, 400, 50); overScore = k.Text(hero, "0", 124, Color.white, 0.5f, 0.5f, 0, -6, 740, 140); overBest = k.Text(hero, "", 38, new Color(1, 1, 1, 0.8f), 0.5f, 0, 0, 42, 700, 50);
            overCoins = Stat(r, -205, "ic_coin", theme.gold); overDistance = Stat(r, 205, "ic_run", theme.turquoise); for (int i = 0; i < 3; i++) Goal(r, i, -650 - i * 112, 800);
            revive = k.Button(r, "Revive", "REVIVE", "ic_heart", theme.orange, 0.5f, 0, 0, 340, 800, 150, () => game.Revive(), 56); reviveLabel = revive.transform.Find("Label").GetComponent<TextMeshProUGUI>();
            k.Button(r, "Home", null, "ic_home", theme.purple, 0.5f, 0, -310, 150, 180, 160, game.ToMenu); k.Button(r, "Retry", "RUN AGAIN", "ic_retry", theme.coral, 0.5f, 0, 105, 150, 590, 160, game.StartRun, 60);
        }
        private TextMeshProUGUI Stat(Transform r, float x, string icon, Color c) { var s = UIKit.At(r, "Stat", 0.5f, 1, x, -520, 390, 116); k.Paint(UIKit.Fill(s, "Bg"), "ui_round", theme.cardAlt); k.Icon(s, icon, c, 0, 0.5f, 66, 0, 70); return k.Text(s, "0", 50, theme.ink, 0.5f, 0.5f, 40, 0, 250, 70); }
        private void Goal(Transform r, int i, float y, float w) { var g = UIKit.At(r, "Goal", 0.5f, 1, 0, y, w, 98); goalText[i] = k.Text(g, "", 33, theme.ink, 0.5f, 1, 0, -26, w, 46, TextAlignmentOptions.Left); goalBar[i] = k.Bar(g, theme.turquoise, 0.5f, 0, 0, 20, w, 26); }

        private void BuildMissions()
        {
            missions = k.Panel(safe, "Missions", 0.62f); var r = Modal(missions, 940, 1500, "MISSIONS"); CloseButton(r, missions); k.Text(r, "Finish all three to raise your score multiplier", 32, theme.muted, 0.5f, 1, 0, -172, 800, 44); for (int i = 3; i < 6; i++) Goal(r, i, -262 - (i - 3) * 122, 820);
            k.Text(r, "ACHIEVEMENTS", 46, theme.ink, 0.5f, 1, 0, -640, 800, 60); k.Scroll(r, 50, 50, 50, 700, out achievements);
        }
        private void SetGoal(int slot, int m) { var d = game.Missions.Mission(m); int v = game.Missions.Progress(m); goalText[slot].text = d.Text + "   <color=#6E668F>" + v.ToString("N0") + "/" + d.target.ToString("N0") + "</color>   <color=#D9791B>+" + d.reward + "</color>"; UIKit.SetBar(goalBar[slot], (float)v / d.target); }
        private void RefreshMissions()
        {
            for (int i = 0; i < 3; i++) SetGoal(i + 3, i); for (int i = achievements.childCount - 1; i >= 0; i--) Destroy(achievements.GetChild(i).gameObject); var list = game.Catalog.achievements;
            for (int i = 0; i < list.Length; i++)
            {
                int v = game.Missions.AchievementValue(i); bool done = v >= list[i].target; var a = UIKit.Rect(achievements, "A", new Vector2(0, 1), Vector2.one, new Vector2(0, -i * 132), new Vector2(0, 118), new Vector2(0.5f, 1)); k.Paint(UIKit.Fill(a, "Bg"), "ui_round", theme.cardAlt); k.Icon(a, "ic_trophy", done ? theme.gold : new Color(0.7f, 0.67f, 0.8f), 0, 0.5f, 70, 0, 74);
                k.Text(a, list[i].Text, 34, theme.ink, 0, 0.5f, 390, 20, 500, 48, TextAlignmentOptions.Left); UIKit.SetBar(k.Bar(a, theme.gold, 0, 0.5f, 390, -30, 500, 20), (float)v / list[i].target); k.Text(a, done ? "DONE" : "+" + list[i].reward, 34, done ? theme.teal : theme.muted, 1, 0.5f, -90, 0, 150, 50);
            }
            achievements.sizeDelta = new Vector2(0, list.Length * 132);
        }

        private void BuildDaily()
        {
            daily = k.Panel(safe, "Daily", 0.62f); var r = Modal(daily, 940, 1180, "DAILY REWARD"); CloseButton(r, daily); dailyTitle = k.Text(r, "", 34, theme.muted, 0.5f, 1, 0, -176, 800, 48);
            for (int i = 0; i < 7; i++)
            {
                bool big = i == 6; int col = i % 3, row = i / 3; var c = UIKit.At(r, "Day", 0.5f, 1, big ? 0 : (col - 1) * 278, -324 - row * 232, big ? 820 : 260, 214); dayCards[i] = k.Paint(UIKit.Fill(c, "Bg"), "ui_round", theme.cardAlt); k.Text(c, "Day " + (i + 1), 32, theme.muted, 0.5f, 1, 0, -34, 200, 42); k.Icon(c, "ic_coin", theme.gold, 0.5f, 0.5f, big ? -90 : 0, 4, 82); if (big) k.Icon(c, "ic_heart", theme.coral, 0.5f, 0.5f, 90, 4, 78);
                k.Text(c, game.Catalog.dailyRewards[i].ToString("N0") + (big ? " + revive" : ""), 38, theme.ink, 0.5f, 0, 0, 34, big ? 500 : 220, 48);
            }
            claim = k.Button(r, "Claim", "CLAIM", "ic_gift", theme.turquoise, 0.5f, 0, 0, 110, 560, 140, () => { int c = game.Shop.ClaimDaily(); if (c > 0) { game.Audio.Play(SoundId.Reward); Toast("Daily reward  +" + c); } RefreshDaily(); RefreshMenu(); }, 56);
        }
        private void RefreshDaily()
        {
            bool ready = game.Shop.DailyReady; int day = ready ? game.Shop.DailyIndex : (game.Save.Data.dailyStreak + 6) % 7; dailyTitle.text = ready ? "Come back every day for bigger rewards" : "Claimed. See you tomorrow!"; for (int i = 0; i < 7; i++) dayCards[i].color = i == day && ready ? Color.Lerp(theme.gold, Color.white, 0.45f) : i < day || i == day ? Color.Lerp(theme.turquoise, Color.white, 0.65f) : theme.cardAlt; claim.Interactable = ready; claim.GetComponentInChildren<UIGradient>().enabled = ready;
        }

        private void BuildSettings()
        {
            settings = k.Panel(safe, "Settings", 0.62f); var r = Modal(settings, 860, 1040, "SETTINGS"); CloseButton(r, settings); Volume(r, "ic_music", "Music", -240, () => game.Save.Data.musicVolume, v => game.Save.Data.musicVolume = v); Volume(r, "ic_sound", "Sounds", -390, () => game.Save.Data.sfxVolume, v => game.Save.Data.sfxVolume = v);
            UIButton mute = null; mute = k.Button(r, "Mute", game.Save.Data.muted ? "SOUND OFF" : "SOUND ON", "ic_sound", theme.turquoise, 0.5f, 1, 0, -550, 700, 124, () => { game.Save.Data.muted = !game.Save.Data.muted; mute.transform.Find("Label").GetComponent<TextMeshProUGUI>().text = game.Save.Data.muted ? "SOUND OFF" : "SOUND ON"; Apply(); }, 46);
            k.Text(r, "Graphics", 42, theme.ink, 0.5f, 1, 0, -680, 600, 54); string[] n = { "LOW", "MEDIUM", "HIGH" }; for (int i = 0; i < 3; i++) { int q = i; var b = k.Button(r, n[i], n[i], null, theme.purple, 0.5f, 1, (i - 1) * 244, -780, 226, 116, () => { game.Save.Data.quality = q; Apply(); MarkQuality(); }, 38); qualityButtons.Add((b.GetComponentInChildren<UIGradient>(), i)); }
            MarkQuality(); k.Text(r, "Swipe to move, jump and slide.  Double tap for hoverboard.", 32, theme.muted, 0.5f, 0, 0, 84, 740, 90);
        }
        private void MarkQuality() { foreach (var (g, i) in qualityButtons) { var c = i == game.Save.Data.quality ? theme.purple : Color.Lerp(theme.muted, Color.white, 0.45f); g.top = Color.Lerp(c, Color.white, 0.2f); g.bottom = c; g.GetComponent<Graphic>().SetVerticesDirty(); } }
        private void Volume(Transform r, string icon, string label, float y, System.Func<float> get, System.Action<float> set)
        {
            k.Icon(r, icon, theme.purple, 0, 1, 110, y, 72); k.Text(r, label, 38, theme.ink, 0, 1, 250, y, 190, 50, TextAlignmentOptions.Left); var bar = UIKit.At(r, "Slider", 1, 1, -250, y, 400, 64); k.Paint(bar, null, new Color(1, 1, 1, 0.004f), true); k.Paint(UIKit.Rect(bar, "Bg", new Vector2(0, 0.5f), new Vector2(1, 0.5f), Vector2.zero, new Vector2(0, 26)), "ui_round", theme.cardAlt * 0.92f, false, 3.4f);
            var area = UIKit.Fill(bar, "FillArea"); var fill = UIKit.Rect(area, "Fill", new Vector2(0, 0.5f), new Vector2(1, 0.5f), Vector2.zero, new Vector2(0, 26)); k.Paint(fill, "ui_round", theme.turquoise, false, 3.4f); var ha = UIKit.Fill(bar, "HandleArea"); var h = UIKit.Rect(ha, "Handle", Vector2.zero, new Vector2(0, 1), Vector2.zero, new Vector2(64, 0)); var hi = k.Paint(h, "ui_circle", theme.purple, true); hi.preserveAspect = true;
            var s = bar.gameObject.AddComponent<Slider>(); s.transition = Selectable.Transition.None; s.fillRect = fill; s.handleRect = h; s.targetGraphic = hi; s.SetValueWithoutNotify(get()); s.onValueChanged.AddListener(v => { set(v); game.ApplySettings(); });
        }
        private void Apply() { game.ApplySettings(); game.Save.Save(); }

        private void BuildToasts()
        {
            toast = k.Panel(safe, "Toast", 0f); toast.GetComponent<CanvasGroup>().ignoreParentGroups = true; var r = UIKit.At(toast.transform, "Card", 0.5f, 1, 0, -400, 780, 116); k.Card(r, theme.card, 0.85f, false); k.Icon(r, "ic_star", theme.gold, 0, 0.5f, 70, 0, 70); toastText = k.Text(r, "", 40, theme.ink, 0.5f, 0.5f, 40, 0, 620, 70); toast.Slide = r; toast.SlideDistance = -80;
            banner = k.Panel(safe, "Banner", 0f); bannerText = k.Text(banner.transform, "", 92, Color.white, 0.5f, 0.68f, 0, 0, 980, 130); bannerText.characterSpacing = 6; var under = Instantiate(bannerText, banner.transform); under.color = new Color(0.14f, 0.09f, 0.3f, 0.55f); under.rectTransform.anchoredPosition = new Vector2(4, -7); under.transform.SetAsFirstSibling(); bannerShadow = under; banner.Slide = bannerText.rectTransform;
        }
        private void Toast(string s) => toasts.Enqueue(s);
        private void OnTheme(ThemeConfig t) { if (game.State != GameState.Running) return; bannerText.text = bannerShadow.text = t.displayName.ToUpperInvariant(); banner.Show(true); bannerTime = 1.8f; }

        private void OnState(GameState s)
        {
            menu.Show(s == GameState.Menu); hud.Panel.Show(s == GameState.Running || s == GameState.Crashed || s == GameState.Paused && resuming); pause.Show(s == GameState.Paused); over.Show(s == GameState.GameOver);
            if (s != GameState.Running) { banner.Show(false); bannerTime = 0f; }
            if (s != GameState.Menu) { shop.Panel.Show(false); missions.Show(false); daily.Show(false); }
            if (s == GameState.Menu) RefreshMenu();
            if (s != GameState.GameOver) return;
            overTitle.text = game.NewBest ? "NEW RECORD!" : "GREAT RUN!"; shownScore = 0f; overBest.text = "Best  " + game.Save.Data.bestScore.ToString("N0"); overCoins.text = "+" + game.Score.Coins.ToString("N0"); overDistance.text = ((int)game.Score.Distance).ToString("N0") + " m"; for (int i = 0; i < 3; i++) SetGoal(i, i);
            reviveLabel.text = "REVIVE  (" + game.ReviveCost + " of " + game.Save.Data.reviveTokens + ")"; revive.gameObject.SetActive(game.CanRevive);
        }
        private void RefreshMenu() { var d = game.Save.Data; menuCoins.text = shopCoins.text = d.coins.ToString("N0"); menuTokens.text = d.reviveTokens.ToString(); bestLabel.text = d.bestScore > 0 ? "Best score  " + d.bestScore.ToString("N0") : "Swipe, jump and slide!"; dailyDot.SetActive(game.Shop.DailyReady); }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime; hud.Tick(dt);
            if (over.Shown && shownScore < game.Score.Score) { shownScore = Mathf.Min(game.Score.Score, shownScore + Mathf.Max(60f, game.Score.Score) * dt / 0.9f); overScore.text = ((int)shownScore).ToString("N0"); }
            if (bannerTime > 0f && (bannerTime -= dt) <= 0f) banner.Show(false);
            if (toastTime > 0f) { if ((toastTime -= dt) <= 0f) toast.Show(false); } else if (toasts.Count > 0 && !toast.gameObject.activeSelf) { toastText.text = toasts.Dequeue(); toast.Show(true); toastTime = 1.7f; }
        }
    }
}

using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EndlessRunner
{
    /// <summary>Daily and weekly missions and lifetime achievements, with single and combined claiming.</summary>
    public sealed class MissionsView : PageView
    {
        private const float RowH = 206f; private readonly RectTransform content; private readonly Action<int> mark; private readonly TextMeshProUGUI hint; private readonly UIButton all; private readonly Action<string> toast; private int tab;
        public MissionsView(UIKit k, Transform root, GameManager g, Action<string> say) : base(k, root, g, "Missions", "MISSIONS", true)
        {
            toast = say; mark = k.Tabs(Panel.transform, new[] { "Daily", "Weekly", "Achievements" }, 222, 1020, 104, i => { tab = i; content.anchoredPosition = Vector2.zero; Refresh(); }, 40);
            hint = k.Text(Panel.transform, "", 32, T.muted, 0.5f, 1, 0, -310, 980, 46); k.Scroll(Panel.transform, 30, 210, 30, 350, out content); all = k.Button(Panel.transform, "ClaimAll", "CLAIM ALL", "ic_gift", T.green, 0.5f, 0, 0, 110, 620, 148, ClaimAll, 54);
        }
        private IReadOnlyList<Goal> List => tab == 0 ? Game.Missions.Daily : tab == 1 ? Game.Missions.Weekly : Game.Missions.Achievements;
        public override void Show() { Game.Missions.Roll(); base.Show(); }
        public override void Refresh()
        {
            base.Refresh(); mark(tab); UIKit.Clear(content); var l = List; int ready = 0; var left = Game.Missions.DailyResetIn; hint.text = tab == 0 ? "New missions in " + (int)left.TotalHours + " h " + left.Minutes + " min" : tab == 1 ? "New missions every Monday" : "Goals for your whole journey";
            if (tab < 2) hint.text += "    Score multiplier x" + Game.Missions.Multiplier + ", next in " + (MissionManager.StarsPerMultiplier - Game.Store.Stars % MissionManager.StarsPerMultiplier);
            for (int i = 0; i < l.Count; i++) { if (l[i].CanClaim) ready++; Row(l[i], i); } content.sizeDelta = new Vector2(0, l.Count * RowH + 10); all.gameObject.SetActive(true); K.Set(all, ready > 0 ? "CLAIM ALL (" + ready + ")" : "KEEP SWIMMING", T.green, ready > 0);
        }
        public static string IconOf(StatType s) => s switch { StatType.Coins => "ic_coin", StatType.Gems => "ic_gem", StatType.Jumps => "ic_up", StatType.Slides => "ic_motion", StatType.PowerUps => "ic_bolt", StatType.BoardsUsed => "ic_board", StatType.Runs => "ic_play", StatType.LaneSwitches => "ic_retry", StatType.CleanDistance => "ic_shield", StatType.Combo => "ic_star", StatType.CloseCalls => "ic_bolt", StatType.Rings => "ic_range", StatType.Pearls => "ic_star", StatType.Escapes => "ic_shield", StatType.Flows => "ic_x2", _ => "ic_run" };
        private void Row(Goal g, int i)
        {
            var r = UIKit.Row(content, "Goal_" + g.Data.id, i * RowH + 6, RowH - 16); r.sizeDelta = new Vector2(-16, RowH - 16); K.Glass(r, 34, T.cardTop, T.cardBottom, g.CanClaim ? T.gold : UIKit.A(T.line, 0.5f)); var b = UIKit.At(r, "Badge", 0, 0.5f, 92, 0, 132, 132); UIKit.Gradient(K.Paint(UIKit.Fill(b, "Bg"), "ui_round", Color.white, false, 1.4f), g.Done ? T.gold : T.blue, g.Done ? T.orange : T.navy); K.Icon(b, tab == 2 ? "ic_trophy" : IconOf(g.Data.stat), Color.white, 0.5f, 0.5f, 0, 0, 82);
            K.Text(r, g.Data.Text, 38, T.text, 0, 1, 442, -46, 530, 52, TextAlignmentOptions.Left); UIKit.SetBar(K.Bar(r, T.gold, 0, 0.5f, 442, -8, 530, 40), (float)g.Progress / g.Data.target); K.Text(r, g.Progress.ToString("N0") + " / " + g.Data.target.ToString("N0"), 27, T.text, 0, 0.5f, 442, -8, 500, 36);
            float x = 200; if (g.Data.reward > 0) x = Reward(r, Currency.Coins, g.Data.reward, x); if (g.Data.gems > 0) x = Reward(r, Currency.Gems, g.Data.gems, x); K.Text(r, "+" + g.Data.xp + " XP", 30, T.aqua, 0, 0, x + 60, 38, 130, 40, TextAlignmentOptions.Left);
            if (g.Claimed) { K.Icon(r, "ic_check", T.green, 1, 0.5f, -130, 0, 90); return; }
            var c = K.Button(r, "Claim", g.CanClaim ? "CLAIM" : "GO", null, T.green, 1, 0.5f, -130, 0, 216, 112, () => { if (g.CanClaim) Claim(g); else Close(); }, 38); if (!g.CanClaim) K.Tint(c, T.blue);
        }
        private float Reward(Transform r, Currency c, int n, float x) { K.CoinIcon(r, c, 0, 0, x, 38, 46); K.Text(r, n.ToString("N0"), 30, T.text, 0, 0, x + 80, 38, 104, 40, TextAlignmentOptions.Left); return x + 150; }
        private void Claim(Goal g) { var r = Game.Missions.Claim(g); if (r == PurchaseResult.Success) { Game.Audio.Play(SoundId.Reward); Haptics.Pulse(25, 110); toast("+" + g.Data.reward.ToString("N0") + " coins" + (g.Data.gems > 0 ? "  +" + g.Data.gems + " gems" : "")); } else toast(ShopView.Explain(r)); Refresh(); }
        private void ClaimAll()
        {
            int coins = 0, gems = 0; foreach (var g in List) if (g.CanClaim && Game.Missions.Claim(g) == PurchaseResult.Success) { coins += g.Data.reward; gems += g.Data.gems; }
            if (coins + gems > 0) { Game.Audio.Play(SoundId.Reward); toast("+" + coins.ToString("N0") + " coins" + (gems > 0 ? "  +" + gems + " gems" : "")); } Refresh();
        }
    }

    /// <summary>World selection with unlock levels.</summary>
    public sealed class WorldsView : PageView
    {
        private readonly RectTransform content; private readonly Action<string> toast;
        public WorldsView(UIKit k, Transform root, GameManager g, Action<string> say) : base(k, root, g, "Worlds", "WORLDS", true) { toast = say; k.Text(Panel.transform, "Choose where your run begins. It continues through every open world.", 32, T.muted, 0.5f, 1, 0, -186, 980, 46); k.Scroll(Panel.transform, 30, 30, 30, 226, out content); }
        public override void Refresh()
        {
            base.Refresh(); UIKit.Clear(content); var w = Game.Catalog.themes; for (int i = 0; i < w.Length; i++) Card(w[i], i); content.sizeDelta = new Vector2(0, w.Length * 446f + 20);
        }
        private void Card(ThemeConfig w, int i)
        {
            bool open = Game.Economy.IsUnlocked(w), on = Game.Store.Equipped(Slots.World) == w.id; var r = UIKit.Row(content, "World_" + w.id, i * 446f + 16, 418); r.sizeDelta = new Vector2(-56, 418); var line = on ? T.gold : open ? T.line : T.grey; K.Glass(r, 44, w.skyHorizon, T.cardBottom, line, on);
            if (w.portrait != null) { var m = UIKit.Fill(r, "Mask", 8, 8, 8, 8); K.Paint(m, "ui_round", Color.white, false, 1.2f); m.gameObject.AddComponent<Mask>().showMaskGraphic = false; var pic = UIKit.Fill(m, "Picture"); var im = K.Paint(pic, null, open ? Color.white : new Color(0.32f, 0.38f, 0.5f)); im.sprite = w.portrait; var f = pic.gameObject.AddComponent<AspectRatioFitter>(); f.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; f.aspectRatio = w.portrait.rect.width / w.portrait.rect.height; K.Paint(UIKit.Rect(m, "Fade", Vector2.zero, new Vector2(1, 0.62f), Vector2.zero, Vector2.zero), "ui_fade", UIKit.A(T.deep, 0.92f)).transform.localScale = new Vector3(1, 1, 1); }
            K.Text(r, w.displayName, 60, T.text, 0, 0, 330, 124, 580, 76, TextAlignmentOptions.Left); K.Text(r, w.traitText, 32, T.muted, 0, 0, 330, 62, 580, 46, TextAlignmentOptions.Left); if (!open) K.Icon(r, "ic_lock", T.text, 0.5f, 0.66f, 0, 0, 120);
            var b = K.Button(r, "Select", on ? "SELECTED" : open ? "SELECT" : "LEVEL " + w.unlockLevel, null, T.blue, 1, 0, -178, 92, 300, 118, () => { if (Game.Economy.SelectWorld(w) == PurchaseResult.Success) { Game.PreviewWorld(); toast(w.displayName + " selected"); Refresh(); } }, 42); K.Set(b, b.Label.text, on ? T.green : T.blue, open && !on);
        }
    }

    /// <summary>Three tabs: what the player owns and wears, the latest runs, and lifetime statistics.</summary>
    public sealed class BagView : PageView
    {
        private readonly RectTransform content; private readonly Action<int> shop; private readonly Action<int> mark; private int tab;
        public BagView(UIKit k, Transform root, GameManager g, Action<int> openShop) : base(k, root, g, "Bag", "MY BAG", true)
        {
            shop = openShop; mark = k.Tabs(Panel.transform, new[] { "Equipment", "Runs", "Statistics" }, 222, 1020, 104, i => { tab = i; content.anchoredPosition = Vector2.zero; Refresh(); }, 38); k.Scroll(Panel.transform, 30, 30, 30, 300, out content);
        }
        public override void Show() { tab = 0; Game.Missions.Flush(); base.Show(); }
        public override void Refresh()
        {
            base.Refresh(); mark(tab); UIKit.Clear(content); float y = 0; if (tab == 0) Equipment(ref y); else if (tab == 1) Runs(ref y); else Statistics(ref y); content.sizeDelta = new Vector2(0, y + 30);
        }
        private void Equipment(ref float y)
        {
            var c = Game.Catalog; var s = Game.Store; var pal = c.Companion(s.Equipped(Slots.Companion)); Head("EQUIPPED", ref y);
            var worn = new (ShopItem i, string icon, Color col, int tab)[] { (c.Character(s.Equipped(Slots.Character)), "ic_user", T.aqua, ShopView.Heroes), (c.Board(s.Equipped(Slots.Board)), "ic_board", T.orange, ShopView.Boards), (c.Skin(s.Equipped(Slots.Skin)), "ic_shirt", T.pink, ShopView.Style), (c.Trail(s.Equipped(Slots.Trail)), "ic_trail", T.aqua, ShopView.Style), (pal, "ic_plus", T.muted, ShopView.Pals) };
            for (int i = 0; i < worn.Length; i++) { int t = worn[i].tab; var w = worn[i].i; Tile((i - 2f) * 203f, y, 194, w == null ? null : w.portrait, worn[i].icon, worn[i].col, w == null ? "Add a pal" : w.displayName, () => shop(t)); } y += 290;
            Head("SUPPLIES", ref y); int n = c.consumables.Length; for (int i = 0; i < n; i++) Tile((i - (n - 1) * 0.5f) * 334f, y, 316, c.consumables[i].portrait, c.consumables[i].icon, c.consumables[i].color, c.consumables[i].displayName + "  x" + s.Quantity(c.consumables[i].id), () => shop(ShopView.Supplies)); y += 290;
            Head("RECENT ACTIVITY", ref y); foreach (var r in s.Database.Sql.Query("SELECT type, currency, amount FROM Transactions WHERE type<>'archive' ORDER BY created_at DESC, rowid DESC LIMIT 20")) { long a = Convert.ToInt64(r[2]); Line(Label((string)r[0]), (a > 0 ? "+" : "") + a.ToString("N0") + " " + r[1], ref y, a > 0 ? T.green : T.coral); }
        }
        private void Runs(ref float y)
        {
            var runs = Game.Store.RecentRuns(30); if (runs.Count == 0) { Empty("Your runs will appear here. Time for the first one!", ref y); return; }
            Head("LATEST SCORES", ref y); var plate = UIKit.Row(content, "Chart", y, 330); plate.sizeDelta = new Vector2(-12, 330); K.Card(plate, false); int n = Mathf.Min(12, runs.Count), top = 1; for (int i = 0; i < n; i++) top = Mathf.Max(top, runs[i].Score);
            // Oldest on the left, so that the newest run is on the right.
            for (int i = 0; i < n; i++) { var r = runs[n - 1 - i]; bool best = r.Score == top; float h = Mathf.Max(14f, 210f * r.Score / top), x = (i - (n - 1) * 0.5f) * 80f; var bar = UIKit.Rect(plate, "Bar", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(x, 24), new Vector2(50, h), new Vector2(0.5f, 0)); UIKit.Gradient(K.Paint(bar, "ui_soft", Color.white, false, 1.6f), best ? T.gold : T.aqua, best ? T.orange : T.blue); if (best || i == n - 1) K.Text(plate, r.Score.ToString("N0"), 26, best ? T.gold : T.text, 0.5f, 0, x, h + 44, 120, 34); } y += 350;
            Head("LAST " + runs.Count + (runs.Count == 1 ? " RUN" : " RUNS"), ref y);
            foreach (var r in runs)
            {
                var row = UIKit.Row(content, "Run", y, 128); row.sizeDelta = new Vector2(-12, 128); K.Paint(UIKit.Fill(row, "Bg"), "ui_round", UIKit.A(T.navy, 0.8f), false, 1.5f); K.Text(row, r.Score.ToString("N0"), 50, T.text, 0, 1, 220, -42, 380, 60, TextAlignmentOptions.Left); K.Text(row, r.Ended.ToString("d MMM, HH:mm") + "   " + (r.World == null ? "" : Game.Catalog.themes[Game.Catalog.WorldIndex(r.World)].displayName), 28, T.muted, 0, 0, 290, 32, 520, 40, TextAlignmentOptions.Left);
                K.Text(row, r.Distance.ToString("N0") + " m", 38, T.aqua, 1, 1, -150, -40, 260, 50, TextAlignmentOptions.Right); K.Text(row, "+" + r.Coins.ToString("N0") + " coins" + (r.Gems > 0 ? "   +" + r.Gems + " gems" : ""), 28, T.gold, 1, 0, -210, 32, 380, 40, TextAlignmentOptions.Right); y += 138;
            }
        }
        private void Statistics(ref float y)
        {
            var s = Game.Store; var c = Game.Catalog; long runs = s.Stat(StatType.Runs); Head("RECORDS", ref y); Line("Best score", s.BestScore.ToString("N0"), ref y, T.gold); Line("Longest run", s.BestDistance.ToString("N0") + " m", ref y, T.gold); Line("Longest clean swim", s.Stat(StatType.CleanDistance).ToString("N0") + " m", ref y); Line("Most coins in a row", s.Stat(StatType.Combo).ToString("N0"), ref y); y += 16;
            Head("YOUR JOURNEY", ref y); Line("Level", s.Level.ToString(), ref y); Line("Runs", runs.ToString("N0"), ref y); Line("Total distance", s.TotalDistance.ToString("N0") + " m", ref y); if (runs > 0) Line("Average distance", (s.TotalDistance / runs).ToString("N0") + " m", ref y); Line("Coins collected", s.Stat(StatType.Coins).ToString("N0"), ref y); Line("Gems found", s.Stat(StatType.Gems).ToString("N0"), ref y); Line("Pearls found", s.Stat(StatType.Pearls).ToString("N0"), ref y); y += 16;
            Head("SKILL", ref y); Line("Close calls", s.Stat(StatType.CloseCalls).ToString("N0"), ref y); Line("Rings", s.Stat(StatType.Rings).ToString("N0"), ref y); Line("Ocean Rushes", s.Stat(StatType.Flows).ToString("N0"), ref y); Line("Escapes from the shark", s.Stat(StatType.Escapes).ToString("N0"), ref y); y += 16; Head("MOVES", ref y); Line("Jumps", s.Stat(StatType.Jumps).ToString("N0"), ref y); Line("Slides", s.Stat(StatType.Slides).ToString("N0"), ref y); Line("Lane changes", s.Stat(StatType.LaneSwitches).ToString("N0"), ref y); Line("Power-ups", s.Stat(StatType.PowerUps).ToString("N0"), ref y); Line("Hoverboards", s.Stat(StatType.BoardsUsed).ToString("N0"), ref y); y += 16;
            Head("COLLECTION", ref y); float y2 = y; void Own(string n, ShopItem[] l) { int h = 0; foreach (var i in l) if (Game.Economy.Owns(i)) h++; Line(n, h + " of " + l.Length, ref y2, h == l.Length ? T.gold : (Color?)null); } Own("Heroes", c.characters); Own("Boards", c.boards); Own("Outfits", c.skins); Own("Trails", c.trails); Own("Pals", c.companions); y = y2; int done = 0; foreach (var a in Game.Missions.Achievements) if (a.Done) done++; Line("Achievements", done + " of " + Game.Missions.Achievements.Count, ref y);
        }
        private static string Label(string t) => t switch { "purchase" => "Shop purchase", "upgrade" => "Upgrade", "bundle" => "Bundle contents", "run_reward" => "Run reward", "level_reward" => "Level reward", "daily" => "Daily reward", "reef" => "Reef restored", "mission" => "Mission reward", "achievement" => "Achievement reward", "import" => "Earlier version", _ => "Welcome gift" };
        private void Empty(string s, ref float y) { K.Icon(content, "ic_run", T.aqua, 0.5f, 1, 0, -200, 160); K.Text(content, s, 40, T.muted, 0.5f, 1, 0, -340, 860, 60); y += 420; }
        private void Head(string s, ref float y) { var r = UIKit.Row(content, "Head", y + 10, 60); K.Text(r, s, 40, T.gold, 0, 0.5f, 330, 0, 620, 56, TextAlignmentOptions.Left); y += 76; }
        private void Line(string a, string b, ref float y, Color? c = null) { var r = UIKit.Row(content, "Line", y, 70); r.sizeDelta = new Vector2(-12, 70); K.Paint(UIKit.Fill(r, "Bg"), "ui_round", UIKit.A(T.navy, 0.75f), false, 1.9f); K.Text(r, a, 34, T.muted, 0, 0.5f, 280, 0, 500, 50, TextAlignmentOptions.Left); K.Text(r, b, 36, c ?? T.text, 1, 0.5f, -240, 0, 430, 50, TextAlignmentOptions.Right); y += 78; }
        private void Tile(float x, float y, float w, Sprite pic, string icon, Color c, string label, Action act) { var r = UIKit.At(content, "Tile", 0.5f, 1, x, -y - 134, w, 262); K.Card(r); K.Picture(r, pic, icon, c, 0.5f, 1, 0, -106, 176, 176); K.Text(r, label, 30, T.text, 0.5f, 0, 0, 34, w - 24, 44); var b = r.gameObject.AddComponent<UIButton>(); b.Clicked += () => { Game.Audio.Play(SoundId.Click); Close(); act(); }; }
    }

    /// <summary>Seven day reward calendar.</summary>
    public sealed class DailyView
    {
        private readonly UIKit k; private readonly GameManager game; private readonly Action<string> toast; public readonly UIPanel Panel; private readonly TextMeshProUGUI hint; private readonly UIButton claim; private readonly RectTransform grid; private readonly Action done;
        public DailyView(UIKit kit, Transform root, GameManager g, Action<string> say, Action changed)
        {
            k = kit; game = g; toast = say; done = changed; Panel = k.Layer(root, "Daily", 0.72f); var r = k.Modal(Panel, 980, 1240, "DAILY REWARDS", () => Panel.Show(false)); hint = k.Text(r, "", 34, k.T.muted, 0.5f, 1, 0, -116, 860, 48); grid = UIKit.Fill(r, "Grid", 30, 200, 30, 160); claim = k.Button(r, "Claim", "CLAIM", "ic_gift", k.T.green, 0.5f, 0, 0, 116, 580, 144, Claim, 54);
        }
        public void Show() { Refresh(); Panel.Show(true); }
        private void Refresh()
        {
            UIKit.Clear(grid); bool ready = game.Economy.DailyReady; int day = game.Economy.DailyIndex; var d = game.Catalog.economy.daily; hint.text = ready ? "Come back every day. Day " + game.Economy.NextStreak + " of your streak" : "Claimed. See you tomorrow!";
            for (int i = 0; i < d.Length; i++)
            {
                bool big = i == 6, now = i == day && ready, got = i < day || i == day && !ready; var c = UIKit.At(grid, "Day" + (i + 1), 0.5f, 1, big ? 0 : (i % 3 - 1) * 302, -138 - i / 3 * 286, big ? 890 : 286, 268); k.Glass(c, 34, now ? k.T.blue : k.T.cardTop, k.T.cardBottom, now ? k.T.gold : UIKit.A(k.T.line, 0.45f), now); k.Text(c, "Day " + (i + 1), 32, now ? k.T.gold : k.T.muted, 0.5f, 1, 0, -34, 200, 44);
                int kinds = (d[i].coins > 0 ? 1 : 0) + (d[i].gems > 0 ? 1 : 0) + (d[i].itemCount > 0 ? 1 : 0), q = 0; void Put(Sprite pic, string icon, Color col, string n) { float x = (q++ - (kinds - 1) * 0.5f) * 270f; k.Picture(c, pic, icon, col, 0.5f, 0.5f, x, 6, 136, 136); k.Text(c, n, 38, k.T.text, 0.5f, 0, x, 38, 250, 50); }
                if (d[i].coins > 0) Put(k.T.Find("pic_coin"), "ic_coin", k.T.gold, d[i].coins.ToString("N0")); if (d[i].gems > 0) Put(k.T.Find("pic_gem"), "ic_gem", k.T.pink, d[i].gems + " gems"); if (d[i].itemCount > 0) { var it = game.Catalog.Consumable(d[i].itemId); Put(it.portrait, it.icon, it.color, it.displayName + " x" + d[i].itemCount); }
                if (got) k.Icon(c, "ic_check", k.T.green, 1, 1, -44, -42, 58);
            }
            k.Set(claim, ready ? "CLAIM" : "CLAIMED", k.T.green, ready);
        }
        private void Claim() { var r = game.Economy.ClaimDaily(out var d); if (r == PurchaseResult.Success) { game.Audio.Play(SoundId.Reward); Haptics.Pulse(30, 120); toast("Daily reward collected"); } else toast(ShopView.Explain(r)); Refresh(); done(); }
    }

    /// <summary>Sound, comfort and graphics options, plus help, privacy and credits.</summary>
    public sealed class SettingsView
    {
        private readonly UIKit k; private readonly GameManager game; public readonly UIPanel Panel, Info; private readonly TextMeshProUGUI infoTitle, infoText; private readonly RectTransform infoContent; private readonly Action<int> markQuality; private readonly List<Action> sync = new List<Action>();
        public const string Help = "<color=#35D9F5>MOVE</color>\nSwipe left or right to change lanes, up to swim over low coral and down to slide under gates.\n\n<color=#35D9F5>HOVERBOARD</color>\nDouble tap or press the board button. For 30 seconds it saves you from one crash.\n\n<color=#35D9F5>POWER-UPS</color>\nMagnet pulls in coins. Jetpack lifts you above everything. Spring boots jump higher. Double score doubles your points. Shield absorbs one crash. Boost makes you fast and unstoppable. Taking the same one again restarts its timer.\n\n<color=#35D9F5>OCEAN CURRENT</color>\nThe current carries you off the ground. Swipe up and down to change depth and swim through the rings. All rings in a row give a bonus.\n\n<color=#35D9F5>OCEAN RUSH</color>\nDodge at the last moment, swim through rings and collect long coin streaks to fill the meter. When it is full, your score doubles and coins come to you.\n\n<color=#35D9F5>THE FOUR WORLDS</color>\nReef: bubbles throw you high. City: pillars fall onto the road, and their shadow shows where. Cave: three crystals turn the obstacles ahead into coins. Abyss: lanterns push back the darkness.\n\n<color=#35D9F5>PEARLS</color>\nPearls lie in the riskier lanes. Spend them in My Reef to bring the reef back to life, chapter by chapter.\n\n<color=#35D9F5>THE SHARK</color>\nDuring a hunt, lanes light up in red before the shark strikes. One lane is always safe. Bumping into something from the side makes you stumble and the shark comes closer. Stumble again too soon and the run is over.\n\n<color=#35D9F5>PROGRESS</color>\nEvery run gives coins, gems and experience. New levels open new worlds. Every three claimed missions raise your score multiplier for good. Your runs and statistics are in the bag.\n\n<color=#35D9F5>HEROES AND PALS</color>\nEach hero has a small talent, shown in the shop. A pal from the shop swims beside you. Pals are only for company and do not change the game.";
        public const string Privacy = "Coral Rush works completely offline.\n\nThe game does not collect, send or sell any data. There are no accounts, no advertisements, no in-app purchases with real money and no analytics. If you share a score, Android shows its own share menu and you decide where the text goes.\n\nYour progress is stored only on this device, in the private storage of the app. It may be part of your own Android backup if you have turned that on. Removing the app removes your progress.\n\nThe only device permission that the game uses is vibration.";
        public const string Credits = "<color=#FFC62E>CORAL RUSH</color>\nAn original endless underwater adventure\n\n<color=#35D9F5>Studio</color>\nMuhammad Younis\n\n<color=#35D9F5>3D models, animation, music, sounds and icons</color>\nMade for this game\n\n<color=#35D9F5>Engine</color>\nMade with Unity. Unity is a trademark of Unity Technologies.\n\n<color=#35D9F5>Font</color>\nInter by The Inter Project Authors, SIL Open Font License 1.1";

        public SettingsView(UIKit kit, Transform root, GameManager g)
        {
            k = kit; game = g; var t = k.T; Panel = k.Layer(root, "Settings", 0.72f); var r = k.Modal(Panel, 940, 1420, "SETTINGS", () => { game.Store.Flush(); Panel.Show(false); });
            Slider(r, "ic_music", "Music", 170, "music", 0.7f); Slider(r, "ic_sound", "Sounds", 290, "sfx", 1f); Toggle(r, "Mute", "ic_close", "Mute everything", 410, "muted", false); Toggle(r, "Haptics", "ic_vibrate", "Vibration", 530, "haptics", true); Toggle(r, "Motion", "ic_motion", "Reduced motion", 650, "reduced_motion", false);
            k.Icon(r, "ic_quality", t.aqua, 0, 1, 104, -780, 66); k.Text(r, "Graphics", 42, t.text, 0, 1, 330, -780, 340, 56, TextAlignmentOptions.Left); markQuality = k.Tabs(r, new[] { "Low", "Medium", "High" }, 890, 820, 110, i => { game.Store.Set("quality", i); Apply(); markQuality(i); }, 42);
            k.Button(r, "Help", "HOW TO PLAY", null, t.blue, 0.5f, 0, -200, 380, 380, 124, () => Tell("HOW TO PLAY", Help), 42); UIButton again = null; again = k.Button(r, "Tutorial", "TUTORIAL", null, t.orange, 0.5f, 0, 200, 380, 380, 124, () => { game.Store.Set("tutorial", 2); game.Store.Flush(); k.Set(again, "ON NEXT RUN", t.green, false); }, 42); sync.Add(() => { bool set = game.Store.GetInt("tutorial", 1) == 2; k.Set(again, set ? "ON NEXT RUN" : "TUTORIAL", t.orange, !set); }); k.Button(r, "Privacy", "PRIVACY", null, t.purple, 0.5f, 0, -200, 236, 380, 116, () => Tell("PRIVACY", Privacy), 42); k.Button(r, "Credits", "CREDITS", null, t.purple, 0.5f, 0, 200, 236, 380, 116, () => Tell("CREDITS", Credits), 42);
            k.Text(r, "Version " + Application.version, 30, t.muted, 0.5f, 0, 0, 96, 700, 44);
            Info = k.Layer(root, "Info", 0.72f); var c = k.Modal(Info, 940, 1360, "INFO", () => Info.Show(false)); infoTitle = c.Find("Ribbon/Title").GetComponent<TextMeshProUGUI>(); k.Scroll(c, 60, 50, 60, 120, out infoContent); infoText = k.Text(infoContent, "", 38, t.text, 0.5f, 1, 0, 0, 800, 100, TextAlignmentOptions.TopLeft, true); infoText.enableAutoSizing = false; infoText.fontSize = 38; infoText.fontStyle = FontStyles.Normal; infoText.rectTransform.pivot = new Vector2(0.5f, 1);
        }
        public void Show() { foreach (var s in sync) s(); markQuality(game.Store.GetInt("quality", 1)); Panel.Show(true); }
        private void Tell(string title, string text) { infoTitle.text = title; infoText.text = text; float h = infoText.GetPreferredValues(text, 800, 0).y + 30; infoText.rectTransform.sizeDelta = new Vector2(800, h); infoContent.sizeDelta = new Vector2(0, h); infoContent.anchoredPosition = Vector2.zero; Info.Show(true); }
        private void Apply() { game.ApplySettings(); game.Store.Flush(); }

        private void Toggle(Transform r, string id, string icon, string label, float y, string key, bool fallback)
        {
            var t = k.T; k.Icon(r, icon, t.aqua, 0, 1, 104, -y, 62); k.Text(r, label, 42, t.text, 0, 1, 370, -y, 420, 56, TextAlignmentOptions.Left); UIButton b = null; void Sync() { bool on = game.Store.GetBool(key, fallback); b.Label.text = on ? "ON" : "OFF"; k.Tint(b, on ? t.green : t.grey); } b = k.Button(r, id, "ON", null, t.green, 1, 1, -166, -y, 210, 96, () => { game.Store.Set(key, !game.Store.GetBool(key, fallback)); Apply(); Sync(); Haptics.Pulse(30, 120); }, 42); sync.Add(Sync);
        }
        private void Slider(Transform r, string icon, string label, float y, string key, float fallback)
        {
            var t = k.T; k.Icon(r, icon, t.aqua, 0, 1, 104, -y, 66); k.Text(r, label, 42, t.text, 0, 1, 270, -y, 220, 56, TextAlignmentOptions.Left); var bar = UIKit.At(r, "Slider_" + key, 1, 1, -290, -y, 460, 76); k.Paint(bar, null, new Color(1, 1, 1, 0.004f), true); k.Paint(UIKit.Rect(bar, "Bg", new Vector2(0, 0.5f), new Vector2(1, 0.5f), Vector2.zero, new Vector2(0, 30)), "ui_round", t.deep, false, 2.9f);
            var area = UIKit.Fill(bar, "FillArea", 0, 23, 0, 23); var fill = UIKit.Fill(area, "Fill"); k.Paint(fill, "ui_round", t.aqua, false, 2.9f); var h = UIKit.Rect(UIKit.Fill(bar, "HandleArea"), "Handle", Vector2.zero, new Vector2(0, 1), Vector2.zero, new Vector2(70, 0)); var hi = k.Paint(h, "ui_circle", t.text, true); hi.preserveAspect = true;
            var s = bar.gameObject.AddComponent<Slider>(); s.transition = Selectable.Transition.None; s.fillRect = fill; s.handleRect = h; s.targetGraphic = hi; s.onValueChanged.AddListener(v => { game.Store.Set(key, v); game.ApplySettings(); }); sync.Add(() => s.SetValueWithoutNotify(game.Store.GetFloat(key, fallback)));
        }
    }
}

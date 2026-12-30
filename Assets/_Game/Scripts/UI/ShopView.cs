using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EndlessRunner
{
    /// <summary>Shop with seven tabs. Selecting a card previews it on the live runner; the bar below shows details and the action.</summary>
    public sealed class ShopView : PageView
    {
        public const int Heroes = 0, Boards = 1, Style = 2, Pals = 3, Supplies = 4, Upgrades = 5, Bundles = 6;
        private static readonly string[] Names = { "Heroes", "Boards", "Style", "Pals", "Power", "Upgrade", "Bundles" };
        private const float CardH = 396f;
        private sealed class Entry { public string Id, Name, Info, Icon; public Color Color; public Sprite Picture; public Rarity Rarity; public ShopItem Item; public UpgradeData Up; public Image Frame, Halo; }
        private readonly DialogView dialog; private readonly Action<string> toast; private readonly RectTransform content; private readonly Action<int> mark; private readonly TextMeshProUGUI name, info, rarity; private readonly Image chip; private readonly UIButton action; private readonly Image priceCoin, priceGem; private readonly List<Entry> entries = new List<Entry>(); private int tab; private Entry chosen;

        public ShopView(UIKit k, Transform root, GameManager g, DialogView d, Action<string> say) : base(k, root, g, "Shop", "SHOP", false)
        {
            dialog = d; toast = say; var stage = UIKit.Rect(Panel.transform, "Stage", new Vector2(0, 0.62f), Vector2.one, new Vector2(0, -80), new Vector2(0, -160)); k.Paint(stage, null, new Color(1, 1, 1, 0.004f), true); stage.gameObject.AddComponent<DragArea>().Dragged += x => g.Player.Spin(-x * 420f); stage.SetAsFirstSibling();
            var sheet = UIKit.Rect(Panel.transform, "Sheet", Vector2.zero, new Vector2(1f, 0.62f), Vector2.zero, Vector2.zero); sheet.offsetMin = new Vector2(16, 16); sheet.offsetMax = new Vector2(-16, 0); k.Panel(sheet); Panel.Slide = sheet; Panel.SlideDistance = 500f;
            name = k.Text(sheet, "", 54, T.text, 0, 1, 330, -66, 560, 66, TextAlignmentOptions.Left); var c = UIKit.At(sheet, "Rarity", 0, 1, 140, -124, 190, 44); chip = k.Paint(UIKit.Fill(c, "Bg"), "ui_round", T.line, false, 2f); rarity = k.Text(c, "", 26, T.deep, 0.5f, 0.5f, 0, 0, 170, 34); info = k.Text(sheet, "", 32, T.muted, 0, 1, 330, -182, 570, 60, TextAlignmentOptions.Left, true); info.fontStyle = FontStyles.Normal;
            action = k.Button(sheet, "Action", "EQUIP", null, T.green, 1, 1, -206, -118, 352, 128, Act, 48); priceCoin = k.CoinIcon(action.transform, Currency.Coins, 0, 0.5f, 62, 0, 72); priceGem = k.CoinIcon(action.transform, Currency.Gems, 0, 0.5f, 62, 0, 72);
            mark = k.Tabs(sheet, Names, 276, 1000, 92, i => OpenTab(i), 27); k.Scroll(sheet, 24, 26, 24, 338, out content);
        }

        /// <summary>Opens one tab.</summary>
        public void OpenTab(int index)
        {
            bool fresh = !Panel.Shown; tab = index; mark(index); chosen = null; Game.EndPreview(); Game.View.SheetOpen = true; if (fresh) Show(); Build(); content.anchoredPosition = Vector2.zero; Choose(Default());
        }
        public static int TabOf(ShopItem i) => i switch { CharacterData _ => Heroes, HoverboardData _ => Boards, SkinData _ => Style, TrailData _ => Style, CompanionData _ => Pals, ConsumableData _ => Supplies, _ => Bundles };
        /// <summary>Opens the tab of an item with that item selected and in view.</summary>
        public void OpenItem(ShopItem i) { OpenTab(TabOf(i)); int n = entries.FindIndex(e => e.Item == i); if (n < 0) return; content.anchoredPosition = new Vector2(0, n / 3 * (CardH + 18)); Choose(entries[n]); }
        public override void Close() { if (!Panel.Shown) return; Game.View.SheetOpen = false; Game.EndPreview(); base.Close(); }
        private Entry Default() { foreach (var e in entries) if (e.Item != null && Game.Economy.IsEquipped(e.Item)) return e; return entries.Count > 0 ? entries[0] : null; }

        private void Build(bool fresh = true)
        {
            UIKit.Clear(content); entries.Clear(); var c = Game.Catalog;
            if (tab == Heroes) foreach (var x in c.characters) Add(x, "ic_user", x.accent, x.perkText);
            if (tab == Boards) foreach (var x in c.boards) Add(x, "ic_board", x.trail, x.tagline);
            if (tab == Style) { foreach (var x in c.skins) Add(x, "ic_shirt", x.accent, x.tagline); foreach (var x in c.trails) Add(x, "ic_trail", x.colorA, x.tagline); }
            if (tab == Pals) foreach (var x in c.companions) Add(x, "ic_star", x.accent, x.tagline);
            if (tab == Supplies) foreach (var x in c.consumables) Add(x, x.icon, x.color, x.tagline);
            if (tab == Upgrades) foreach (var u in c.upgrades) entries.Add(new Entry { Id = u.id, Name = u.displayName, Info = u.description, Icon = u.icon, Color = u.color, Picture = T.Find("pic_" + u.id), Up = u });
            if (tab == Bundles) foreach (var x in c.bundles) Add(x, x.icon, x.color, x.tagline);
            for (int i = 0; i < entries.Count; i++) Card(entries[i], i, fresh); content.sizeDelta = new Vector2(0, (entries.Count + 2) / 3 * (CardH + 18) + 10);
        }
        private void Add(ShopItem i, string icon, Color col, string text) => entries.Add(new Entry { Id = i.id, Name = i.displayName, Info = text, Icon = icon, Color = col, Picture = i.portrait, Rarity = i.rarity, Item = i });

        private void Card(Entry e, int n, bool pop)
        {
            bool shut = e.Item != null && !Game.Economy.Owns(e.Item) && !Game.Economy.IsUnlocked(e.Item);
            var r = UIKit.At(content, "Card_" + e.Id, 0.5f, 1, (n % 3 - 1) * 334f, -n / 3 * (CardH + 18) - CardH * 0.5f - 10, 318, CardH); var tone = e.Up != null ? e.Color : T.Of(e.Rarity); e.Halo = K.Paint(UIKit.Fill(r, "Selected", -28, -28, -28, -28), "ui_halo", T.gold, false, 0.88f);
            e.Frame = K.Glass(r, 34, Color.Lerp(tone, T.cardBottom, 0.5f), T.cardBottom, UIKit.A(tone, 0.75f)); var glow = UIKit.At(r, "Glow", 0.5f, 0.62f, 0, 0, 380, 380); K.Paint(glow, "ui_glow", UIKit.A(Color.Lerp(tone, Color.white, 0.3f), 0.5f)); K.Picture(r, e.Picture, e.Icon, e.Color, 0.5f, 1, 0, -146, 268, 268).color = shut && e.Picture != null ? new Color(0.45f, 0.5f, 0.62f) : e.Picture != null ? Color.white : e.Color; if (shut) K.Icon(r, "ic_lock", T.text, 1, 1, -48, -48, 58); if (pop) r.gameObject.AddComponent<UIPop>().Delay = Mathf.Min(n, 9) * 0.035f;
            var foot = UIKit.Rect(r, "Foot", Vector2.zero, new Vector2(1, 0), new Vector2(0, 62), new Vector2(-14, 110)); K.Paint(foot, "ui_round", UIKit.A(T.deep, 0.62f), false, 1.5f); K.Text(foot, e.Name, 32, T.text, 0.5f, 1, 0, -28, 280, 44); Status(foot, e);
            var b = r.gameObject.AddComponent<UIButton>(); b.Clicked += () => { Game.Audio.Play(SoundId.Click); Choose(e); };
        }
        private void Status(Transform f, Entry e)
        {
            if (e.Up != null)
            {
                int lv = Game.Economy.LevelOf(e.Up), max = e.Up.Levels; for (int i = 0; i < max; i++) K.Paint(UIKit.At(f, "Pip", 0.5f, 0, (i - (max - 1) * 0.5f) * 40f, 34, 34, 18), "ui_soft", i < lv ? T.gold : UIKit.A(T.muted, 0.3f), false, 2.4f); return;
            }
            var it = e.Item; if (Game.Economy.IsEquipped(it)) { K.Text(f, "EQUIPPED", 28, T.green, 0.5f, 0, -16, 34, 220, 40); K.Icon(f, "ic_check", T.green, 0.5f, 0, 102, 34, 34); return; }
            if (Game.Economy.Owns(it)) { K.Text(f, "OWNED", 28, T.aqua, 0.5f, 0, 0, 34, 260, 40); return; }
            if (!Game.Economy.IsUnlocked(it)) { K.Text(f, "LEVEL " + it.unlockLevel, 28, T.gold, 0.5f, 0, 0, 34, 260, 40); return; }
            if (it is ConsumableData) K.Text(f, "x" + Game.Store.Quantity(it.id), 28, T.aqua, 0, 0, 52, 34, 80, 40); float x = it is ConsumableData ? 44 : 0; K.CoinIcon(f, it.currency, 0.5f, 0, x - 60, 34, 44); K.Text(f, it.price.ToString("N0"), 32, Game.Economy.CanAfford(it) ? T.text : T.coral, 0.5f, 0, x + 28, 34, 130, 40);
        }

        private void Choose(Entry e)
        {
            chosen = e; if (e == null) return; foreach (var x in entries) { x.Halo.enabled = x == e; x.Frame.color = x == e ? T.gold : UIKit.A(x.Up != null ? x.Color : T.Of(x.Rarity), 0.75f); }
            name.text = e.Name; chip.color = e.Up != null ? T.gold : T.Of(e.Rarity); rarity.text = e.Up != null ? "LEVEL " + Game.Economy.LevelOf(e.Up) + "/" + e.Up.Levels : e.Rarity.ToString().ToUpperInvariant(); info.text = e.Info; if (e.Item != null && EconomyService.SlotOf(e.Item) != null) Game.Preview(e.Item);
            bool coin = false, gem = false;
            if (e.Up != null)
            {
                int lv = Game.Economy.LevelOf(e.Up), cost = e.Up.CostFrom(lv); string u = " " + e.Up.unit, now = e.Up.Value(lv).ToString("0.#"); info.text = e.Info + "\n<color=#35D9F5>" + (cost < 0 ? now + u + " (max)" : now + u + "  to  <color=#FFC62E>" + e.Up.Value(lv + 1).ToString("0.#") + u + "</color>") + "</color>"; coin = cost >= 0; K.Set(action, cost < 0 ? "MAX LEVEL" : cost.ToString("N0"), T.green, cost >= 0);
            }
            else if (Game.Economy.IsEquipped(e.Item)) { bool off = EconomyService.CanTakeOff(e.Item); K.Set(action, off ? "TAKE OFF" : "EQUIPPED", off ? T.orange : T.green, off); } else if (Game.Economy.Owns(e.Item)) { if (e.Item is BundleData) K.Set(action, "OWNED", T.green, false); else K.Set(action, "EQUIP", T.blue, true); }
            else if (!Game.Economy.IsUnlocked(e.Item)) { info.text = e.Info + "\n<color=#FFC62E>Opens at level " + e.Item.unlockLevel + ". You are level " + Game.Store.Level + ".</color>"; K.Set(action, "LEVEL " + e.Item.unlockLevel, T.grey, false); }
            else { coin = e.Item.currency == Currency.Coins; gem = !coin; K.Set(action, e.Item.price.ToString("N0"), T.green, true); }
            priceCoin.enabled = coin; priceGem.enabled = gem; action.Label.rectTransform.anchoredPosition = new Vector2(coin || gem ? 32 : 0, 0);
        }

        private void Act()
        {
            var e = chosen; if (e == null || !action.Interactable) return;
            if (e.Up != null) { int cost = e.Up.CostFrom(Game.Economy.LevelOf(e.Up)); if (Short(Currency.Coins, cost)) return; dialog.Ask("UPGRADE", "Raise " + e.Name + " to level " + (Game.Economy.LevelOf(e.Up) + 1) + "?", e.Picture, e.Icon, e.Color, cost, Currency.Coins, () => Done(e, Game.Economy.BuyUpgrade(e.Up), "Upgraded!")); return; }
            if (Game.Economy.IsEquipped(e.Item)) { Done(e, Game.Economy.TakeOff(e.Item), e.Name + " is resting"); return; }
            if (EconomyService.SlotOf(e.Item) != null && Game.Economy.Owns(e.Item)) { Done(e, Game.Economy.Equip(e.Item), e.Name + " equipped"); return; }
            if (Short(e.Item.currency, e.Item.price)) return; dialog.Ask("BUY", "Get " + e.Name + "?", e.Picture, e.Icon, e.Color, e.Item.price, e.Item.currency, () => Done(e, Game.Economy.Buy(e.Item), e.Name + " is yours!"));
        }
        /// <summary>Explains what is missing instead of offering a purchase that must fail.</summary>
        private bool Short(Currency c, int price)
        {
            int have = c == Currency.Coins ? Game.Store.Coins : Game.Store.Gems; if (have >= price) return false; Game.Audio.Play(SoundId.Denied); string n = c == Currency.Coins ? "coins" : "gems";
            dialog.Tell("NOT ENOUGH " + n.ToUpperInvariant(), "You need " + (price - have).ToString("N0") + " more " + n + ". Collect them on runs, finish missions or claim your daily reward."); return true;
        }
        private void Done(Entry e, PurchaseResult r, string ok) { toast(r == PurchaseResult.Success ? ok : Explain(r)); string id = e.Id; float y = content.anchoredPosition.y; Build(false); content.anchoredPosition = new Vector2(0, y); Choose(entries.Find(x => x.Id == id)); Refresh(); }
        public static string Explain(PurchaseResult r) => r switch { PurchaseResult.AlreadyOwned => "You already have this", PurchaseResult.NotEnoughCoins => "Not enough coins", PurchaseResult.NotEnoughGems => "Not enough gems", PurchaseResult.Locked => "Still locked", PurchaseResult.MaxLevel => "Already at the highest level", PurchaseResult.StorageError => "Could not save. Nothing was charged.", _ => "Not available" };
    }

    /// <summary>Question or message above everything else.</summary>
    public sealed class DialogView
    {
        private readonly UIKit k; private readonly GameManager game; public readonly UIPanel Panel; private readonly TextMeshProUGUI title, body, after; private readonly RectTransform holder; private readonly UIButton yes, no; private Action act;
        public DialogView(UIKit kit, Transform root, GameManager g)
        {
            k = kit; game = g; Panel = k.Layer(root, "Dialog", 0.72f); var r = k.Modal(Panel, 860, 820, ""); title = r.Find("Ribbon/Title").GetComponent<TextMeshProUGUI>(); holder = UIKit.At(r, "Holder", 0.5f, 1, 0, -230, 280, 260); body = k.Text(r, "", 42, k.T.text, 0.5f, 0.5f, 0, -36, 740, 190, TextAlignmentOptions.Center, true); after = k.Text(r, "", 32, k.T.muted, 0.5f, 0, 0, 226, 740, 46);
            no = k.Button(r, "Cancel", "CANCEL", null, k.T.grey, 0.5f, 0, -200, 116, 360, 130, () => Panel.Show(false), 44); no.Label.color = k.T.text; yes = k.Button(r, "Confirm", "BUY", null, k.T.green, 0.5f, 0, 200, 116, 360, 130, () => { var once = act; act = null; Panel.Show(false); once?.Invoke(); }, 44); // A second tap while the dialog fades must not buy again.
        }
        /// <summary>Asks before spending.</summary>
        public void Ask(string head, string text, Sprite pic, string icon, Color c, int price, Currency cur, Action confirmed)
        {
            string n = cur == Currency.Coins ? "coins" : "gems"; int have = cur == Currency.Coins ? game.Store.Coins : game.Store.Gems; Fill(head, text + "\n<color=#FFC62E>" + price.ToString("N0") + " " + n + "</color>", "You will have " + (have - price).ToString("N0") + " " + n + " left"); k.Picture(holder, pic, icon, c, 0.5f, 0.5f, 0, 0, 270, 270);
            act = confirmed; no.gameObject.SetActive(true); k.Set(yes, head, k.T.green, true); ((RectTransform)yes.transform).anchoredPosition = new Vector2(200, 116); Panel.Show(true);
        }
        /// <summary>Shows a message with a single button.</summary>
        public void Tell(string head, string text) { Fill(head, text, ""); k.Icon(holder, "ic_info", k.T.aqua, 0.5f, 0.5f, 0, 0, 170); act = null; no.gameObject.SetActive(false); k.Set(yes, "OK", k.T.blue, true); ((RectTransform)yes.transform).anchoredPosition = new Vector2(0, 116); Panel.Show(true); }
        private void Fill(string head, string text, string foot) { UIKit.Clear(holder); title.text = head; body.text = text; after.text = foot; }
    }
}

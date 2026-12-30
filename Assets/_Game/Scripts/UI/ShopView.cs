using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EndlessRunner
{
    /// <summary>Bottom sheet with runners, boards, upgrades and consumables. The 3D preview stays visible above it.</summary>
    public sealed class ShopView
    {
        private const float RowHeight = 176f;
        private readonly UIKit k; private readonly GameManager game; private readonly RectTransform content; private readonly UIButton[] tabs = new UIButton[4]; private readonly TextMeshProUGUI title; private int tab;
        public readonly UIPanel Panel;
        private static readonly string[] Titles = { "RUNNERS", "HOVERBOARDS", "POWER-UPS", "SUPPLIES" }, Icons = { "ic_run", "ic_board", "ic_up", "ic_shop" };
        /// <summary>Raised when the sheet closes.</summary>
        public event Action Closed;

        public ShopView(UIKit kit, Transform root, GameManager g)
        {
            k = kit; game = g; var t = k.T; Panel = k.Panel(root, "Shop", 0f);
            var sheet = UIKit.Rect(Panel.transform, "Sheet", Vector2.zero, new Vector2(1f, 0.6f), Vector2.zero, Vector2.zero); sheet.offsetMin = new Vector2(24, 24); sheet.offsetMax = new Vector2(-24, 0); k.Card(sheet, t.card); Panel.Slide = sheet; Panel.SlideDistance = 500f;
            title = k.Text(sheet, "", 52, t.ink, 0.5f, 1, 0, -70, 640, 70); k.Button(sheet, "Close", null, "ic_close", t.coral, 1, 1, -76, -72, 96, 96, () => { Panel.Show(false); game.View.SheetOpen = false; game.RefreshLoadout(); Closed?.Invoke(); });
            for (int i = 0; i < 4; i++) { int n = i; tabs[i] = k.Button(sheet, "Tab" + i, null, Icons[i], t.purple, 0.5f, 1, (i - 1.5f) * 226f, -180, 206, 106, () => Open(n)); }
            k.Scroll(sheet, 28, 28, 28, 256, out content);
        }

        public void Open(int index)
        {
            tab = index; title.text = Titles[index]; for (int i = 0; i < 4; i++) { var c = i == index ? k.T.purple : Color.Lerp(k.T.muted, Color.white, 0.3f); var gr = tabs[i].GetComponentInChildren<UIGradient>(); gr.top = Color.Lerp(c, Color.white, 0.2f); gr.bottom = c; tabs[i].transform.Find("Face").GetComponent<Graphic>().SetVerticesDirty(); }
            game.RefreshLoadout(); Rebuild(); content.anchoredPosition = Vector2.zero; game.View.SheetOpen = true; Panel.Show(true);
        }

        private void Rebuild()
        {
            for (int i = content.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(content.GetChild(i).gameObject);
            int row = 0; var d = game.Save.Data; var c = game.Catalog;
            if (tab == 0) foreach (var x in c.characters) { var ch = x; Item(ref row, "ic_run", ch.accent, ch.displayName, ch.tagline, game.Shop.Owns(ch), d.character == ch.id, ch.price, () => game.Shop.BuyOrSelect(ch), () => game.Player.SetCharacter(ch)); }
            else if (tab == 1) foreach (var x in c.boards) { var b = x; Item(ref row, "ic_board", b.trail, b.displayName, "30 s crash protection", game.Shop.Owns(b), d.board == b.id, b.price, () => game.Shop.BuyOrSelect(b), null); }
            else if (tab == 2) foreach (var x in c.upgrades)
                {
                    var u = x; int lv = d.upgradeLevels[(int)u.type], cost = u.CostFrom(lv); var r = Row(ref row, UITheme.IconFor(u.type), u.color, u.displayName, u.description + "  <color=#7A48C9>" + u.Duration(lv).ToString("0") + " s</color>");
                    for (int i = 0; i < UpgradeData.MaxLevel; i++) k.Paint(UIKit.At(r, "Pip", 0, 0, 186 + i * 58, 26, 50, 16), "ui_soft", i < lv ? u.color : k.T.cardAlt * 0.9f, false, 2.5f); Buy(r, cost, cost < 0 ? "MAX" : null, () => game.Shop.BuyUpgrade(u.type));
                }
            else { Buy(Row(ref row, "ic_board", k.T.turquoise, "Board charge", "You have " + d.boardCharges), c.boardChargePrice, null, game.Shop.BuyBoardCharge); Buy(Row(ref row, "ic_heart", k.T.coral, "Revive token", "You have " + d.reviveTokens), c.reviveTokenPrice, null, game.Shop.BuyReviveToken); }
            content.sizeDelta = new Vector2(0, row * (RowHeight + 16));
        }

        private void Item(ref int row, string icon, Color col, string name, string sub, bool owned, bool selected, int price, Func<bool> act, Action preview)
        {
            var r = Row(ref row, icon, col, name, sub); if (preview != null) { var b = r.gameObject.AddComponent<UIButton>(); b.Clicked += preview; }
            if (selected) { k.Icon(r, "ic_check", k.T.turquoise, 1, 0.5f, -140, 0, 76); return; }
            Buy(r, owned ? 0 : price, owned ? "SELECT" : null, act);
        }
        private RectTransform Row(ref int row, string icon, Color col, string name, string sub)
        {
            var r = UIKit.Rect(content, "Row", new Vector2(0, 1), Vector2.one, new Vector2(0, -row * (RowHeight + 16)), new Vector2(0, RowHeight), new Vector2(0.5f, 1f)); row++; k.Paint(UIKit.Fill(r, "Bg"), "ui_round", k.T.cardAlt, true);
            var i = UIKit.At(r, "IconBg", 0, 0.5f, 92, 0, 128, 128); UIKit.Gradient(k.Paint(UIKit.Fill(i, "Bg"), "ui_round", Color.white), Color.Lerp(col, Color.white, 0.25f), col); k.Icon(i, icon, Color.white, 0.5f, 0.5f, 0, 0, 80);
            k.Text(r, name, 42, k.T.ink, 0, 0.5f, 362, 40, 380, 54, TextAlignmentOptions.Left); k.Text(r, sub, 30, k.T.muted, 0, 0.5f, 362, -14, 380, 56, TextAlignmentOptions.Left).fontStyle = FontStyles.Normal; return r;
        }
        private void Buy(RectTransform r, int price, string label, Func<bool> act)
        {
            bool max = price < 0, can = price <= game.Save.Data.coins; var b = k.Button(r, "Buy", label ?? price.ToString("N0"), label == null ? "ic_coin" : null, max ? k.T.muted : label != null ? k.T.turquoise : can ? k.T.gold : Color.Lerp(k.T.muted, Color.white, 0.35f), 1, 0.5f, -156, 0, 284, 104, () => { act(); Rebuild(); }, 38); b.Interactable = !max;
        }
    }
}

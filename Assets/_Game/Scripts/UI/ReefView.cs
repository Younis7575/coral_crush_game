using System;
using TMPro;
using UnityEngine;

namespace EndlessRunner
{
    /// <summary>The story of the reef: pearls from the runs bring it back to life, one chapter at a time.</summary>
    public sealed class ReefView : PageView
    {
        private const float RowH = 250f; private readonly RectTransform content, bar; private readonly TextMeshProUGUI pearls, state; private readonly UIButton restore; private readonly Action<string> toast;
        public ReefView(UIKit k, Transform root, GameManager g, Action<string> say) : base(k, root, g, "Reef", "MY REEF", true)
        {
            toast = say; var c = UIKit.At(Panel.transform, "Progress", 0.5f, 1, 0, -300, 1020, 280); k.Panel(c); k.Picture(c, T.Find("pic_pearl"), "ic_star", T.pink, 0, 0.5f, 130, 0, 200, 200);
            pearls = k.Text(c, "", 56, T.text, 0, 1, 560, -58, 600, 70, TextAlignmentOptions.Left); state = k.Text(c, "", 32, T.muted, 0, 1, 560, -114, 600, 44, TextAlignmentOptions.Left); bar = k.Bar(c, T.pink, 0, 0, 440, 78, 360, 44); restore = k.Button(c, "Restore", "RESTORE", null, T.green, 1, 0, -190, 80, 320, 116, Restore, 44); k.Scroll(Panel.transform, 30, 30, 30, 460, out content);
        }
        public override void Show() { base.Show(); content.anchoredPosition = new Vector2(0, Mathf.Max(0, Game.Economy.ReefStage - 1) * RowH); }
        public override void Refresh()
        {
            base.Refresh(); var l = Game.Catalog.economy.reef; int stage = Game.Economy.ReefStage, have = Game.Store.Quantity(ItemId.Pearl); bool all = stage >= l.Length; pearls.text = have.ToString("N0") + (have == 1 ? " pearl" : " pearls"); state.text = all ? "The whole reef is alive again" : "Chapter " + (stage + 1) + " needs " + l[stage].pearls;
            UIKit.SetBar(bar, all ? 1f : (float)have / l[stage].pearls); K.Set(restore, all ? "DONE" : "RESTORE", T.green, Game.Economy.CanRestore); restore.Pulse = Game.Economy.CanRestore; UIKit.Clear(content);
            for (int i = 0; i < l.Length; i++)
            {
                bool done = i < stage, now = i == stage; var s = l[i]; var r = UIKit.Row(content, "Chapter" + i, i * RowH + 8, RowH - 20); r.sizeDelta = new Vector2(-20, RowH - 20); K.Glass(r, 34, now ? T.blue : T.cardTop, T.cardBottom, done ? T.green : now ? T.gold : UIKit.A(T.line, 0.4f), now);
                var p = K.Picture(r, T.Find(s.picture), "ic_star", T.pink, 0, 0.5f, 120, 0, 176, 176); if (!done) p.color = now ? new Color(0.7f, 0.76f, 0.88f) : new Color(0.12f, 0.2f, 0.32f);
                K.Text(r, done || now ? s.title : "Chapter " + (i + 1), 44, done ? T.gold : T.text, 0, 1, 520, -44, 600, 60, TextAlignmentOptions.Left); var t = K.Text(r, done || now ? s.story : "Restore the chapters before this one first.", 31, T.muted, 0, 0.5f, 520, -6, 600, 88, TextAlignmentOptions.TopLeft, true); t.fontStyle = FontStyles.Normal;
                K.CoinIcon(r, Currency.Coins, 0, 0, 244, 36, 46); K.Text(r, s.coins.ToString("N0"), 30, T.text, 0, 0, 330, 36, 110, 40, TextAlignmentOptions.Left); K.CoinIcon(r, Currency.Gems, 0, 0, 424, 36, 46); K.Text(r, s.gems.ToString(), 30, T.text, 0, 0, 490, 36, 70, 40, TextAlignmentOptions.Left);
                if (done) K.Icon(r, "ic_check", T.green, 1, 0.5f, -90, 0, 92); else { K.Picture(r, T.Find("pic_pearl"), "ic_star", T.pink, 1, 0.5f, -90, 20, 92, 92); K.Text(r, s.pearls.ToString(), 40, T.text, 1, 0.5f, -90, -50, 130, 50); }
            }
            content.sizeDelta = new Vector2(0, l.Length * RowH + 20);
        }
        private void Restore()
        {
            int n = Game.Economy.ReefStage; var r = Game.Economy.Restore(); if (r != PurchaseResult.Success) { toast(ShopView.Explain(r)); Refresh(); return; } var s = Game.Catalog.economy.reef[n]; Game.Audio.Play(SoundId.Resonance); Haptics.Pulse(60, 180); toast(s.title + "  +" + s.coins.ToString("N0") + " coins  +" + s.gems + " gems"); Refresh();
        }
    }
}

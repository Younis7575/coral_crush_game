using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EndlessRunner
{
    /// <summary>In-run display. Text is only rebuilt when a number changes.</summary>
    public sealed class HudView
    {
        private const int Slots = PowerUpManager.Count + 1; private const float First = 450f, Step = 104f;
        private readonly GameManager game; public readonly UIPanel Panel; private readonly TextMeshProUGUI score, coins, gems, mult, distance, best, boards, heads, countdown;
        private readonly RectTransform[] slots = new RectTransform[Slots], bars = new RectTransform[Slots]; private readonly Image[] flash = new Image[Slots]; private readonly RectTransform multBadge, coinPill, gemPill; private readonly UIButton headStart; private int lastScore = -1, lastDistance = -1, lastBoards = -1; private float pop, coinPop, gemPop;

        public HudView(UIKit k, Transform root, GameManager g)
        {
            game = g; var t = k.T; Panel = k.Layer(root, "Hud", 0f); var p = Panel.transform;
            k.Button(p, "Pause", null, "ic_pause", t.blue, 0, 1, 84, -84, 116, 116, g.Pause);
            var card = UIKit.At(p, "Score", 0, 1, 364, -84, 400, 104); k.Dark(card, 48); multBadge = UIKit.At(card, "Mult", 0, 0.5f, 66, 0, 112, 84); UIKit.Gradient(k.Paint(UIKit.Fill(multBadge, "Bg"), "ui_round", Color.white, false, 1.2f), t.gold, t.orange); mult = k.Text(multBadge, "x1", 44, t.deep, 0.5f, 0.5f, 0, 0, 100, 70); score = k.Text(card, "0", 58, t.text, 0.5f, 0.5f, 56, 0, 250, 84, TextAlignmentOptions.Right);
            var b0 = UIKit.At(p, "Best", 1, 1, -136, -100, 232, 136); k.Dark(b0, 36); k.Icon(b0, "ic_crown", t.gold, 0, 1, 42, -40, 46); k.Text(b0, "BEST", 30, t.gold, 0, 1, 138, -40, 130, 40, TextAlignmentOptions.Left); best = k.Text(b0, "0", 40, t.text, 0.5f, 0, 0, 42, 204, 54);
            coinPill = UIKit.At(p, "Coins", 0, 1, 124, -200, 196, 80); k.Dark(coinPill); k.CoinIcon(coinPill, Currency.Coins, 0, 0.5f, 40, 0, 70); coins = k.Text(coinPill, "0", 42, t.text, 0.5f, 0.5f, 32, 0, 104, 60, TextAlignmentOptions.Left);
            gemPill = UIKit.At(p, "Gems", 0, 1, 334, -200, 196, 80); k.Dark(gemPill); k.CoinIcon(gemPill, Currency.Gems, 0, 0.5f, 40, 0, 70); gems = k.Text(gemPill, "0", 42, t.text, 0.5f, 0.5f, 32, 0, 104, 60, TextAlignmentOptions.Left); distance = k.Text(p, "0 m", 38, t.text, 1, 1, -136, -204, 220, 50);
            for (int i = 0; i < Slots; i++)
            {
                bool board = i == PowerUpManager.Count; var c = board ? t.aqua : t.ColorOf((PowerUpType)i); var s = slots[i] = UIKit.At(p, "Timer", 0, 1, 156, -First, 260, 88); k.Dark(s, 44); var badge = UIKit.At(s, "Badge", 0, 0.5f, 44, 0, 84, 84); UIKit.Gradient(k.Paint(UIKit.Fill(badge, "Bg"), "ui_circle", Color.white), Color.Lerp(c, Color.white, 0.25f), c); flash[i] = k.Icon(badge, board ? "ic_board" : UITheme.IconFor((PowerUpType)i), Color.white, 0.5f, 0.5f, 0, 0, 50); bars[i] = k.Bar(s, c, 0, 0.5f, 168, 0, 150, 28); s.gameObject.SetActive(false);
            }
            var b = k.Button(p, "Board", null, "ic_board", t.aqua, 0, 0, 108, 120, 148, 148, g.UseBoard); boards = Count(k, b.transform); headStart = k.Button(p, "HeadStart", null, "ic_bolt", t.orange, 1, 0, -108, 120, 148, 148, g.UseHeadStart); headStart.Pulse = true; heads = Count(k, headStart.transform); headStart.gameObject.SetActive(false);
            countdown = k.Text(p, "", 280, t.text, 0.5f, 0.55f, 0, 0, 600, 360);
            g.Score.CoinsChanged += v => { coins.SetText("{0}", v); coinPop = 1f; }; g.Score.GemsChanged += v => { gems.SetText("{0}", v); gemPop = 1f; }; g.Score.MultiplierChanged += v => { mult.SetText("x{0}", v); pop = 1f; };
        }
        private static TextMeshProUGUI Count(UIKit k, Transform b) { var n = UIKit.At(b, "Count", 1, 1, -12, -12, 60, 60); k.Paint(UIKit.Fill(n, "Bg"), "ui_circle", k.T.coral); return k.Text(n, "0", 34, Color.white, 0.5f, 0.5f, 0, 0, 50, 46); }

        /// <summary>Called when a run starts.</summary>
        public void Begin() { best.text = game.Store.BestScore.ToString("N0"); heads.SetText("{0}", game.Store.Quantity(ItemId.HeadStart)); lastBoards = -1; }

        public void Tick(float dt)
        {
            if (!Panel.Shown) return;
            if (game.Score.Score != lastScore) score.SetText("{0}", lastScore = game.Score.Score);
            int d = (int)game.Score.Distance; if (d != lastDistance) distance.SetText("{0} m", lastDistance = d);
            int bq = game.Store.Quantity(ItemId.BoardCharge); if (bq != lastBoards) boards.SetText("{0}", lastBoards = bq);
            bool offer = game.HeadStartOffered; if (headStart.gameObject.activeSelf != offer) headStart.gameObject.SetActive(offer);
            float y = -First, blink = 0.35f + 0.65f * Mathf.PingPong(Time.unscaledTime * 4f, 1f);
            for (int i = 0; i < Slots; i++)
            {
                bool board = i == PowerUpManager.Count, on = board ? game.PowerUps.BoardActive : game.PowerUps.IsActive((PowerUpType)i); if (slots[i].gameObject.activeSelf != on) { slots[i].gameObject.SetActive(on); slots[i].anchoredPosition = new Vector2(156f, y); } if (!on) continue;
                float f = board ? game.PowerUps.BoardFraction : game.PowerUps.Fraction((PowerUpType)i); bars[i].anchorMax = new Vector2(Mathf.Max(0.1f, f), 1f); flash[i].color = new Color(1f, 1f, 1f, f < 0.25f ? blink : 1f); slots[i].anchoredPosition = Vector2.Lerp(slots[i].anchoredPosition, new Vector2(156f, y), 1f - Mathf.Exp(-14f * dt)); y -= Step;
            }
            Pop(ref pop, multBadge, 0.35f, 3f, dt); Pop(ref coinPop, coinPill, 0.08f, 7f, dt); Pop(ref gemPop, gemPill, 0.2f, 4f, dt);
        }
        private static void Pop(ref float v, RectTransform r, float size, float rate, float dt) { if (v <= 0f) return; v = Mathf.Max(0f, v - dt * rate); r.localScale = Vector3.one * (1f + v * size); }
        /// <summary>Shows 3, 2, 1 while resuming; zero hides it.</summary>
        public void Countdown(int n) { if (n > 0) countdown.SetText("{0}", n); else countdown.text = ""; }
    }
}

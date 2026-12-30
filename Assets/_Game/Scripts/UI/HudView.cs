using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EndlessRunner
{
    /// <summary>In-run display. Text is only rebuilt when a number changes.</summary>
    public sealed class HudView
    {
        private readonly GameManager game; public readonly UIPanel Panel; private readonly TextMeshProUGUI score, coins, mult, distance, boards, countdown;
        private readonly RectTransform[] slots = new RectTransform[5]; private readonly Image[] rings = new Image[5]; private readonly RectTransform multBadge, coinPill; private int lastScore = -1, lastDistance = -1, lastBoards = -1; private float pop, coinPop;

        public HudView(UIKit k, Transform root, GameManager g)
        {
            game = g; var t = k.T; Panel = k.Panel(root, "Hud", 0f); var p = Panel.transform;
            k.Button(p, "Pause", null, "ic_pause", t.purple, 0, 1, 92, -92, 124, 124, g.Pause);
            var card = UIKit.At(p, "Score", 1, 1, -232, -92, 416, 128); k.Paint(UIKit.Fill(card, "Bg"), "ui_round", new Color(0.14f, 0.09f, 0.3f, 0.72f)); score = k.Text(card, "0", 66, Color.white, 0.5f, 0.5f, 52, 0, 270, 100, TextAlignmentOptions.Right); score.textWrappingMode = TextWrappingModes.NoWrap;
            multBadge = UIKit.At(card, "Mult", 0, 0.5f, 66, 0, 108, 100); UIKit.Gradient(k.Paint(UIKit.Fill(multBadge, "Bg"), "ui_round", Color.white, false, 1.1f), t.gold, t.orange); mult = k.Text(multBadge, "x1", 46, t.ink, 0.5f, 0.5f, 0, 0, 96, 80);
            coinPill = UIKit.At(p, "Coins", 1, 1, -144, -214, 240, 88); k.Paint(UIKit.Fill(coinPill, "Bg"), "ui_round", new Color(0.14f, 0.09f, 0.3f, 0.72f), false, 1f); k.Icon(coinPill, "ic_coin", t.gold, 1, 0.5f, -50, 0, 62); coins = k.Text(coinPill, "0", 48, Color.white, 0.5f, 0.5f, -32, 0, 140, 72, TextAlignmentOptions.Right);
            distance = k.Text(p, "0 m", 40, Color.white, 0, 1, 110, -196, 170, 54); distance.textWrappingMode = TextWrappingModes.NoWrap;
            for (int i = 0; i < 5; i++)
            {
                var c = i == 4 ? t.cyan : i == 0 ? t.coral : i == 1 ? t.turquoise : i == 2 ? t.gold : t.purple; var s = slots[i] = UIKit.At(p, "Timer", 0, 1, 92, -300, 124, 124); k.Paint(UIKit.Fill(s, "Bg"), "ui_circle", new Color(0.14f, 0.09f, 0.3f, 0.78f));
                var ring = rings[i] = k.Paint(UIKit.Fill(s, "Ring", 4, 4, 4, 4), "ui_ring", c); ring.type = Image.Type.Filled; ring.fillMethod = Image.FillMethod.Radial360; ring.fillOrigin = (int)Image.Origin360.Top; ring.fillClockwise = false; k.Icon(s, i == 4 ? "ic_board" : UITheme.IconFor((PowerUpType)i), Color.white, 0.5f, 0.5f, 0, 0, 64); s.gameObject.SetActive(false);
            }
            var b = k.Button(p, "Board", null, "ic_board", t.turquoise, 0, 0, 112, 130, 152, 152, g.UseBoard); var n = UIKit.At(b.transform, "Count", 1, 1, -14, -14, 62, 62); k.Paint(UIKit.Fill(n, "Bg"), "ui_circle", t.coral); boards = k.Text(n, "0", 36, Color.white, 0.5f, 0.5f, 0, 0, 52, 48);
            countdown = k.Text(p, "", 260, Color.white, 0.5f, 0.55f, 0, 0, 600, 360);
            g.Score.CoinsChanged += v => { coins.SetText("{0}", v); coinPop = 1f; }; g.Score.MultiplierChanged += v => { mult.SetText("x{0}", v); pop = 1f; };
        }

        public void Tick(float dt)
        {
            if (!Panel.Shown) return;
            if (game.Score.Score != lastScore) score.SetText("{0}", lastScore = game.Score.Score);
            int d = (int)game.Score.Distance; if (d != lastDistance) distance.SetText("{0} m", lastDistance = d);
            if (game.Save.Data.boardCharges != lastBoards) boards.SetText("{0}", lastBoards = game.Save.Data.boardCharges);
            float y = -300f;
            for (int i = 0; i < 5; i++)
            {
                bool on = i == 4 ? game.PowerUps.BoardActive : game.PowerUps.IsActive((PowerUpType)i); if (slots[i].gameObject.activeSelf != on) { slots[i].gameObject.SetActive(on); slots[i].anchoredPosition = new Vector2(92f, y); } if (!on) continue;
                rings[i].fillAmount = i == 4 ? game.PowerUps.BoardFraction : game.PowerUps.Fraction((PowerUpType)i); slots[i].anchoredPosition = Vector2.Lerp(slots[i].anchoredPosition, new Vector2(92f, y), 1f - Mathf.Exp(-14f * dt)); y -= 142f;
            }
            if (pop > 0f) { pop = Mathf.Max(0f, pop - dt * 3f); multBadge.localScale = Vector3.one * (1f + pop * 0.35f); }
            if (coinPop > 0f) { coinPop = Mathf.Max(0f, coinPop - dt * 7f); coinPill.localScale = Vector3.one * (1f + coinPop * 0.08f); }
        }
        /// <summary>Shows 3, 2, 1 while resuming; zero hides it.</summary>
        public void Countdown(int n) { if (n > 0) countdown.SetText("{0}", n); else countdown.text = ""; }
    }
}

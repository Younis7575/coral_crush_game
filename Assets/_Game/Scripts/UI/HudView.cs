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
        private readonly RectTransform flowBar, flowBox, big, small, hint, hand, pearlPill; private readonly TextMeshProUGUI flowText, bigText, bigShadow, smallText, hintText, pearls; private readonly Image arrow; private float bigTime, smallTime, smallTotal = 1.1f, flowShown = -1f; private int lastPearls = -1; private PlayerCommand shown = PlayerCommand.None; private readonly Color rush, calm;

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
            pearlPill = UIKit.At(p, "Pearls", 1, 1, -136, -272, 170, 72); k.Dark(pearlPill); k.Picture(pearlPill, t.Find("pic_pearl"), "ic_star", t.pink, 0, 0.5f, 40, 0, 62, 62); pearls = k.Text(pearlPill, "0", 40, t.text, 0.5f, 0.5f, 34, 0, 84, 56, TextAlignmentOptions.Left);
            rush = t.gold; calm = t.text; flowBox = UIKit.At(p, "Flow", 0.5f, 0, 0, 104, 560, 104); k.Dark(flowBox, 44); flowText = k.Text(flowBox, "OCEAN RUSH", 30, calm, 0.5f, 1, 0, -28, 480, 40); flowBar = k.Bar(flowBox, t.gold, 0.5f, 0, 0, 32, 500, 34);
            big = UIKit.At(p, "Moment", 0.5f, 0.69f, 0, 0, 1000, 140); bigText = k.Title(big, "", 92, UITheme.Hex("FFE66B"), t.orange, 0.5f, 0.5f, 0, 0, 1000, 140, out bigShadow); big.gameObject.SetActive(false); small = UIKit.At(p, "Praise", 0.5f, 0.61f, 0, 0, 980, 84); smallText = k.Text(small, "", 50, t.text, 0.5f, 0.5f, 0, 0, 980, 80); smallText.fontStyle |= FontStyles.Italic; small.gameObject.SetActive(false);
            hint = UIKit.At(p, "Hint", 0.5f, 0.5f, 0, 20, 760, 420); var plate = UIKit.At(hint, "Plate", 0.5f, 0, 0, 60, 760, 120); k.Dark(plate, 50); hintText = k.Text(plate, "", 58, t.text, 0.5f, 0.5f, 0, 0, 700, 90); hand = UIKit.At(hint, "Arrow", 0.5f, 1, 0, -130, 200, 200); k.Paint(UIKit.Fill(hand, "Glow", -50, -50, -50, -50), "ui_glow", UIKit.A(t.aqua, 0.8f)); arrow = k.Icon(hand, "ic_up", t.text, 0.5f, 0.5f, 0, 0, 170); hint.gameObject.SetActive(false);
            g.Moment += Say; countdown = k.Text(p, "", 280, t.text, 0.5f, 0.55f, 0, 0, 600, 360);
            g.Score.CoinsChanged += v => { if (coins == null) return; coins.SetText("{0}", v); coinPop = 1f; }; g.Score.GemsChanged += v => { if (gems == null) return; gems.SetText("{0}", v); gemPop = 1f; }; g.Score.MultiplierChanged += v => { if (mult == null) return; mult.SetText("x{0}", v); pop = 1f; };
        }
        private static TextMeshProUGUI Count(UIKit k, Transform b) { var n = UIKit.At(b, "Count", 1, 1, -12, -12, 60, 60); k.Paint(UIKit.Fill(n, "Bg"), "ui_circle", k.T.coral); return k.Text(n, "0", 34, Color.white, 0.5f, 0.5f, 0, 0, 50, 46); }

        private void Say(string text, bool important)
        {
            if (big == null) return; if (important) { bigText.text = bigShadow.text = text; bigTime = 1.7f; big.gameObject.SetActive(true); } else { smallText.text = text; smallTime = smallTotal = text.Length > 24 ? 2.6f : 1.1f; small.gameObject.SetActive(true); }
        }
        /// <summary>Lets a text jump in, stand still and fade out.</summary>
        private static void Show(ref float time, float total, RectTransform r, float dt, params TextMeshProUGUI[] texts)
        {
            if (time <= 0f) return; time -= dt; if (time <= 0f) { r.gameObject.SetActive(false); return; } float x = Mathf.Clamp01((total - time) / 0.22f) - 1f; r.localScale = Vector3.one * (1f + 2.2f * x * x * x + 1.2f * x * x); foreach (var t in texts) t.alpha = Mathf.Clamp01(time / 0.35f);
        }
        private void Teach(float dt)
        {
            var h = game.State == GameState.Running ? game.Hint : PlayerCommand.None; if (h != shown)
            {
                shown = h; hint.gameObject.SetActive(h != PlayerCommand.None); bool swim = game.Section == SectionKind.Current; hintText.text = h switch { PlayerCommand.Left => "SWIPE LEFT", PlayerCommand.Right => "SWIPE RIGHT", PlayerCommand.Jump => swim ? "SWIPE UP TO RISE" : "SWIPE UP TO JUMP", PlayerCommand.Slide => swim ? "SWIPE DOWN TO DIVE" : "SWIPE DOWN TO SLIDE", _ => "" };
                arrow.transform.localRotation = Quaternion.Euler(0, 0, h switch { PlayerCommand.Left => 90f, PlayerCommand.Right => -90f, PlayerCommand.Slide => 180f, _ => 0f });
            }
            if (h == PlayerCommand.None) return; float a = Mathf.Repeat(Time.unscaledTime * 1.3f, 1f); var d = h switch { PlayerCommand.Left => Vector2.left, PlayerCommand.Right => Vector2.right, PlayerCommand.Slide => Vector2.down, _ => Vector2.up }; hand.anchoredPosition = new Vector2(0, -130) + d * (Mathf.SmoothStep(-90f, 90f, a)); arrow.color = new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Min(a, 1f - a) * 5f));
        }

        /// <summary>Called when a run starts.</summary>
        public void Begin() { best.text = game.Store.BestScore.ToString("N0"); heads.SetText("{0}", game.Store.Quantity(ItemId.HeadStart)); lastBoards = lastPearls = -1; if (game.State == GameState.Running && game.Score.Distance < 1f) { bigTime = smallTime = 0f; big.gameObject.SetActive(false); small.gameObject.SetActive(false); } }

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
            if (game.Pearls != lastPearls) { pearls.SetText("{0}", lastPearls = game.Pearls); pearlPill.gameObject.SetActive(lastPearls > 0); }
            float fl = game.Flow.Value; bool on2 = game.Flow.Active; if (!Mathf.Approximately(fl, flowShown)) { flowShown = fl; UIKit.SetBar(flowBar, fl); flowText.color = on2 ? rush : calm; } flowBox.localScale = Vector3.one * (on2 ? 1.05f + 0.03f * Mathf.Sin(Time.unscaledTime * 9f) : 1f);
            float step = game.State == GameState.Paused ? 0f : dt; Show(ref bigTime, 1.7f, big, step, bigText, bigShadow); Show(ref smallTime, smallTotal, small, step, smallText); Teach(dt);
            Pop(ref pop, multBadge, 0.35f, 3f, dt); Pop(ref coinPop, coinPill, 0.08f, 7f, dt); Pop(ref gemPop, gemPill, 0.2f, 4f, dt);
        }
        private static void Pop(ref float v, RectTransform r, float size, float rate, float dt) { if (v <= 0f) return; v = Mathf.Max(0f, v - dt * rate); r.localScale = Vector3.one * (1f + v * size); }
        /// <summary>Shows 3, 2, 1 while resuming; zero hides it.</summary>
        public void Countdown(int n) { if (n > 0) countdown.SetText("{0}", n); else countdown.text = ""; }
    }
}

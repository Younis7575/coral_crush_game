using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EndlessRunner
{
    /// <summary>Builds consistently styled widgets: dark blue glass, glowing borders and glossy buttons.</summary>
    public sealed class UIKit
    {
        public readonly UITheme T; private readonly Action click;
        public UIKit(UITheme theme, Action onClick) { T = theme; click = onClick; }

        // ---------- layout ----------
        public static RectTransform Rect(Transform p, string n, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            var r = new GameObject(n, typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(p, false); r.anchorMin = aMin; r.anchorMax = aMax; r.pivot = pivot ?? new Vector2(0.5f, 0.5f); r.anchoredPosition = pos; r.sizeDelta = size; return r;
        }
        public static RectTransform At(Transform p, string n, float ax, float ay, float x, float y, float w, float h) { var a = new Vector2(ax, ay); return Rect(p, n, a, a, new Vector2(x, y), new Vector2(w, h)); }
        public static RectTransform Fill(Transform p, string n, float l = 0, float b = 0, float r = 0, float t = 0) { var x = Rect(p, n, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); x.offsetMin = new Vector2(l, b); x.offsetMax = new Vector2(-r, -t); return x; }
        /// <summary>Full width row at a distance from the top.</summary>
        public static RectTransform Row(Transform p, string n, float y, float h) => Rect(p, n, new Vector2(0, 1), Vector2.one, new Vector2(0, -y), new Vector2(0, h), new Vector2(0.5f, 1f));
        public static void Clear(Transform t) { for (int i = t.childCount - 1; i >= 0; i--) { var c = t.GetChild(i).gameObject; c.SetActive(false); UnityEngine.Object.Destroy(c); } }

        // ---------- drawing ----------
        public Image Paint(RectTransform r, string sprite, Color c, bool ray = false, float ppu = 1f)
        {
            var i = r.gameObject.AddComponent<Image>(); i.color = c; i.raycastTarget = ray;
            if (sprite != null) { i.sprite = T.Get(sprite); if (i.sprite != null && i.sprite.border.sqrMagnitude > 0f) { i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = ppu; } }
            return i;
        }
        public static UIGradient Gradient(Graphic g, Color top, Color bottom) { g.color = new Color(1f, 1f, 1f, g.color.a); var u = g.gameObject.AddComponent<UIGradient>(); u.top = top; u.bottom = bottom; return u; }
        /// <summary>Glass plate with a bright border. Returns the border so that callers can recolour it.</summary>
        public Image Glass(RectTransform r, float radius, Color top, Color bottom, Color line, bool glow = false, bool ray = true)
        {
            float k = 44f / radius; if (glow) { float m = 36f / k; Paint(Fill(r, "Halo", -m, -m, -m, -m), "ui_halo", new Color(line.r, line.g, line.b, 0.55f), false, k * 0.68f); }
            Gradient(Paint(Fill(r, "Body"), "ui_round", Color.white, ray, k), top, bottom); Paint(Fill(r, "Gloss"), "ui_gloss", new Color(1, 1, 1, 0.16f), false, k); return Paint(Fill(r, "Frame"), "ui_frame", line, false, k * 0.77f);
        }
        public Image Panel(RectTransform r) => Glass(r, 52, T.panelTop, T.panelBottom, T.line, true);
        public Image Card(RectTransform r, bool ray = true) => Glass(r, 34, T.cardTop, T.cardBottom, A(T.line, 0.5f), false, ray);
        public static Color A(Color c, float a) { c.a = a; return c; }

        public TextMeshProUGUI Text(Transform p, string s, float size, Color c, float ax, float ay, float x, float y, float w, float h, TextAlignmentOptions al = TextAlignmentOptions.Center, bool wrap = false)
        {
            var t = At(p, "Text", ax, ay, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>(); t.font = T.font; t.fontSize = size; t.color = c; t.alignment = al; t.raycastTarget = false; t.fontStyle = FontStyles.Bold;
            t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap; t.enableAutoSizing = true; t.fontSizeMax = size; t.fontSizeMin = size * 0.45f; t.text = s; return t;
        }
        /// <summary>Slanted headline with a dark drop shadow.</summary>
        public TextMeshProUGUI Title(Transform p, string s, float size, Color top, Color bottom, float ax, float ay, float x, float y, float w, float h, out TextMeshProUGUI shadow)
        {
            shadow = Text(p, s, size, A(T.deep, 0.85f), ax, ay, x + size * 0.03f, y - size * 0.07f, w, h); var t = Text(p, s, size, Color.white, ax, ay, x, y, w, h); shadow.fontStyle = t.fontStyle = FontStyles.Bold | FontStyles.Italic; t.enableVertexGradient = true; t.colorGradient = new VertexGradient(top, top, bottom, bottom); return t;
        }
        public Image Icon(Transform p, string n, Color c, float ax, float ay, float x, float y, float s) { var i = Paint(At(p, n, ax, ay, x, y, s, s), n, c); i.preserveAspect = true; return i; }
        /// <summary>Rendered picture when there is one, otherwise a tinted icon.</summary>
        public Image Picture(Transform p, Sprite pic, string fallback, Color c, float ax, float ay, float x, float y, float w, float h)
        {
            if (pic == null) return Icon(p, fallback, c, ax, ay, x, y, Mathf.Min(w, h) * 0.72f); var i = Paint(At(p, "Picture", ax, ay, x, y, w, h), null, Color.white); i.sprite = pic; i.preserveAspect = true; return i;
        }
        public Image CoinIcon(Transform p, Currency c, float ax, float ay, float x, float y, float s) => Picture(p, T.Find(c == Currency.Coins ? "pic_coin" : "pic_gem"), c == Currency.Coins ? "ic_coin" : "ic_gem", c == Currency.Coins ? T.gold : T.pink, ax, ay, x, y, s, s);

        // ---------- controls ----------
        /// <summary>Glossy button with a darker lip that reads as depth.</summary>
        public UIButton Button(Transform p, string n, string label, string icon, Color c, float ax, float ay, float x, float y, float w, float h, Action act, float font = 44f)
        {
            var r = At(p, n, ax, ay, x, y, w, h); float k = 88f / Mathf.Min(h, 150f); var b = r.gameObject.AddComponent<UIButton>(); b.Lip = Paint(Fill(r, "Lip", 0, -h * 0.075f, 0, h * 0.06f), "ui_round", Color.white, true, k); var face = Paint(Fill(r, "Face"), "ui_round", Color.white, true, k); b.Face = Gradient(face, c, c); Paint(Fill(r, "Gloss", 5, 5, 5, 4), "ui_gloss", new Color(1, 1, 1, 0.75f), false, k * 1.1f); Paint(Fill(r, "Edge"), "ui_frame", new Color(1, 1, 1, 0.34f), false, k * 0.77f);
            bool both = label != null && icon != null; if (icon != null) b.Icon = Icon(r, icon, Color.white, both ? 0f : 0.5f, 0.5f, both ? h * 0.55f : 0f, 0f, h * (both ? 0.48f : 0.54f));
            if (label != null) { b.Label = Text(r, label, font, Color.white, 0.5f, 0.5f, both ? h * 0.26f : 0f, 0f, w - (both ? h * 1.05f : Mathf.Min(44f, h * 0.3f)), h * 0.8f); b.Label.name = "Label"; }
            Tint(b, c); b.Clicked += () => { click?.Invoke(); act?.Invoke(); }; return b;
        }
        /// <summary>Recolours a button.</summary>
        public void Tint(UIButton b, Color c)
        {
            Color.RGBToHSV(c, out var hu, out var sa, out var va); b.Lip.color = Color.HSVToRGB(hu, Mathf.Min(1f, sa * 1.1f), va * 0.6f); b.Face.top = Color.Lerp(c, Color.white, 0.2f); b.Face.bottom = Color.HSVToRGB(hu, sa, va * 0.86f); b.Face.GetComponent<Graphic>().SetVerticesDirty();
            var ink = c == T.gold ? T.deep : c == T.grey ? A(T.text, 0.6f) : Color.white; if (b.Label != null) b.Label.color = ink; if (b.Icon != null) b.Icon.color = ink;
        }
        /// <summary>Changes text, colour and whether a button reacts.</summary>
        public void Set(UIButton b, string label, Color c, bool active) { b.Label.text = label; b.Interactable = active; Tint(b, active ? c : T.grey); }

        /// <summary>Balance pill used for currencies.</summary>
        public TextMeshProUGUI Pill(Transform p, Currency c, float ax, float ay, float x, float y, float w)
        {
            var r = At(p, "Pill", ax, ay, x, y, w, 80); Dark(r); CoinIcon(r, c, 0f, 0.5f, 38, 0, 72); return Text(r, "0", 40, T.text, 0.5f, 0.5f, 24, 0, w - 104, 60);
        }
        /// <summary>Translucent dark plate for text above the 3D view.</summary>
        public void Dark(RectTransform r, float radius = 40f) { Paint(Fill(r, "Bg"), "ui_round", A(T.deep, 0.66f), false, 44f / radius); Paint(Fill(r, "Edge"), "ui_frame", A(T.line, 0.4f), false, 34f / radius); }
        /// <summary>Horizontal progress bar; returns the fill, driven through its anchorMax.x.</summary>
        public RectTransform Bar(Transform p, Color c, float ax, float ay, float x, float y, float w, float h)
        {
            var r = At(p, "Bar", ax, ay, x, y, w, h); Paint(Fill(r, "Bg"), "ui_round", A(T.deep, 0.85f), false, 88f / h); var f = Fill(Fill(r, "Area", 3, 3, 3, 3), "Fill"); Gradient(Paint(f, "ui_round", Color.white, false, 88f / h), Color.Lerp(c, Color.white, 0.3f), c); return f;
        }
        public static void SetBar(RectTransform f, float v) { v = Mathf.Clamp01(v); f.gameObject.SetActive(v > 0.005f); f.anchorMax = new Vector2(Mathf.Max(0.06f, v), 1f); }

        /// <summary>Invisible full screen layer that fades, with an optional dimmed background.</summary>
        public UIPanel Layer(Transform p, string n, float dim) { var r = Fill(p, n); r.gameObject.AddComponent<CanvasGroup>(); if (dim > 0f) Paint(Fill(r, "Dim", -400, -400, -400, -400), null, A(T.deep, dim), true); return r.gameObject.AddComponent<UIPanel>(); }
        /// <summary>Centred dialog with a ribbon title.</summary>
        public RectTransform Modal(UIPanel p, float w, float h, string title, Action close = null)
        {
            var r = At(p.transform, "Card", 0.5f, 0.5f, 0, 0, w, h); Panel(r); p.Slide = r; Ribbon(r, title, w * 0.72f, 0); if (close != null) Button(r, "Close", null, "ic_close", T.coral, 1, 1, -34, -30, 100, 100, close); return r;
        }
        public TextMeshProUGUI Ribbon(Transform r, string title, float w, float y) { var b = At(r, "Ribbon", 0.5f, 1, 0, y, w, 118); Glass(b, 40, T.blue, T.navy, T.aqua, true); var t = Text(b, title, 58, T.text, 0.5f, 0.5f, 0, 0, w - 70, 90); t.name = "Title"; t.characterSpacing = 3; return t; }
        public RectTransform Scroll(Transform p, float l, float b, float rr, float t, out RectTransform content)
        {
            var v = Fill(p, "Scroll", l, b, rr, t); Paint(v, null, new Color(1, 1, 1, 0.004f), true); v.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(0, 18); var s = v.gameObject.AddComponent<ScrollRect>();
            content = Rect(v, "Content", new Vector2(0, 1), Vector2.one, Vector2.zero, Vector2.zero, new Vector2(0.5f, 1f)); s.content = content; s.viewport = v; s.horizontal = false; s.scrollSensitivity = 30f; return v;
        }
        /// <summary>Row of tabs. The returned action marks one as selected.</summary>
        public Action<int> Tabs(Transform p, string[] names, float y, float width, float h, Action<int> pick, float font = 34f)
        {
            int n = names.Length; float w = width / n; var tabs = new UIButton[n]; for (int i = 0; i < n; i++) { int q = i; tabs[i] = Button(p, "Tab" + i, names[i], null, T.navy, 0.5f, 1, (i - (n - 1) * 0.5f) * w, -y, w - 12, h, () => pick(q), font); }
            return sel => { for (int i = 0; i < n; i++) { Tint(tabs[i], i == sel ? T.blue : T.navy); tabs[i].Label.color = i == sel ? T.text : T.muted; } };
        }
    }

    /// <summary>A full screen page with a title, a back button and both balances.</summary>
    public abstract class PageView
    {
        protected readonly UIKit K; protected readonly UITheme T; protected readonly GameManager Game; public readonly UIPanel Panel; private readonly TextMeshProUGUI coins, gems;
        /// <summary>Raised when the page closes.</summary>
        public event Action Closed;
        protected PageView(UIKit k, Transform root, GameManager g, string name, string title, bool solid)
        {
            K = k; T = k.T; Game = g; Panel = k.Layer(root, name, 0f); var p = Panel.transform;
            if (solid) { var bg = UIKit.Fill(p, "Back", -400, -400, -400, -400); UIKit.Gradient(k.Paint(bg, null, Color.white, true), T.panelTop, T.deep); }
            k.Button(p, "Back", null, "ic_back", T.blue, 0, 1, 84, -84, 108, 108, Close); var t = k.Text(p, title, 56, T.text, 0, 1, 330, -84, 350, 80, TextAlignmentOptions.Left); t.characterSpacing = 2; coins = k.Pill(p, Currency.Coins, 1, 1, -376, -84, 270); gems = k.Pill(p, Currency.Gems, 1, 1, -120, -84, 208);
        }
        public bool Open => Panel.Shown;
        public virtual void Show() { Panel.Show(true); Refresh(); }
        public virtual void Close() { if (!Panel.Shown) return; Panel.Show(false); Closed?.Invoke(); }
        /// <summary>Redraws from the player's data.</summary>
        public virtual void Refresh() { coins.text = Game.Store.Coins.ToString("N0"); gems.text = Game.Store.Gems.ToString("N0"); }
    }
}

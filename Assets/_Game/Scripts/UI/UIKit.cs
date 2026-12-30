using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EndlessRunner
{
    /// <summary>Builds consistently styled widgets.</summary>
    public sealed class UIKit
    {
        public readonly UITheme T; private readonly Action click;
        public UIKit(UITheme theme, Action onClick) { T = theme; click = onClick; }

        public static RectTransform Rect(Transform p, string n, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            var r = new GameObject(n, typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(p, false); r.anchorMin = aMin; r.anchorMax = aMax; r.pivot = pivot ?? new Vector2(0.5f, 0.5f); r.anchoredPosition = pos; r.sizeDelta = size; return r;
        }
        public static RectTransform At(Transform p, string n, float ax, float ay, float x, float y, float w, float h) { var a = new Vector2(ax, ay); return Rect(p, n, a, a, new Vector2(x, y), new Vector2(w, h)); }
        public static RectTransform Fill(Transform p, string n, float l = 0, float b = 0, float r = 0, float t = 0) { var x = Rect(p, n, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); x.offsetMin = new Vector2(l, b); x.offsetMax = new Vector2(-r, -t); return x; }

        public Image Paint(RectTransform r, string sprite, Color c, bool ray = false, float ppu = 1f)
        {
            var i = r.gameObject.AddComponent<Image>(); i.color = c; i.raycastTarget = ray;
            if (sprite != null) { i.sprite = T.Get(sprite); if (i.sprite != null && i.sprite.border.sqrMagnitude > 0f) { i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = ppu; } }
            return i;
        }
        public static void Gradient(Graphic g, Color top, Color bottom) { g.color = new Color(1f, 1f, 1f, g.color.a); var u = g.gameObject.AddComponent<UIGradient>(); u.top = top; u.bottom = bottom; }
        /// <summary>Rounded card with a soft drop shadow.</summary>
        public Image Card(RectTransform r, Color c, float radius = 1f, bool ray = true) { var s = Fill(r, "Shadow", -30, -42, -30, -18); Paint(s, "ui_shadow", new Color(0.1f, 0.05f, 0.25f, 0.38f)); return Paint(Fill(r, "Body"), "ui_round", c, ray, radius); }
        public TextMeshProUGUI Text(Transform p, string s, float size, Color c, float ax, float ay, float x, float y, float w, float h, TextAlignmentOptions al = TextAlignmentOptions.Center)
        {
            var t = At(p, "Text", ax, ay, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>(); t.font = T.font; t.fontSize = size; t.color = c; t.alignment = al; t.raycastTarget = false; t.fontStyle = FontStyles.Bold; t.textWrappingMode = TextWrappingModes.Normal;
            t.enableAutoSizing = true; t.fontSizeMax = size; t.fontSizeMin = size * 0.5f; t.text = s; return t;
        }
        public Image Icon(Transform p, string n, Color c, float ax, float ay, float x, float y, float s) { var i = Paint(At(p, n, ax, ay, x, y, s, s), n, c); i.preserveAspect = true; return i; }
        /// <summary>Gradient button with a darker lip that reads as depth.</summary>
        public UIButton Button(Transform p, string n, string label, string icon, Color c, float ax, float ay, float x, float y, float w, float h, Action act, float font = 44f)
        {
            var r = At(p, n, ax, ay, x, y, w, h); Color.RGBToHSV(c, out var hu, out var sa, out var va); var dark = Color.HSVToRGB(hu, Mathf.Min(1f, sa * 1.08f), va * 0.72f); var light = Color.Lerp(c, Color.white, 0.22f);
            Paint(Fill(r, "Lip", 0, -h * 0.07f, 0, h * 0.06f), "ui_round", dark, true, 88f / Mathf.Min(h, 176f)); var face = Paint(Fill(r, "Face"), "ui_round", Color.white, true, 88f / Mathf.Min(h, 176f)); Gradient(face, light, c);
            bool both = !string.IsNullOrEmpty(label) && icon != null; float s = h * (both ? 0.46f : 0.52f); var ink = c == T.gold || c == T.card ? T.ink : Color.white;
            if (icon != null) Icon(r, icon, ink, both ? 0f : 0.5f, 0.5f, both ? h * 0.52f : 0f, 0f, s);
            if (!string.IsNullOrEmpty(label)) { var t = Text(r, label, font, ink, 0.5f, 0.5f, both ? h * 0.24f : 0f, 0f, w - (both ? h * 0.95f : 40f), h * 0.8f); t.textWrappingMode = TextWrappingModes.NoWrap; t.name = "Label"; }
            var b = r.gameObject.AddComponent<UIButton>(); b.Clicked += () => { click?.Invoke(); act(); }; return b;
        }
        /// <summary>Icon and number pill used for currencies.</summary>
        public TextMeshProUGUI Pill(Transform p, string icon, Color ic, float ax, float ay, float x, float y, float w)
        {
            var r = At(p, "Pill", ax, ay, x, y, w, 84); Paint(Fill(r, "Bg"), "ui_round", new Color(0.14f, 0.09f, 0.3f, 0.72f), false, 1.05f); Icon(r, icon, ic, 0f, 0.5f, 46, 0, 58); return Text(r, "0", 42, Color.white, 0.5f, 0.5f, 30, 0, w - 110, 70);
        }
        /// <summary>Horizontal progress bar; returns the fill, driven through its anchorMax.x.</summary>
        public RectTransform Bar(Transform p, Color c, float ax, float ay, float x, float y, float w, float h)
        {
            var r = At(p, "Bar", ax, ay, x, y, w, h); Paint(Fill(r, "Bg"), "ui_round", new Color(0.14f, 0.09f, 0.3f, 0.16f), false, 88f / h); var f = Fill(r, "Fill"); Paint(f, "ui_round", c, false, 88f / h); return f;
        }
        public static void SetBar(RectTransform f, float v) { v = Mathf.Clamp01(v); f.gameObject.SetActive(v > 0.02f); f.anchorMax = new Vector2(Mathf.Max(0.06f, v), 1f); }
        public UIPanel Panel(Transform p, string n, float dim) { var r = Fill(p, n); r.gameObject.AddComponent<CanvasGroup>(); if (dim > 0f) Paint(Fill(r, "Dim", -400, -400, -400, -400), null, new Color(0.09f, 0.05f, 0.2f, dim), true); return r.gameObject.AddComponent<UIPanel>(); }
        public RectTransform Scroll(Transform p, float l, float b, float rr, float t, out RectTransform content)
        {
            var v = Fill(p, "Scroll", l, b, rr, t); Paint(v, null, new Color(1, 1, 1, 0.004f), true); v.gameObject.AddComponent<RectMask2D>(); var s = v.gameObject.AddComponent<ScrollRect>();
            content = Rect(v, "Content", new Vector2(0, 1), Vector2.one, Vector2.zero, Vector2.zero, new Vector2(0.5f, 1f)); s.content = content; s.viewport = v; s.horizontal = false; s.scrollSensitivity = 30f; return v;
        }
    }
}

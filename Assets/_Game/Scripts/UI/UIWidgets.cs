using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EndlessRunner
{
    /// <summary>Vertical vertex colour gradient for any graphic.</summary>
    [RequireComponent(typeof(Graphic))]
    public sealed class UIGradient : BaseMeshEffect
    {
        public Color top = Color.white, bottom = Color.white;
        private static readonly List<UIVertex> Verts = new List<UIVertex>(256);
        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0) return;
            Verts.Clear(); vh.GetUIVertexStream(Verts); float lo = float.MaxValue, hi = float.MinValue;
            for (int i = 0; i < Verts.Count; i++) { lo = Mathf.Min(lo, Verts[i].position.y); hi = Mathf.Max(hi, Verts[i].position.y); }
            for (int i = 0; i < Verts.Count; i++) { var v = Verts[i]; v.color = (Color)v.color * Color.Lerp(bottom, top, (v.position.y - lo) / Mathf.Max(0.001f, hi - lo)); Verts[i] = v; }
            vh.Clear(); vh.AddUIVertexTriangleStream(Verts);
        }
    }

    /// <summary>Button with press scaling. Ignores time scale so it works while paused.</summary>
    public sealed class UIButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        public event Action Clicked; public UIGradient Face; public Image Lip, Icon; public TMPro.TextMeshProUGUI Label; public bool Interactable = true; public bool Pulse; private float scale = 1f, target = 1f;
        public void OnPointerDown(PointerEventData e) { if (Interactable) target = 0.92f; }
        public void OnPointerUp(PointerEventData e) => target = 1f;
        public void OnPointerClick(PointerEventData e) => Click();
        /// <summary>Invokes the button, also from tests.</summary>
        public void Click() { if (Interactable) Clicked?.Invoke(); }
        private void OnDisable() { scale = target = 1f; transform.localScale = Vector3.one; }
        private void Update()
        {
            float t = target + (Pulse && target >= 1f ? Mathf.Sin(Time.unscaledTime * 3.2f) * 0.018f : 0f);
            if (Mathf.Approximately(scale, t)) return;
            scale = Mathf.Lerp(scale, t, 1f - Mathf.Exp(-22f * Time.unscaledDeltaTime)); if (Mathf.Abs(scale - t) < 0.0005f) scale = t; transform.localScale = new Vector3(scale, scale, 1f);
        }
    }

    /// <summary>Lets a card grow into place when a page opens.</summary>
    public sealed class UIPop : MonoBehaviour
    {
        public float Delay; private float t;
        private void Start() => transform.localScale = Vector3.one * 0.7f;
        private void Update() { t += Time.unscaledDeltaTime; float x = Mathf.Clamp01((t - Delay) / 0.24f) - 1f; transform.localScale = Vector3.one * (0.7f + 0.3f * (1f + 2.2f * x * x * x + 1.2f * x * x)); if (x >= 0f) { transform.localScale = Vector3.one; Destroy(this); } }
    }

    /// <summary>Slow floating movement, as if the element were in water.</summary>
    public sealed class UIFloat : MonoBehaviour
    {
        public float Height = 8f, Turn = 1.2f, Rate = 1.1f; private RectTransform r; private Vector2 home; private Quaternion rest;
        private void Awake() { r = (RectTransform)transform; home = r.anchoredPosition; rest = r.localRotation; }
        private void Update() { float a = Time.unscaledTime * Rate; r.anchoredPosition = home + Vector2.up * (Mathf.Sin(a) * Height); r.localRotation = rest * Quaternion.Euler(0f, 0f, Mathf.Sin(a * 0.7f) * Turn); }
    }

    /// <summary>The runner in the menu: a drag turns it, a tap makes it react.</summary>
    public sealed class HeroTouch : MonoBehaviour, IDragHandler, IPointerDownHandler, IPointerClickHandler
    {
        public event Action<float> Dragged; public event Action Tapped;
        public void OnPointerDown(PointerEventData e) { }
        public void OnDrag(PointerEventData e) => Dragged?.Invoke(e.delta.x / Mathf.Max(1, Screen.width));
        public void OnPointerClick(PointerEventData e) { if (!e.dragging) Tap(); }
        public void Tap() => Tapped?.Invoke();
    }

    /// <summary>Turns horizontal drags into rotation of the menu runner.</summary>
    public sealed class DragArea : MonoBehaviour, IDragHandler, IPointerDownHandler { public event Action<float> Dragged; public void OnPointerDown(PointerEventData e) { } public void OnDrag(PointerEventData e) => Dragged?.Invoke(e.delta.x / Mathf.Max(1, Screen.width)); }

    /// <summary>Keeps content inside the display cutout.</summary>
    public sealed class SafeArea : MonoBehaviour
    {
        private Rect last;
        private void OnEnable() => Fit();
        private void OnRectTransformDimensionsChange() => Fit();
        private void Fit()
        {
            var a = Screen.safeArea; if (a == last || Screen.width == 0) return; last = a; var r = (RectTransform)transform;
            r.anchorMin = new Vector2(a.xMin / Screen.width, a.yMin / Screen.height); r.anchorMax = new Vector2(a.xMax / Screen.width, a.yMax / Screen.height); r.offsetMin = r.offsetMax = Vector2.zero;
        }
    }

    /// <summary>Fades and slides one screen.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class UIPanel : MonoBehaviour
    {
        private CanvasGroup group; private float a; private bool shown; public RectTransform Slide; public float SlideDistance = 90f; private Vector2 home; private bool ready;
        public bool Shown => shown;
        /// <summary>Moves the resting position of the sliding card.</summary>
        public void SetHome(Vector2 p) { Init(); home = p; }
        private void Init() { if (ready) return; ready = true; group = GetComponent<CanvasGroup>(); if (Slide != null) home = Slide.anchoredPosition; }
        public void Show(bool on, bool instant = false)
        {
            Init(); shown = on; if (on) gameObject.SetActive(true); group.interactable = group.blocksRaycasts = on;
            if (instant) { a = on ? 1f : 0f; Apply(); if (!on) gameObject.SetActive(false); }
        }
        private void Update()
        {
            float t = shown ? 1f : 0f; if (Mathf.Approximately(a, t)) { if (!shown) gameObject.SetActive(false); return; }
            a = Mathf.MoveTowards(a, t, Time.unscaledDeltaTime * (shown ? 4.5f : 7f)); Apply();
        }
        private void Apply() { float e = 1f - (1f - a) * (1f - a) * (1f - a); group.alpha = e; if (Slide != null) Slide.anchoredPosition = home - new Vector2(0f, (1f - e) * SlideDistance); }
    }
}

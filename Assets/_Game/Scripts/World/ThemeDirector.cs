using UnityEngine;

namespace EndlessRunner
{
    /// <summary>Blends water, fog, light, caustics and sun rays between worlds.</summary>
    public sealed class ThemeDirector : MonoBehaviour
    {
        private static readonly int Top = Shader.PropertyToID("_TopColor"), Horizon = Shader.PropertyToID("_HorizonColor"), Bottom = Shader.PropertyToID("_BottomColor"), Surface = Shader.PropertyToID("_Surface"), SunColor = Shader.PropertyToID("_SunColor"),
            Night = Shader.PropertyToID("_CR_Night"), Caustics = Shader.PropertyToID("_CR_Caustics"), GrainMap = Shader.PropertyToID("_CR_GrainMap"), CausticMap = Shader.PropertyToID("_CR_CausticMap"), Rays = Shader.PropertyToID("_CR_Rays"), Curve = Shader.PropertyToID("_CR_Curve");
        private struct Look { public Color Top, Hor, Bot, Fog, Sun, ASky, AEq, AGr, Ray; public float Glow, Surf, Caus, FogA, FogB, Int; public Quaternion Rot; }
        [SerializeField] private Light sun;
        [SerializeField] private Material sky;
        [SerializeField] private Texture2D causticMap, grainMap;
        [SerializeField] private Transform rays;
        [SerializeField] private float blendTime = 3f;
        private Material skyInstance; private Look from, now, to; private float t = 1f;
        private bool menu;
        /// <summary>In the menu the runner faces the camera, so the sun moves behind the camera.</summary>
        public bool MenuLight { get => menu; set { if (menu == value) return; menu = value; if (sun != null) Aim(); } }
        private void Aim() { var e = now.Rot.eulerAngles; sun.transform.rotation = menu ? Quaternion.Euler(38f, 180f + (e.y > 180f ? -28f : 28f), 0f) : now.Rot; }
        /// <summary>0 is the normal view, 1 is the darkness of the abyss without a lantern.</summary>
        public float Darkness { get; set; }
        private float shownDark = -1f;
        private void Fog(float dt)
        {
            float d = Mathf.MoveTowards(Mathf.Max(0f, shownDark), Darkness, dt * 0.7f); if (Mathf.Approximately(d, shownDark) && t >= 1f) return; shownDark = d; RenderSettings.fogStartDistance = Mathf.Lerp(now.FogA, 6f, d); RenderSettings.fogEndDistance = Mathf.Lerp(now.FogB, 58f, d);
        }
        public ThemeConfig Current { get; private set; }
        /// <summary>Raised when a new world begins.</summary>
        public event System.Action<ThemeConfig> Changed;

        /// <summary>Sun rays cost fill rate, so the lowest tier hides them.</summary>
        public void SetRays(bool on) { if (rays != null) rays.gameObject.SetActive(on); }

        public void Set(ThemeConfig c, bool instant)
        {
            if (c == null || c == Current && !instant) return;
            bool isNew = Current != c; Current = c; from = now; var ray = c.rayColor * c.rays; ray.a = c.rays;
            to = new Look { Top = c.skyTop, Hor = c.skyHorizon, Bot = c.skyBottom, Fog = c.fogColor, Sun = c.sunColor, ASky = c.ambientSky, AEq = c.ambientEquator, AGr = c.ambientGround, Ray = ray,
                Glow = c.glow, Surf = c.surface, Caus = c.caustics, FogA = c.fogStart, FogB = c.fogEnd, Int = c.sunIntensity, Rot = Quaternion.Euler(c.sunRotation) };
            t = instant ? 1f : 0f; if (instant) { now = to; Apply(); Darkness = 0f; shownDark = 0f; }
            if (isNew) Changed?.Invoke(c);
        }

        public void Tick(float playerZ, float dt)
        {
            // The ray mesh repeats every 40 m, so moving it in whole steps keeps it fixed in the world.
            if (rays != null) rays.position = new Vector3(0f, 0f, Mathf.Floor(playerZ / 40f) * 40f);
            if (t >= 1f) { Fog(dt); return; }
            t = Mathf.Min(1f, t + dt / blendTime); float k = Mathf.SmoothStep(0f, 1f, t);
            now.Top = Color.Lerp(from.Top, to.Top, k); now.Hor = Color.Lerp(from.Hor, to.Hor, k); now.Bot = Color.Lerp(from.Bot, to.Bot, k); now.Fog = Color.Lerp(from.Fog, to.Fog, k); now.Ray = Color.Lerp(from.Ray, to.Ray, k);
            now.Sun = Color.Lerp(from.Sun, to.Sun, k); now.ASky = Color.Lerp(from.ASky, to.ASky, k); now.AEq = Color.Lerp(from.AEq, to.AEq, k); now.AGr = Color.Lerp(from.AGr, to.AGr, k);
            now.Glow = Mathf.Lerp(from.Glow, to.Glow, k); now.Surf = Mathf.Lerp(from.Surf, to.Surf, k); now.Caus = Mathf.Lerp(from.Caus, to.Caus, k); now.FogA = Mathf.Lerp(from.FogA, to.FogA, k); now.FogB = Mathf.Lerp(from.FogB, to.FogB, k);
            now.Int = Mathf.Lerp(from.Int, to.Int, k); now.Rot = Quaternion.Slerp(from.Rot, to.Rot, k); Apply(); Fog(dt);
        }

        private void Apply()
        {
            if (skyInstance == null && sky != null) { skyInstance = new Material(sky); RenderSettings.skybox = skyInstance; }
            if (skyInstance != null) { skyInstance.SetColor(Top, now.Top); skyInstance.SetColor(Horizon, now.Hor); skyInstance.SetColor(Bottom, now.Bot); skyInstance.SetFloat(Surface, now.Surf); skyInstance.SetColor(SunColor, now.Sun); }
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = now.Fog; RenderSettings.fogStartDistance = now.FogA; RenderSettings.fogEndDistance = now.FogB;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight; RenderSettings.ambientSkyColor = now.ASky; RenderSettings.ambientEquatorColor = now.AEq; RenderSettings.ambientGroundColor = now.AGr;
            Shader.SetGlobalFloat(Night, now.Glow); Shader.SetGlobalFloat(Caustics, now.Caus); Shader.SetGlobalTexture(CausticMap, causticMap); Shader.SetGlobalTexture(GrainMap, grainMap); Shader.SetGlobalColor(Rays, now.Ray); Shader.SetGlobalVector(Curve, new Vector4(0f, -0.0011f, 0f, 0f));
            if (sun != null) { sun.color = now.Sun; sun.intensity = now.Int; Aim(); }
        }
        private void OnDestroy() { if (skyInstance != null) Destroy(skyInstance); }
    }
}

using UnityEngine;

namespace EndlessRunner
{
    /// <summary>Blends sky, fog and lighting between themes.</summary>
    public sealed class ThemeDirector : MonoBehaviour
    {
        private static readonly int Top = Shader.PropertyToID("_TopColor"), Horizon = Shader.PropertyToID("_HorizonColor"), Bottom = Shader.PropertyToID("_BottomColor"),
            Stars = Shader.PropertyToID("_Stars"), Clouds = Shader.PropertyToID("_Clouds"), SunColor = Shader.PropertyToID("_SunColor"), Night = Shader.PropertyToID("_CR_Night");
        private struct Look { public Color Top, Hor, Bot, Fog, Sun, ASky, AEq, AGr; public float Stars, Clouds, FogA, FogB, Int; public Quaternion Rot; }
        [SerializeField] private Light sun;
        [SerializeField] private Material sky;
        [SerializeField] private float blendTime = 3f;
        private Material skyInstance; private Look from, now, to; private float t = 1f;
        public ThemeConfig Current { get; private set; }
        /// <summary>Raised when a new environment begins.</summary>
        public event System.Action<ThemeConfig> Changed;

        public void Set(ThemeConfig c, bool instant)
        {
            if (c == null || c == Current && !instant) return;
            bool isNew = Current != c; Current = c; from = now;
            to = new Look { Top = c.skyTop, Hor = c.skyHorizon, Bot = c.skyBottom, Fog = c.fogColor, Sun = c.sunColor, ASky = c.ambientSky, AEq = c.ambientEquator, AGr = c.ambientGround,
                Stars = c.stars, Clouds = c.clouds, FogA = c.fogStart, FogB = c.fogEnd, Int = c.sunIntensity, Rot = Quaternion.Euler(c.sunRotation) };
            t = instant ? 1f : 0f; if (instant) { now = to; Apply(); }
            if (isNew) Changed?.Invoke(c);
        }

        public void Tick(float dt)
        {
            if (t >= 1f) return;
            t = Mathf.Min(1f, t + dt / blendTime); float k = Mathf.SmoothStep(0f, 1f, t);
            now.Top = Color.Lerp(from.Top, to.Top, k); now.Hor = Color.Lerp(from.Hor, to.Hor, k); now.Bot = Color.Lerp(from.Bot, to.Bot, k); now.Fog = Color.Lerp(from.Fog, to.Fog, k);
            now.Sun = Color.Lerp(from.Sun, to.Sun, k); now.ASky = Color.Lerp(from.ASky, to.ASky, k); now.AEq = Color.Lerp(from.AEq, to.AEq, k); now.AGr = Color.Lerp(from.AGr, to.AGr, k);
            now.Stars = Mathf.Lerp(from.Stars, to.Stars, k); now.Clouds = Mathf.Lerp(from.Clouds, to.Clouds, k); now.FogA = Mathf.Lerp(from.FogA, to.FogA, k); now.FogB = Mathf.Lerp(from.FogB, to.FogB, k);
            now.Int = Mathf.Lerp(from.Int, to.Int, k); now.Rot = Quaternion.Slerp(from.Rot, to.Rot, k); Apply();
        }

        private void Apply()
        {
            if (skyInstance == null && sky != null) { skyInstance = new Material(sky); RenderSettings.skybox = skyInstance; }
            if (skyInstance != null)
            {
                skyInstance.SetColor(Top, now.Top); skyInstance.SetColor(Horizon, now.Hor); skyInstance.SetColor(Bottom, now.Bot);
                skyInstance.SetFloat(Stars, now.Stars); skyInstance.SetFloat(Clouds, now.Clouds); skyInstance.SetColor(SunColor, now.Sun);
            }
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = now.Fog; RenderSettings.fogStartDistance = now.FogA; RenderSettings.fogEndDistance = now.FogB;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight; RenderSettings.ambientSkyColor = now.ASky; RenderSettings.ambientEquatorColor = now.AEq; RenderSettings.ambientGroundColor = now.AGr;
            Shader.SetGlobalFloat(Night, now.Stars);
            if (sun != null) { sun.color = now.Sun; sun.intensity = now.Int; sun.transform.rotation = now.Rot; }
        }
        private void OnDestroy() { if (skyInstance != null) Destroy(skyInstance); }
    }
}

using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace EndlessRunner
{
    /// <summary>Applies one of three rendering tiers.</summary>
    public sealed class QualityManager : MonoBehaviour
    {
        [Serializable] public sealed class Tier { public bool postProcessing = true; public float particleDensity = 1f; public int animals = 10; public bool sunRays = true; }
        [SerializeField] private Tier[] tiers;
        [SerializeField] private Camera view;
        [SerializeField] private VfxManager vfx;
        [SerializeField] private AmbientLife life;
        [SerializeField] private ThemeDirector themes;
        private void Awake() { Application.targetFrameRate = 60; QualitySettings.vSyncCount = 0; Screen.sleepTimeout = SleepTimeout.NeverSleep; }
        public void Apply(QualityTier q)
        {
            if (tiers == null || tiers.Length == 0) return;
            var t = tiers[Mathf.Clamp((int)q, 0, tiers.Length - 1)];
            if (QualitySettings.names.Length == tiers.Length) QualitySettings.SetQualityLevel((int)q, true);
            QualitySettings.vSyncCount = 0;
            if (view != null) view.GetUniversalAdditionalCameraData().renderPostProcessing = t.postProcessing;
            if (vfx != null) vfx.SetDensity(t.particleDensity); if (life != null) life.SetLimit(t.animals); if (themes != null) themes.SetRays(t.sunRays);
        }
    }
}

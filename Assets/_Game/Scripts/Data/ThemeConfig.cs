using UnityEngine;

namespace EndlessRunner
{
    /// <summary>Complete look of one environment. Change the asset, not the code.</summary>
    [CreateAssetMenu(menuName = "Coral Rush/Theme")]
    public sealed class ThemeConfig : ScriptableObject
    {
        public string displayName;
        [Header("Sky")]
        public Color skyTop = Color.blue;
        public Color skyHorizon = Color.white;
        public Color skyBottom = Color.gray;
        [Range(0f, 1f)] public float stars;
        [Range(0f, 1f)] public float clouds = 0.5f;
        [Header("Fog")]
        public Color fogColor = Color.white;
        public float fogStart = 60f;
        public float fogEnd = 165f;
        [Header("Light")]
        public Color sunColor = Color.white;
        public float sunIntensity = 1.2f;
        public Vector3 sunRotation = new Vector3(45f, -35f, 0f);
        public Color ambientSky = Color.gray;
        public Color ambientEquator = Color.gray;
        public Color ambientGround = Color.gray;
        [Header("World")]
        [Tooltip("Interchangeable segments, each GameplayConfig.segmentLength long.")]
        public GameObject[] segments;
        [Tooltip("Optional per theme obstacle sets. Empty entries use the spawner defaults.")]
        public GameObject[] vehicles;
    }
}

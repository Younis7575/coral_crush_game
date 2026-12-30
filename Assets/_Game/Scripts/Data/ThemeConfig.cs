using System;
using UnityEngine;

namespace EndlessRunner
{
    /// <summary>Prefab choices for one cell type.</summary>
    [Serializable] public sealed class PrefabSet { public CellType type; public GameObject[] prefabs; }

    /// <summary>One world: its look, track pieces, obstacles, creatures and music. Change the asset, not the code.</summary>
    [CreateAssetMenu(menuName = "Coral Rush/World")]
    public sealed class ThemeConfig : ScriptableObject
    {
        public string id;
        public string displayName;
        public string tagline;
        [Tooltip("Player level that opens this world.")]
        public int unlockLevel = 1;
        public WorldTrait trait;
        [Tooltip("One sentence that explains the trait.")]
        public string traitText;
        public Sprite portrait;
        public AudioClip music;
        [Tooltip("Turns the blue of the interface toward this world. 0 keeps it, 0.1 is violet, -0.05 is turquoise.")]
        [Range(-0.5f, 0.5f)] public float uiHue;
        [Range(0.5f, 1.2f)] public float uiBrightness = 1f;
        [Header("Water")]
        public Color skyTop = Color.blue;
        public Color skyHorizon = Color.white;
        public Color skyBottom = Color.gray;
        [Tooltip("Strength of the glow map: 0 is a bright world, 1 is a dark one.")]
        [Range(0f, 1f)] public float glow;
        [Range(0f, 1f)] public float surface = 0.5f;
        [Range(0f, 2f)] public float caustics = 1f;
        [Range(0f, 1f)] public float rays = 0.5f;
        public Color rayColor = Color.white;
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
        [Header("Content")]
        [Tooltip("Interchangeable segments, each GameplayConfig.segmentLength long.")]
        public GameObject[] segments;
        public PrefabSet[] obstacles;
        [Tooltip("Decorative animals beside and above the track.")]
        public GameObject[] creatures;
    }
}

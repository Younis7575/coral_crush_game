using UnityEngine;

namespace EndlessRunner
{
    /// <summary>Particles that follow the runner.</summary>
    [CreateAssetMenu(menuName = "Coral Rush/Trail")]
    public sealed class TrailData : ShopItem
    {
        public Color colorA = Color.white, colorB = Color.cyan;
        [Range(4f, 60f)] public float rate = 18f;
        public float size = 0.22f;
    }
}

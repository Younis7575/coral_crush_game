using UnityEngine;

namespace EndlessRunner
{
    /// <summary>A small animal that swims beside the runner. Purely cosmetic, and it can be sent home again.</summary>
    [CreateAssetMenu(menuName = "Coral Rush/Companion")]
    public sealed class CompanionData : ShopItem
    {
        public Color accent = Color.white;
        [Tooltip("Model about half a metre long that looks along +Z.")]
        public GameObject prefab;
        [Tooltip("Height of the up and down movement in metres.")]
        public float bob = 0.1f;
        public float bobRate = 3f;
    }
}

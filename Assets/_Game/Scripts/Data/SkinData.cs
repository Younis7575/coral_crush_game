using UnityEngine;

namespace EndlessRunner
{
    /// <summary>Outfit colours that fit every runner.</summary>
    [CreateAssetMenu(menuName = "Coral Rush/Skin")]
    public sealed class SkinData : ShopItem
    {
        public Material material;
        public Color accent = Color.white;
    }
}

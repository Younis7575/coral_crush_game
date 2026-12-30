using UnityEngine;

namespace EndlessRunner
{
    /// <summary>A stackable item that is used up.</summary>
    [CreateAssetMenu(menuName = "Coral Rush/Consumable")]
    public sealed class ConsumableData : ShopItem
    {
        public string icon;
        public Color color = Color.white;
    }
}

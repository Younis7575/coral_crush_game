using UnityEngine;

namespace EndlessRunner
{
    /// <summary>One hoverboard design.</summary>
    [CreateAssetMenu(menuName = "Coral Rush/Hoverboard")]
    public sealed class HoverboardData : ShopItem
    {
        public Color trail = Color.cyan;
        public GameObject prefab;
    }
}

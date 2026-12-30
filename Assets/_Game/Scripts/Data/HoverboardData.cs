using UnityEngine;

namespace EndlessRunner
{
    /// <summary>One hoverboard design.</summary>
    [CreateAssetMenu(menuName = "Coral Rush/Hoverboard")]
    public sealed class HoverboardData : ScriptableObject
    {
        public string id;
        public string displayName;
        public int price;
        public Color trail = Color.cyan;
        public GameObject prefab;
    }
}

using System;
using UnityEngine;

namespace EndlessRunner
{
    /// <summary>Several rewards for one price. No timers: an offer stays as long as it is in the catalog.</summary>
    [CreateAssetMenu(menuName = "Coral Rush/Bundle")]
    public sealed class BundleData : ShopItem
    {
        [Serializable] public struct Entry { public string itemId; public int count; }
        public Entry[] items = Array.Empty<Entry>();
        public int coins;
        [Tooltip("Can be bought a single time.")]
        public bool oneTime;
        public string icon;
        public Color color = Color.white;
    }
}

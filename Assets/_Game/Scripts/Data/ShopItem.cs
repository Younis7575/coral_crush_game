using UnityEngine;

namespace EndlessRunner
{
    /// <summary>Anything with a price. The id is stored in the player's database, so it must never change after release.</summary>
    public abstract class ShopItem : ScriptableObject
    {
        public string id;
        public string displayName;
        public string tagline;
        public Rarity rarity;
        public Currency currency;
        public int price;
        [Tooltip("Player level needed to buy it. Items that are already owned stay owned.")]
        public int unlockLevel = 1;
        [Tooltip("Picture on shop cards.")]
        public Sprite portrait;
    }
}

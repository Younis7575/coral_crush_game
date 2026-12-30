using UnityEngine;

namespace EndlessRunner
{
    /// <summary>Everything that can be owned, upgraded, visited or completed.</summary>
    [CreateAssetMenu(menuName = "Coral Rush/Catalog")]
    public sealed class GameCatalog : ScriptableObject
    {
        public GameplayConfig gameplay;
        public EconomyConfig economy;
        public CharacterData[] characters;
        public SkinData[] skins;
        public TrailData[] trails;
        public HoverboardData[] boards;
        public CompanionData[] companions;
        public ConsumableData[] consumables;
        public BundleData[] bundles;
        public UpgradeData[] upgrades;
        [Tooltip("Worlds in unlock order.")]
        public ThemeConfig[] themes;
        [Tooltip("Pool of daily and weekly missions.")]
        public MissionData[] missions;
        public MissionData[] achievements;

        public UpgradeData Upgrade(string id) { if (upgrades != null) foreach (var u in upgrades) if (u != null && u.id == id) return u; return null; }
        public ConsumableData Consumable(string id) => Find(consumables, id);
        // A profile may name an item that a later version removed: the first entry is always safe to show.
        public CharacterData Character(string id) => Find(characters, id) ?? characters[0];
        public HoverboardData Board(string id) => Find(boards, id) ?? boards[0];
        public SkinData Skin(string id) => Find(skins, id) ?? skins[0];
        public TrailData Trail(string id) => Find(trails, id) ?? trails[0];
        /// <summary>The companion with this id, or null for none.</summary>
        public CompanionData Companion(string id) => Find(companions, id);
        /// <summary>True for items that this catalogue really sells.</summary>
        public bool Sells(ShopItem i) => i != null && !string.IsNullOrEmpty(i.id) && (Unique(i.id) == i || Find(consumables, i.id) == i || Find(bundles, i.id) == i);
        public int WorldIndex(string id) { for (int i = 0; i < themes.Length; i++) if (themes[i].id == id) return i; return 0; }
        /// <summary>A character, board, skin, trail or companion by id, or null.</summary>
        public ShopItem Unique(string id) { ShopItem i = Find(characters, id); if (i == null) i = Find(boards, id); if (i == null) i = Find(skins, id); if (i == null) i = Find(trails, id); if (i == null) i = Find(companions, id); return i; }
        // Returns a true null, so that the ?? operator above works with Unity objects.
        private static T Find<T>(T[] list, string id) where T : ShopItem { if (list != null) foreach (var x in list) if (x != null && x.id == id) return x; return null; }
    }
}

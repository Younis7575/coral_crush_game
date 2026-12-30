using UnityEngine;

namespace EndlessRunner
{
    /// <summary>Everything that can be owned, upgraded, visited or completed.</summary>
    [CreateAssetMenu(menuName = "Coral Rush/Catalog")]
    public sealed class GameCatalog : ScriptableObject
    {
        public GameplayConfig gameplay;
        public CharacterData[] characters;
        public HoverboardData[] boards;
        public UpgradeData[] upgrades;
        public ThemeConfig[] themes;
        public MissionData[] missions;
        public MissionData[] achievements;
        public int[] dailyRewards = { 100, 200, 300, 450, 600, 800, 1500 };
        public int reviveTokenPrice = 900;
        public int boardChargePrice = 300;

        public UpgradeData Upgrade(PowerUpType t) { foreach (var u in upgrades) if (u != null && u.type == t) return u; return null; }
        public CharacterData Character(string id) { foreach (var c in characters) if (c != null && c.id == id) return c; return characters[0]; }
        public HoverboardData Board(string id) { foreach (var b in boards) if (b != null && b.id == id) return b; return boards[0]; }
    }
}

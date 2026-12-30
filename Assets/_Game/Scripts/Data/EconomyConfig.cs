using System;
using UnityEngine;

namespace EndlessRunner
{
    /// <summary>Every number that decides how fast the player earns.</summary>
    [CreateAssetMenu(menuName = "Coral Rush/Economy")]
    public sealed class EconomyConfig : ScriptableObject
    {
        public const int MaxLevel = 60;
        [Serializable] public struct DailyReward { public int coins, gems; public string itemId; public int itemCount; }

        /// <summary>One step in bringing the reef back to life.</summary>
        [Serializable] public struct ReefStage { public string title, story, picture; public int pearls, coins, gems; }

        [Header("New profile")]
        public int startCoins = 250;
        public int startGems = 10;
        public int startRevives = 1;
        public int startBoardCharges = 3;
        [Header("Runs")]
        [Tooltip("Average metres between gems.")]
        public float gemInterval = 330f;
        [Tooltip("The bonus for ten coins in a row stops growing at this combo.")]
        public int comboCap = 50;
        public int comboBonus = 50;
        [Header("Levels")]
        public int firstLevelXp = 250;
        public int xpPerLevel = 120;
        [Header("Daily reward, days 1 to 7")]
        public DailyReward[] daily =
        {
            new DailyReward { coins = 300 }, new DailyReward { gems = 5 }, new DailyReward { coins = 600 }, new DailyReward { gems = 8 },
            new DailyReward { coins = 1000 }, new DailyReward { itemId = ItemId.HeadStart, itemCount = 2 }, new DailyReward { coins = 1500, gems = 15, itemId = ItemId.Revive, itemCount = 1 },
        };

        [Header("Reef restoration")]
        public float pearlInterval = 380f;
        public ReefStage[] reef =
        {
            Stage("First light", "A storm took the pearls and the reef fell asleep. The first ones bring back the sun.", "pic_pearl", 3, 200, 2),
            Stage("Bubble garden", "Small bubbles rise again between the grey corals.", "pic_trail_bubbles", 5, 300, 2),
            Stage("The clownfish return", "A little family found its old home and moved right in.", "pic_pal_clown", 8, 450, 3),
            Stage("Coral bloom", "Pink and orange spread over the rocks overnight.", "pic_trail_petals", 12, 600, 4),
            Stage("Seahorse meadow", "The sea grass is tall enough to hide in again.", "pic_pal_seahorse", 16, 800, 5),
            Stage("Old Shelly", "The turtle who remembers every storm is back.", "pic_pal_turtle", 20, 1000, 6),
            Stage("Shipwreck lanterns", "Someone lights the lamps of the sunken ship each evening.", "pic_bundle_starter", 25, 1200, 8),
            Stage("The golden shoal", "Hundreds of fish turn the water to gold.", "pic_trail_gold", 30, 1500, 10),
            Stage("Dance of the jellyfish", "They only dance where the water is healthy.", "pic_pal_jellypink", 36, 1800, 12),
            Stage("Road to the city", "The gates of the sunken city open for the reef.", "world_city", 42, 2200, 15),
            Stage("Song of the manta", "At night a glowing manta circles above the corals.", "pic_pal_mantaglow", 50, 2600, 20),
            Stage("The reef lives", "Every pearl is home. The shark swims past and leaves you in peace. For today.", "world_reef", 60, 5000, 40),
        };
        private static ReefStage Stage(string title, string story, string picture, int pearls, int coins, int gems) => new ReefStage { title = title, story = story, picture = picture, pearls = pearls, coins = coins, gems = gems };

        public int XpForNext(int level) => Math.Max(1, firstLevelXp + xpPerLevel * (level - 1));
        public int LevelCoins(int level) => Math.Min(3000, 100 + 50 * level);
        public int LevelGems(int level) => level % 5 == 0 ? 15 : 3;
        public int RunXp(float distance, int coins, int gems) => (int)Math.Min(100000, Math.Max(0f, distance) / 8f + coins / 2f + gems * 5f);
    }
}

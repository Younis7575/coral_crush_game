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

        public int XpForNext(int level) => Math.Max(1, firstLevelXp + xpPerLevel * (level - 1));
        public int LevelCoins(int level) => Math.Min(3000, 100 + 50 * level);
        public int LevelGems(int level) => level % 5 == 0 ? 15 : 3;
        public int RunXp(float distance, int coins, int gems) => (int)Math.Min(100000, Math.Max(0f, distance) / 8f + coins / 2f + gems * 5f);
    }
}

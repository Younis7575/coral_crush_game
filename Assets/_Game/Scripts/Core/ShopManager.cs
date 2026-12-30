using System;

namespace EndlessRunner
{
    /// <summary>Purchases, selection, upgrades and the daily reward.</summary>
    public sealed class ShopManager
    {
        private readonly GameCatalog catalog; private readonly SaveSystem save; private readonly Func<DateTime> clock;
        public ShopManager(GameCatalog c, SaveSystem s, Func<DateTime> now = null) { catalog = c; save = s; clock = now ?? (() => DateTime.Now); }
        /// <summary>Raised with the success of any purchase attempt.</summary>
        public event Action<bool> Purchased;
        public event Action SelectionChanged;

        public bool Owns(CharacterData c) => save.Data.characters.Contains(c.id);
        public bool Owns(HoverboardData b) => save.Data.boards.Contains(b.id);

        /// <summary>Selects an owned character, or buys and selects it.</summary>
        public bool BuyOrSelect(CharacterData c)
        {
            if (!Owns(c)) { if (!Pay(c.price)) return false; save.Data.characters.Add(c.id); }
            save.Data.character = c.id; save.Save(); SelectionChanged?.Invoke(); return true;
        }
        /// <summary>Selects an owned board, or buys and selects it.</summary>
        public bool BuyOrSelect(HoverboardData b)
        {
            if (!Owns(b)) { if (!Pay(b.price)) return false; save.Data.boards.Add(b.id); }
            save.Data.board = b.id; save.Save(); SelectionChanged?.Invoke(); return true;
        }
        public bool BuyUpgrade(PowerUpType t)
        {
            var u = catalog.Upgrade(t); int i = (int)t, cost = u != null ? u.CostFrom(save.Data.upgradeLevels[i]) : -1;
            if (cost < 0 || !Pay(cost)) return false;
            save.Data.upgradeLevels[i]++; save.Save(); return true;
        }
        public bool BuyReviveToken() { if (!Pay(catalog.reviveTokenPrice)) return false; save.Data.reviveTokens++; save.Save(); return true; }
        public bool BuyBoardCharge() { if (!Pay(catalog.boardChargePrice)) return false; save.Data.boardCharges++; save.Save(); return true; }

        private long Today => clock().Date.Ticks / TimeSpan.TicksPerDay;
        /// <summary>True once per calendar day. Turning the clock back never grants another reward.</summary>
        public bool DailyReady => Today > save.Data.lastDailyDay;
        /// <summary>Zero based day of the seven day cycle that would be claimed next.</summary>
        public int DailyIndex => (Today - save.Data.lastDailyDay > 1 ? 0 : save.Data.dailyStreak) % catalog.dailyRewards.Length;
        /// <summary>Claims today's reward and returns the coins granted, or 0.</summary>
        public int ClaimDaily()
        {
            if (!DailyReady) return 0;
            int i = DailyIndex, coins = catalog.dailyRewards[i];
            save.Data.coins += coins; save.Data.dailyStreak = i + 1; save.Data.lastDailyDay = Today;
            if (i == catalog.dailyRewards.Length - 1) save.Data.reviveTokens++;
            save.Save(); return coins;
        }
        private bool Pay(int price) { bool ok = save.TrySpend(price); Purchased?.Invoke(ok); return ok; }
    }
}

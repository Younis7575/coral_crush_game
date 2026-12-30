using System;
using System.Globalization;

namespace EndlessRunner
{
    /// <summary>The only place where items change hands: purchases, equipment, upgrades and the daily reward.</summary>
    public sealed class EconomyService
    {
        private const string DayFormat = "yyyy-MM-dd";
        private readonly GameCatalog catalog; private readonly PlayerStore store; private readonly Func<DateTime> clock;
        public EconomyService(GameCatalog c, PlayerStore s, Func<DateTime> now = null) { catalog = c; store = s; clock = now ?? (() => DateTime.Now); ReadDaily(); }

        /// <summary>Raised after every purchase attempt.</summary>
        public event Action<ShopItem, PurchaseResult> Purchased;
        public event Action SelectionChanged;

        /// <summary>Equipment slot of a unique item, or null for consumables and bundles.</summary>
        public static string SlotOf(ShopItem i) => i switch { CharacterData _ => Slots.Character, HoverboardData _ => Slots.Board, SkinData _ => Slots.Skin, TrailData _ => Slots.Trail, CompanionData _ => Slots.Companion, _ => null };
        public bool Owns(ShopItem i) => (SlotOf(i) != null || i is BundleData b && b.oneTime) && store.Owns(i.id);
        public bool IsEquipped(ShopItem i) { string s = SlotOf(i); return s != null && store.Equipped(s) == i.id; }
        /// <summary>True when the player has reached the level that an item asks for.</summary>
        public bool IsUnlocked(ShopItem i) => store.Level >= i.unlockLevel;
        public bool CanAfford(ShopItem i) => (i.currency == Currency.Coins ? store.Coins : store.Gems) >= i.price;

        /// <summary>Buys an item. Payment and delivery are one transaction; a new unique item is equipped as well.</summary>
        public PurchaseResult Buy(ShopItem i)
        {
            string slot = i == null ? null : SlotOf(i); var r = !catalog.Sells(i) || i.price < 0 ? PurchaseResult.NotAvailable : Owns(i) ? PurchaseResult.AlreadyOwned : !IsUnlocked(i) ? PurchaseResult.Locked : store.Write(() =>
            {
                store.Move(i.currency, -i.price, "purchase", i.id);
                if (slot != null) { store.Grant(i.id, slot); store.PutEquipped(slot, i.id); }
                else if (i is BundleData b)
                {
                    if (b.oneTime) store.Grant(b.id, "bundle"); store.Move(Currency.Coins, b.coins, "bundle", b.id);
                    foreach (var e in b.items) { var u = catalog.Unique(e.itemId); if (u == null) store.AddItem(e.itemId, e.count); else if (!store.Owns(u.id)) store.Grant(u.id, SlotOf(u)); }
                }
                else store.AddItem(i.id, 1);
            });
            Purchased?.Invoke(i, r); if (r == PurchaseResult.Success && slot != null) SelectionChanged?.Invoke(); return r;
        }

        /// <summary>Equips an owned item.</summary>
        public PurchaseResult Equip(ShopItem i) { var r = SlotOf(i) == null ? PurchaseResult.NotAvailable : store.Equip(SlotOf(i), i.id); if (r == PurchaseResult.Success) SelectionChanged?.Invoke(); return r; }

        /// <summary>Only companions can be taken off: the runner always needs an outfit and a board.</summary>
        public static bool CanTakeOff(ShopItem i) => i is CompanionData;
        public PurchaseResult TakeOff(ShopItem i) { var r = !CanTakeOff(i) || !IsEquipped(i) ? PurchaseResult.NotAvailable : store.Unequip(SlotOf(i)); if (r == PurchaseResult.Success) SelectionChanged?.Invoke(); return r; }

        public int LevelOf(UpgradeData u) => Math.Min(store.UpgradeLevel(u.id), u.Levels);
        /// <summary>Current effect of an upgrade track, or <paramref name="fallback"/> when the catalog has none.</summary>
        public float Value(string id, float fallback) { var u = catalog.Upgrade(id); return u == null ? fallback : u.Value(LevelOf(u)); }
        public PurchaseResult BuyUpgrade(UpgradeData u)
        {
            if (u == null || catalog.Upgrade(u.id) != u) { Purchased?.Invoke(null, PurchaseResult.NotAvailable); return PurchaseResult.NotAvailable; }
            int level = LevelOf(u), cost = u.CostFrom(level); var r = cost < 0 ? PurchaseResult.MaxLevel : store.Write(() => { store.Move(Currency.Coins, -cost, "upgrade", u.id); store.RaiseUpgrade(u.id, level); }); Purchased?.Invoke(null, r); return r;
        }

        // ---------- reef ----------
        /// <summary>Number of finished restoration steps.</summary>
        public int ReefStage => Math.Min(store.Quantity(ItemId.ReefStage), catalog.economy.reef.Length);
        public bool CanRestore => ReefStage < catalog.economy.reef.Length && store.Quantity(ItemId.Pearl) >= catalog.economy.reef[ReefStage].pearls;
        /// <summary>Spends pearls on the next step and pays its reward, all in one transaction.</summary>
        public PurchaseResult Restore()
        {
            int n = ReefStage; if (n >= catalog.economy.reef.Length) return PurchaseResult.MaxLevel; if (!CanRestore) return PurchaseResult.NotAvailable; var s = catalog.economy.reef[n];
            return store.Write(() =>
            {
                if (store.Database.Sql.Execute("UPDATE Inventory SET quantity=quantity-? WHERE item_id=? AND quantity>=?", s.pearls, ItemId.Pearl, s.pearls) != 1) PlayerStore.Decline(PurchaseResult.NotAvailable);
                store.Move(Currency.Coins, s.coins, "reef", s.title, "reef:" + n + ":coins"); store.Move(Currency.Gems, s.gems, "reef", s.title, "reef:" + n + ":gems"); store.AddItem(ItemId.ReefStage, 1);
            });
        }

        // ---------- worlds ----------
        public bool IsUnlocked(ThemeConfig w) => store.Level >= w.unlockLevel;
        public PurchaseResult SelectWorld(ThemeConfig w) => IsUnlocked(w) ? store.Equip(Slots.World, w.id) : PurchaseResult.Locked;

        // ---------- daily reward ----------
        private string lastDay = ""; private int streak;
        private string Today => clock().ToString(DayFormat, CultureInfo.InvariantCulture);
        private void ReadDaily() { var r = store.Database.Sql.Query("SELECT reward_day, streak FROM DailyRewards ORDER BY reward_day DESC LIMIT 1"); lastDay = r.Count == 0 ? "" : (string)r[0][0]; streak = r.Count == 0 ? 0 : Convert.ToInt32(r[0][1]); }
        /// <summary>True once per local calendar day. Turning the clock back never gives another reward.</summary>
        public bool DailyReady => string.CompareOrdinal(Today, lastDay) > 0;
        /// <summary>Streak that the next claim will have. A missed day starts again at 1.</summary>
        public int NextStreak => lastDay != "" && clock().Date.AddDays(-1).ToString(DayFormat, CultureInfo.InvariantCulture) == lastDay ? streak + 1 : 1;
        public int Streak => streak;
        /// <summary>Zero based day of the week cycle that would be claimed next, or that was claimed today.</summary>
        public int DailyIndex => ((DailyReady ? NextStreak : Math.Max(1, streak)) - 1) % catalog.economy.daily.Length;
        /// <summary>Claims today's reward once.</summary>
        public PurchaseResult ClaimDaily(out EconomyConfig.DailyReward reward)
        {
            var d = reward = catalog.economy.daily[DailyIndex]; if (!DailyReady) return PurchaseResult.AlreadyOwned; string day = Today; int next = NextStreak;
            var r = store.Write(() =>
            {
                if (store.Database.Sql.Execute("INSERT OR IGNORE INTO DailyRewards(reward_day, claimed_at, streak) VALUES(?,?,?)", day, GameDatabase.Now, next) != 1) PlayerStore.Decline(PurchaseResult.AlreadyOwned);
                store.Move(Currency.Coins, d.coins, "daily", day, "daily:" + day + ":coins"); store.Move(Currency.Gems, d.gems, "daily", day, "daily:" + day + ":gems"); if (!string.IsNullOrEmpty(d.itemId)) store.AddItem(d.itemId, d.itemCount);
            });
            ReadDaily(); return r;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace EndlessRunner
{
    /// <summary>Outcome of a purchase or claim.</summary>
    public enum PurchaseResult { Success, AlreadyOwned, NotEnoughCoins, NotEnoughGems, Locked, MaxLevel, NotAvailable, StorageError }

    /// <summary>What a run added to the profile the last time it was stored.</summary>
    public struct RunReward { public int Coins, Gems, Xp; public bool NewBest; }

    /// <summary>Equipment slots.</summary>
    public static class Slots { public const string Character = "character", Board = "board", Skin = "skin", Trail = "trail", Companion = "companion", World = "world"; }

    /// <summary>
    /// The player's data. Reads come from a cache; every write is one database transaction, and the cache
    /// changes only after that transaction is committed.
    /// </summary>
    public sealed class PlayerStore : IDisposable
    {
        public const string PlayerId = "local", DefaultCharacter = "younis", DefaultBoard = "tide", DefaultSkin = "skin_original", DefaultTrail = "trail_bubbles", DefaultWorld = "reef";
        public const int MaxCurrency = 999999999, MaxQuantity = 999;
        /// <summary>Thrown inside a transaction to undo it and report why.</summary>
        private sealed class Declined : Exception { public readonly PurchaseResult Why; public Declined(PurchaseResult why) { Why = why; } }

        private readonly GameDatabase db; private readonly Dictionary<string, string> equipped = new Dictionary<string, string>(), settings = new Dictionary<string, string>();
        private readonly Dictionary<string, int> items = new Dictionary<string, int>(), upgrades = new Dictionary<string, int>(); private readonly HashSet<string> characters = new HashSet<string>(), dirtySettings = new HashSet<string>();
        private readonly List<int> levelUps = new List<int>(); private readonly EconomyConfig rules;

        /// <summary>Opens the profile. Falls back to a temporary profile when storage is unusable, so the game always starts.</summary>
        public PlayerStore(EconomyConfig config, string file = null, string legacyJson = null)
        {
            rules = config; file ??= Path.Combine(Application.persistentDataPath, GameDatabase.FileName); legacyJson ??= Path.Combine(Path.GetDirectoryName(file) ?? "", "profile.json");
            try { db = new GameDatabase(file); Persistent = true; }
            catch (Exception e) when (e is SqlException || e is IOException || e is UnauthorizedAccessException) { Debug.LogError("Progress cannot be saved: " + e.Message); db = new GameDatabase(":memory:"); }
            if (db.Scalar("SELECT COUNT(*) FROM PlayerProfile") == 0) FirstInstall(legacyJson);
            try { Compact(); } catch (SqlException e) { Debug.LogWarning("Old records were not compacted: " + e.Message); }
            Refresh(); if (Persistent) db.Backup(true);
        }

        /// <summary>False when progress cannot be written on this device.</summary>
        public bool Persistent { get; }
        public GameDatabase Database => db;
        public int Coins { get; private set; }
        public int Gems { get; private set; }
        public int Level { get; private set; } = 1;
        public int Xp { get; private set; }
        public int BestScore { get; private set; }
        public int BestDistance { get; private set; }
        public double TotalDistance { get; private set; }
        /// <summary>Claimed daily and weekly missions. Every third star raises the score multiplier.</summary>
        public int Stars { get; private set; }
        /// <summary>Raised after every committed change.</summary>
        public event Action Changed;
        /// <summary>Raised once for each new level.</summary>
        public event Action<int> LevelUp;

        public bool Owns(string id) => characters.Contains(id) || items.TryGetValue(id, out int n) && n > 0;
        public int Quantity(string id) => items.TryGetValue(id, out int n) ? n : 0;
        public string Equipped(string slot) => equipped.TryGetValue(slot, out var v) ? v : null;
        public int UpgradeLevel(string id) => upgrades.TryGetValue(id, out int n) ? n : 0;

        // ---------- settings ----------
        public float GetFloat(string key, float fallback) => settings.TryGetValue(key, out var s) && float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) && !float.IsNaN(v) ? v : fallback;
        public int GetInt(string key, int fallback) => settings.TryGetValue(key, out var s) && int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : fallback;
        public bool GetBool(string key, bool fallback) => GetInt(key, fallback ? 1 : 0) != 0;
        /// <summary>Changes a setting in memory. <see cref="Flush"/> stores it, so dragging a slider does not write every frame.</summary>
        public void Set(string key, float value) => SetText(key, value.ToString("R", CultureInfo.InvariantCulture));
        public void Set(string key, int value) => SetText(key, value.ToString(CultureInfo.InvariantCulture));
        public void Set(string key, bool value) => Set(key, value ? 1 : 0);
        private void SetText(string key, string value) { if (settings.TryGetValue(key, out var old) && old == value) return; settings[key] = value; dirtySettings.Add(key); }
        /// <summary>Stores changed settings.</summary>
        public void Flush() { if (dirtySettings.Count > 0) Write(() => { }); }
        /// <summary>Flushes and refreshes the backup file. Called when the app loses focus.</summary>
        public void Suspend() { Flush(); if (Persistent) db.Backup(); }

        // ---------- transactions ----------
        /// <summary>Runs one atomic change. Nothing is stored and nothing changes in memory unless it returns Success.</summary>
        public PurchaseResult Write(Action body)
        {
            levelUps.Clear();
            try
            {
                db.InTransaction(() => { body(); foreach (var k in dirtySettings) db.Sql.Execute("INSERT OR REPLACE INTO Settings(setting_key, setting_value, updated_at) VALUES(?,?,?)", k, settings[k], GameDatabase.Now); });
            }
            catch (Declined d) { return d.Why; }
            catch (SqlException e) { Debug.LogError("Save failed: " + e.Message); return PurchaseResult.StorageError; }
            dirtySettings.Clear(); Refresh(); Changed?.Invoke(); foreach (int l in levelUps.ToArray()) LevelUp?.Invoke(l); return PurchaseResult.Success;
        }
        /// <summary>Cancels the running <see cref="Write"/>.</summary>
        public static void Decline(PurchaseResult why) => throw new Declined(why);

        /// <summary>Adds or removes currency and records it. Call inside <see cref="Write"/>. A repeated transaction id is refused.</summary>
        public void Move(Currency c, int amount, string type, string item, string transactionId = null)
        {
            if (amount == 0) return; if (amount < -MaxCurrency || amount > MaxCurrency) Decline(PurchaseResult.NotAvailable); string col = c == Currency.Coins ? "coins" : "gems";
            if (transactionId != null && db.Scalar("SELECT COUNT(*) FROM Transactions WHERE transaction_id=?", transactionId) > 0) Decline(PurchaseResult.AlreadyOwned);
            if (amount < 0) { if (db.Sql.Execute("UPDATE Wallet SET " + col + "=" + col + "-?, updated_at=? WHERE player_id=? AND " + col + ">=?", -amount, GameDatabase.Now, PlayerId, -amount) != 1) Decline(c == Currency.Coins ? PurchaseResult.NotEnoughCoins : PurchaseResult.NotEnoughGems); }
            else db.Sql.Execute("UPDATE Wallet SET " + col + "=MIN(" + col + "+?," + MaxCurrency + "), updated_at=? WHERE player_id=?", amount, GameDatabase.Now, PlayerId);
            db.Sql.Execute("INSERT INTO Transactions(transaction_id, type, currency, amount, item_id, created_at) VALUES(?,?,?,?,?,?)", transactionId ?? Guid.NewGuid().ToString("N"), type, col, amount, item, GameDatabase.Now);
        }
        /// <summary>Gives a unique item. Call inside <see cref="Write"/>; owning it already cancels the change.</summary>
        public void Grant(string id, string type)
        {
            if (Has(id, type)) Decline(PurchaseResult.AlreadyOwned);
            if (type == Slots.Character) db.Sql.Execute("INSERT OR REPLACE INTO Characters(character_id, owned, unlocked_at) VALUES(?,1,?)", id, GameDatabase.Now);
            else db.Sql.Execute("INSERT OR REPLACE INTO Inventory(item_id, item_type, quantity, acquired_at) VALUES(?,?,1,?)", id, type, GameDatabase.Now);
        }
        private bool Has(string id, string type) => type == Slots.Character ? db.Scalar("SELECT owned FROM Characters WHERE character_id=?", id) == 1 : db.Scalar("SELECT quantity FROM Inventory WHERE item_id=?", id) > 0;
        /// <summary>Adds stackable items. Call inside <see cref="Write"/>.</summary>
        public void AddItem(string id, int count)
        {
            if (count <= 0) return;
            if (db.Sql.Execute("UPDATE Inventory SET quantity=MIN(quantity+?," + MaxQuantity + ") WHERE item_id=?", count, id) == 0) db.Sql.Execute("INSERT INTO Inventory(item_id, item_type, quantity, acquired_at) VALUES(?,'consumable',?,?)", id, Math.Min(count, MaxQuantity), GameDatabase.Now);
        }
        /// <summary>Uses up stackable items. Returns false, changing nothing, when there are too few.</summary>
        public bool Consume(string id, int count = 1) => count > 0 && Write(() => { if (db.Sql.Execute("UPDATE Inventory SET quantity=quantity-? WHERE item_id=? AND quantity>=?", count, id, count) != 1) Decline(PurchaseResult.NotAvailable); }) == PurchaseResult.Success;
        /// <summary>Raises an upgrade by one level. Call inside <see cref="Write"/>.</summary>
        public void RaiseUpgrade(string id, int fromLevel)
        {
            if (db.Scalar("SELECT level FROM Upgrades WHERE upgrade_id=?", id) != fromLevel) Decline(PurchaseResult.NotAvailable);
            db.Sql.Execute("INSERT OR REPLACE INTO Upgrades(upgrade_id, level, updated_at) VALUES(?,?,?)", id, fromLevel + 1, GameDatabase.Now);
        }
        /// <summary>Equips an owned item, or selects a world.</summary>
        public PurchaseResult Equip(string slot, string id) => Write(() => { if (slot != Slots.World && !Has(id, slot)) Decline(PurchaseResult.Locked); PutEquipped(slot, id); });
        /// <summary>Empties an equipment slot.</summary>
        public PurchaseResult Unequip(string slot) => Write(() => db.Sql.Execute("DELETE FROM EquippedItems WHERE slot=?", slot));
        /// <summary>Equips inside <see cref="Write"/>.</summary>
        public void PutEquipped(string slot, string id) => db.Sql.Execute("INSERT OR REPLACE INTO EquippedItems(slot, item_id, updated_at) VALUES(?,?,?)", slot, id, GameDatabase.Now);

        /// <summary>Adds experience and pays each level reward exactly once. Call inside <see cref="Write"/>.</summary>
        public void AddXp(int amount)
        {
            if (amount <= 0) return; var r = db.Sql.Query("SELECT level, xp FROM PlayerProfile WHERE player_id=?", PlayerId)[0]; int level = (int)(long)r[0], xp = (int)Math.Min(int.MaxValue, (long)r[1] + amount);
            while (level < EconomyConfig.MaxLevel && xp >= rules.XpForNext(level)) { xp -= rules.XpForNext(level); level++; Move(Currency.Coins, rules.LevelCoins(level), "level_reward", "level", "level:" + level + ":coins"); Move(Currency.Gems, rules.LevelGems(level), "level_reward", "level", "level:" + level + ":gems"); levelUps.Add(level); }
            db.Sql.Execute("UPDATE PlayerProfile SET level=?, xp=?, updated_at=? WHERE player_id=?", level, xp, GameDatabase.Now, PlayerId);
        }
        /// <summary>Adds one mission star. Call inside <see cref="Write"/>.</summary>
        public void AddStar() => db.Sql.Execute("UPDATE PlayerProfile SET mission_stars=mission_stars+1 WHERE player_id=?", PlayerId);

        /// <summary>
        /// Stores the totals of a run and pays only what this run has not been paid yet. Calling it again with the
        /// same totals pays nothing, and calling it after a revive pays the difference.
        /// </summary>
        public PurchaseResult BankRun(string runId, int score, float distance, int coins, int gems, string startedAt, string world, out RunReward reward)
        {
            var paid = new RunReward(); int xp = rules.RunXp(distance, coins, gems); var result = Write(() =>
            {
                var old = db.Sql.Query("SELECT coins_earned, gems_earned, xp_earned, distance FROM RunHistory WHERE run_id=?", runId); bool isNew = old.Count == 0; paid.Coins = Math.Max(0, coins - (isNew ? 0 : (int)(long)old[0][0])); paid.Gems = Math.Max(0, gems - (isNew ? 0 : (int)(long)old[0][1])); paid.Xp = Math.Max(0, xp - (isNew ? 0 : (int)(long)old[0][2])); double more = Math.Max(0, distance - (isNew ? 0 : Convert.ToDouble(old[0][3])));
                if (isNew) db.Sql.Execute("INSERT INTO RunHistory(run_id, score, distance, coins_earned, gems_earned, started_at, ended_at, xp_earned, world_id) VALUES(?,?,?,?,?,?,?,?,?)", runId, score, distance, coins, gems, startedAt, GameDatabase.Now, xp, world);
                else db.Sql.Execute("UPDATE RunHistory SET score=MAX(score,?), distance=MAX(distance,?), coins_earned=MAX(coins_earned,?), gems_earned=MAX(gems_earned,?), xp_earned=MAX(xp_earned,?), ended_at=? WHERE run_id=?", score, distance, coins, gems, xp, GameDatabase.Now, runId);
                paid.NewBest = score > db.Scalar("SELECT best_score FROM PlayerProfile WHERE player_id=?", PlayerId);
                db.Sql.Execute("UPDATE PlayerProfile SET best_score=MAX(best_score,?), best_distance=MAX(best_distance,?), total_distance=total_distance+?, updated_at=? WHERE player_id=?", score, (int)distance, more, GameDatabase.Now, PlayerId);
                Move(Currency.Coins, paid.Coins, "run_reward", runId); Move(Currency.Gems, paid.Gems, "run_reward", runId); AddXp(paid.Xp);
            });
            reward = result == PurchaseResult.Success ? paid : new RunReward(); return result;
        }

        // ---------- records ----------
        /// <summary>Lifetime total or record of a statistic.</summary>
        public long Stat(StatType s) => db.Scalar("SELECT value FROM PlayerStats WHERE stat=?", s.ToString());
        /// <summary>Adds to a lifetime statistic. Call inside <see cref="Write"/>.</summary>
        public void AddStat(StatType s, long amount)
        {
            if (db.Sql.Execute(MissionData.KeepsBest(s) ? "UPDATE PlayerStats SET value=MAX(value,?) WHERE stat=?" : "UPDATE PlayerStats SET value=value+? WHERE stat=?", amount, s.ToString()) == 0) db.Sql.Execute("INSERT INTO PlayerStats(stat, value) VALUES(?,?)", s.ToString(), amount);
        }
        /// <summary>One finished run.</summary>
        public struct RunRecord { public int Score, Distance, Coins, Gems; public string World; public DateTime Ended; }
        /// <summary>The latest runs, newest first.</summary>
        public List<RunRecord> RecentRuns(int count)
        {
            var l = new List<RunRecord>(); foreach (var r in db.Sql.Query("SELECT score, distance, coins_earned, gems_earned, world_id, ended_at FROM RunHistory ORDER BY ended_at DESC, rowid DESC LIMIT ?", count))
            { DateTime.TryParse(r[5] as string, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var at); l.Add(new RunRecord { Score = Int(r[0]), Distance = (int)Convert.ToDouble(r[1]), Coins = Int(r[2]), Gems = Int(r[3]), World = r[4] as string, Ended = at.ToLocalTime() }); }
            return l;
        }
        public const int KeepRuns = 500, KeepMovements = 2000;
        /// <summary>
        /// Keeps the file small. Old runs are dropped, their totals live on in PlayerStats. Old repeatable movements are
        /// replaced by one sum for each currency, so the ledger still adds up. One-time rewards keep their own rows for ever.
        /// </summary>
        public void Compact(int runs = KeepRuns, int movements = KeepMovements)
        {
            const string old = " FROM Transactions WHERE type IN ('run_reward','purchase','upgrade','bundle','archive') AND rowid <= (SELECT MAX(rowid) FROM Transactions) - ?";
            if (db.Scalar("SELECT COUNT(*) FROM RunHistory") > runs + 100) db.InTransaction(() => db.Sql.Execute("DELETE FROM RunHistory WHERE rowid NOT IN (SELECT rowid FROM RunHistory ORDER BY ended_at DESC, rowid DESC LIMIT ?)", runs));
            if (db.Scalar("SELECT COUNT(*)" + old, movements) > 500) db.InTransaction(() =>
            {
                var sums = db.Sql.Query("SELECT currency, SUM(amount), MIN(created_at)" + old + " GROUP BY currency", movements); db.Sql.Execute("DELETE" + old, movements); int id = -1;
                foreach (var r in sums) { long low = Math.Min(0, db.Scalar("SELECT MIN(rowid) FROM Transactions")) + id; db.Sql.Execute("INSERT INTO Transactions(rowid, transaction_id, type, currency, amount, created_at) VALUES(?,?,'archive',?,?,?)", low, Guid.NewGuid().ToString("N"), r[0], r[1], r[2]); }
            });
        }

        // ---------- cache ----------
        private void Refresh()
        {
            var p = db.Sql.Query("SELECT level, xp, best_score, best_distance, total_distance, mission_stars FROM PlayerProfile WHERE player_id=?", PlayerId)[0]; Level = Int(p[0]); Xp = Int(p[1]); BestScore = Int(p[2]); BestDistance = Int(p[3]); TotalDistance = Convert.ToDouble(p[4]); Stars = Int(p[5]);
            var w = db.Sql.Query("SELECT coins, gems FROM Wallet WHERE player_id=?", PlayerId)[0]; Coins = Int(w[0]); Gems = Int(w[1]);
            characters.Clear(); foreach (var r in db.Sql.Query("SELECT character_id FROM Characters WHERE owned=1")) characters.Add((string)r[0]); items.Clear(); foreach (var r in db.Sql.Query("SELECT item_id, quantity FROM Inventory")) items[(string)r[0]] = Int(r[1]);
            equipped.Clear(); foreach (var r in db.Sql.Query("SELECT slot, item_id FROM EquippedItems")) equipped[(string)r[0]] = (string)r[1]; upgrades.Clear(); foreach (var r in db.Sql.Query("SELECT upgrade_id, level FROM Upgrades")) upgrades[(string)r[0]] = Int(r[1]);
            if (settings.Count == 0) foreach (var r in db.Sql.Query("SELECT setting_key, setting_value FROM Settings")) settings[(string)r[0]] = (string)r[1];
        }
        private static int Int(object v) => (int)Math.Min(int.MaxValue, Convert.ToInt64(v));

        // ---------- first install ----------
        private void FirstInstall(string legacyFile)
        {
            LegacySaveData old = null; string json = null;
            foreach (var f in new[] { legacyFile, legacyFile + ".bak" })
                try { if (old == null && File.Exists(f)) { old = JsonUtility.FromJson<LegacySaveData>(File.ReadAllText(f)); json = f; } } catch (Exception e) when (e is IOException || e is ArgumentException || e is UnauthorizedAccessException) { Debug.LogWarning("Ignoring unreadable old save: " + e.Message); }
            old?.Validate(); string now = GameDatabase.Now;
            db.InTransaction(() =>
            {
                db.Sql.Execute("INSERT INTO PlayerProfile(player_id, best_score, best_distance, total_distance, mission_stars, created_at, updated_at) VALUES(?,?,?,?,?,?,?)", PlayerId, old?.bestScore ?? 0, old?.bestDistance ?? 0, old?.bestDistance ?? 0, (old?.missionSet ?? 0) * 3, now, now);
                db.Sql.Execute("INSERT INTO Wallet(player_id, coins, gems, updated_at) VALUES(?,0,0,?)", PlayerId, now); Move(Currency.Coins, old?.coins ?? rules.startCoins, old == null ? "first_install" : "import", null, "seed:coins"); Move(Currency.Gems, rules.startGems, "first_install", null, "seed:gems");
                var own = new HashSet<string> { DefaultCharacter, "explorer" }; if (old != null) own.UnionWith(old.characters); foreach (var c in own) Grant(c, Slots.Character);
                var boards = new HashSet<string> { DefaultBoard }; if (old != null) boards.UnionWith(old.boards); foreach (var b in boards) Grant(b, Slots.Board); Grant(DefaultSkin, Slots.Skin); Grant(DefaultTrail, Slots.Trail);
                AddItem(ItemId.Revive, old?.reviveTokens ?? rules.startRevives); AddItem(ItemId.BoardCharge, old?.boardCharges ?? rules.startBoardCharges); AddItem(ItemId.HeadStart, 1);
                PutEquipped(Slots.Character, old?.character ?? DefaultCharacter); PutEquipped(Slots.Board, old?.board ?? DefaultBoard); PutEquipped(Slots.Skin, DefaultSkin); PutEquipped(Slots.Trail, DefaultTrail); PutEquipped(Slots.World, DefaultWorld);
                if (old == null) return;
                var up = new[] { "magnet", "jetpack", "boots", "double" }; for (int i = 0; i < 4; i++) if (old.upgradeLevels[i] > 0) db.Sql.Execute("INSERT INTO Upgrades(upgrade_id, level, updated_at) VALUES(?,?,?)", up[i], old.upgradeLevels[i], now);
                foreach (var a in old.achievements) db.Sql.Execute("INSERT OR IGNORE INTO Achievements(achievement_id, progress, unlocked_at, claimed_at) VALUES(?,?,?,?)", a.id, a.value, a.claimed ? now : null, a.claimed ? now : null);
                if (old.lastDailyDay > 0) db.Sql.Execute("INSERT INTO DailyRewards(reward_day, claimed_at, streak) VALUES(?,?,?)", new DateTime(old.lastDailyDay * TimeSpan.TicksPerDay).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), now, Math.Max(1, old.dailyStreak));
                foreach (var (k, v) in new[] { ("music", old.musicVolume.ToString("R", CultureInfo.InvariantCulture)), ("sfx", old.sfxVolume.ToString("R", CultureInfo.InvariantCulture)), ("muted", old.muted ? "1" : "0"), ("quality", old.quality.ToString(CultureInfo.InvariantCulture)) }) db.Sql.Execute("INSERT INTO Settings(setting_key, setting_value, updated_at) VALUES(?,?,?)", k, v, now);
            });
            // The import is committed. Renaming only keeps the folder tidy: a profile row now exists, so it cannot run twice.
            if (json != null) try { string done = json + ".imported"; if (File.Exists(done)) File.Delete(done); File.Move(json, done); } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Debug.LogWarning("Old save kept: " + e.Message); }
        }

        public void Dispose() { try { Flush(); } catch (SqlException e) { Debug.LogWarning(e.Message); } db.Dispose(); }
    }
}

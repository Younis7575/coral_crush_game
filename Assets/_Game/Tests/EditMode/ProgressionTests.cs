using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EndlessRunner.Tests
{
    /// <summary>Database, economy, missions and power-ups, using the shipped catalogue and a temporary database file.</summary>
    public sealed class ProgressionTests
    {
        private string dir, path; private GameCatalog cat; private PlayerStore store; private EconomyService eco; private DateTime now;
        [SetUp] public void SetUp()
        {
            dir = Path.Combine(Path.GetTempPath(), "cr_" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir); path = Path.Combine(dir, "test.db"); cat = AssetDatabase.LoadAssetAtPath<GameCatalog>("Assets/_Game/ScriptableObjects/GameCatalog.asset"); Assert.NotNull(cat); now = new DateTime(2026, 5, 6, 9, 0, 0); Open();
        }
        [TearDown] public void TearDown() { store?.Dispose(); if (Directory.Exists(dir)) Directory.Delete(dir, true); }
        private void Open() { store = new PlayerStore(cat.economy, path); eco = new EconomyService(cat, store, () => now); }
        private void Reopen() { store.Dispose(); Open(); }
        private void Give(int coins, int gems = 0) => Assert.AreEqual(PurchaseResult.Success, store.Write(() => { store.Move(Currency.Coins, coins, "test", null); store.Move(Currency.Gems, gems, "test", null); }));
        private long Count(string sql, params object[] a) => store.Database.Scalar(sql, a);
        private CharacterData Hero(string id) => cat.characters.First(c => c.id == id);
        private void CheckLedger() { Assert.AreEqual(store.Coins, Count("SELECT SUM(amount) FROM Transactions WHERE currency='coins'"), "Coins must equal the sum of all movements"); Assert.AreEqual(store.Gems, Count("SELECT SUM(amount) FROM Transactions WHERE currency='gems'")); }

        // ---------- database ----------
        [Test] public void FirstInstallSeedsOnce()
        {
            Assert.IsTrue(store.Persistent); Assert.AreEqual(cat.economy.startCoins, store.Coins); Assert.AreEqual(cat.economy.startGems, store.Gems); Assert.AreEqual("younis", store.Equipped(Slots.Character)); Assert.IsTrue(store.Owns("explorer")); Assert.IsFalse(store.Owns("neon"));
            Give(1000); int c = store.Coins; Reopen(); Assert.AreEqual(c, store.Coins, "A second start must not seed again"); CheckLedger();
        }
        [Test] public void DatabaseUsesWalForeignKeysAndLatestVersion()
        {
            Assert.AreEqual(GameDatabase.LatestVersion, store.Database.Version); Assert.AreEqual(1, Count("PRAGMA foreign_keys")); Assert.AreEqual("wal", (string)store.Database.Sql.Query("PRAGMA journal_mode")[0][0]); Assert.AreEqual("ok", (string)store.Database.Sql.Query("PRAGMA integrity_check")[0][0]);
            Assert.Throws<SqlException>(() => store.Database.Sql.Execute("INSERT INTO Wallet(player_id, coins, gems, updated_at) VALUES('nobody',0,0,'x')")); Assert.Throws<SqlException>(() => store.Database.Sql.Execute("UPDATE Wallet SET coins=-1"));
        }
        [Test] public void OldSchemaIsMigratedAndKeepsData()
        {
            store.Dispose(); store = null; string p = Path.Combine(dir, "v1.db"); using (var d = new GameDatabase(p, 1)) { Assert.AreEqual(1, d.Version); d.Sql.Execute("INSERT INTO PlayerProfile(player_id, best_score, created_at, updated_at) VALUES('local',777,'a','a')"); d.Sql.Execute("INSERT INTO Wallet(player_id, coins, gems, updated_at) VALUES('local',55,6,'a')"); }
            path = p; Open(); Assert.AreEqual(GameDatabase.LatestVersion, store.Database.Version); Assert.AreEqual(777, store.BestScore); Assert.AreEqual(55, store.Coins); Assert.AreEqual(6, store.Gems);
        }
        [Test] public void EverythingSurvivesARestart()
        {
            Give(50000, 500); Assert.AreEqual(PurchaseResult.Success, eco.Buy(Hero("neon"))); eco.Equip(Hero("neon")); eco.BuyUpgrade(cat.upgrades[0]); eco.Buy(cat.consumables[0]); store.Set("music", 0.25f); store.Set("muted", true); int c = store.Coins, n = store.Quantity(cat.consumables[0].id);
            Reopen(); Assert.AreEqual(c, store.Coins); Assert.AreEqual("neon", store.Equipped(Slots.Character)); Assert.AreEqual(1, eco.LevelOf(cat.upgrades[0])); Assert.AreEqual(n, store.Quantity(cat.consumables[0].id)); Assert.AreEqual(0.25f, store.GetFloat("music", 1f)); Assert.IsTrue(store.GetBool("muted", false));
        }
        [Test] public void DamagedDatabaseIsRestoredFromBackup()
        {
            Give(4000); store.Suspend(); int c = store.Coins; store.Dispose(); foreach (var s in new[] { "-wal", "-shm" }) if (File.Exists(path + s)) File.Delete(path + s); File.WriteAllText(path, new string('x', 9000));
            Open(); Assert.IsTrue(store.Database.Recovered); Assert.AreEqual(c, store.Coins);
        }
        [Test] public void DamagedDatabaseAndBackupStillStart()
        {
            store.Dispose(); foreach (var s in new[] { "-wal", "-shm" }) if (File.Exists(path + s)) File.Delete(path + s); File.WriteAllText(path, new string('x', 9000)); File.WriteAllText(path + ".bak", new string('y', 9000)); Open(); Assert.AreEqual(cat.economy.startCoins, store.Coins); Assert.AreEqual("younis", store.Equipped(Slots.Character));
        }
        [Test] public void JsonProfileOfVersionOneIsImportedOnce()
        {
            store.Dispose(); path = Path.Combine(dir, "new.db"); string json = Path.Combine(dir, "profile.json"); File.WriteAllText(json, "{\"version\":2,\"coins\":4321,\"bestScore\":900,\"character\":\"rio\",\"characters\":[\"younis\",\"rio\"],\"boards\":[\"tide\"],\"board\":\"tide\",\"upgradeLevels\":[2,0,0,1],\"reviveTokens\":4,\"boardCharges\":7,\"missionSet\":2}");
            Open(); Assert.AreEqual(4321, store.Coins); Assert.AreEqual(900, store.BestScore); Assert.AreEqual("rio", store.Equipped(Slots.Character)); Assert.AreEqual(2, store.UpgradeLevel("magnet")); Assert.AreEqual(1, store.UpgradeLevel("double")); Assert.AreEqual(4, store.Quantity(ItemId.Revive)); Assert.AreEqual(3, new MissionManager(cat, store, () => now).Multiplier); Assert.IsFalse(File.Exists(json)); CheckLedger();
            File.WriteAllText(json, "{\"version\":2,\"coins\":999999}"); Reopen(); Assert.AreEqual(4321, store.Coins);
        }

        // ---------- shop ----------
        [Test] public void PurchaseChargesOnceAndDuplicatesAreRefused()
        {
            Give(10000); int c = store.Coins; Assert.AreEqual(PurchaseResult.Success, eco.Buy(Hero("neon"))); Assert.AreEqual(c - 1500, store.Coins); Assert.IsTrue(eco.Owns(Hero("neon"))); Assert.AreEqual(PurchaseResult.AlreadyOwned, eco.Buy(Hero("neon"))); Assert.AreEqual(c - 1500, store.Coins); CheckLedger();
        }
        [Test] public void PoorPlayersKeepTheirMoneyAndGetNothing()
        {
            store.Write(() => store.Database.Sql.Execute("UPDATE PlayerProfile SET level=50")); int c = store.Coins, g = store.Gems; Assert.AreEqual(PurchaseResult.NotEnoughCoins, eco.Buy(Hero("knight"))); Assert.AreEqual(PurchaseResult.NotEnoughGems, eco.Buy(Hero("pearl"))); Assert.AreEqual(c, store.Coins); Assert.AreEqual(g, store.Gems); Assert.IsFalse(store.Owns("knight")); Assert.IsFalse(store.Owns("pearl"));
        }
        [Test] public void FailureInsideATransactionRollsEverythingBack()
        {
            int c = store.Coins; long t = Count("SELECT COUNT(*) FROM Transactions"); var r = store.Write(() => { store.Move(Currency.Coins, 500, "test", null); store.Grant("neon", Slots.Character); store.Move(Currency.Gems, -99999, "test", null); });
            Assert.AreEqual(PurchaseResult.NotEnoughGems, r); Assert.AreEqual(c, store.Coins); Assert.IsFalse(store.Owns("neon")); Assert.AreEqual(t, Count("SELECT COUNT(*) FROM Transactions")); Reopen(); Assert.AreEqual(c, store.Coins);
        }
        [Test] public void EquipNeedsOwnership() { Assert.AreEqual(PurchaseResult.Locked, eco.Equip(Hero("ninja"))); Assert.AreEqual("younis", store.Equipped(Slots.Character)); Assert.AreEqual(PurchaseResult.Success, eco.Equip(Hero("explorer"))); Assert.IsTrue(eco.IsEquipped(Hero("explorer"))); }
        [Test] public void EveryShopItemCanBeBoughtAndEquipped()
        {
            Give(900000, 9000); store.Write(() => store.Database.Sql.Execute("UPDATE PlayerProfile SET level=50")); foreach (var i in cat.characters.Cast<ShopItem>().Concat(cat.boards).Concat(cat.skins).Concat(cat.trails).Concat(cat.companions)) { if (!eco.Owns(i)) Assert.AreEqual(PurchaseResult.Success, eco.Buy(i), i.id); Assert.AreEqual(PurchaseResult.Success, eco.Equip(i), i.id); }
            foreach (var i in cat.consumables) { int n = store.Quantity(i.id); Assert.AreEqual(PurchaseResult.Success, eco.Buy(i)); Assert.AreEqual(n + 1, store.Quantity(i.id)); } CheckLedger();
        }
        [Test] public void BundlesGiveTheirContentsAndStarterOnlyOnce()
        {
            Give(20000, 500); var s = cat.bundles.First(b => b.oneTime); var before = s.items.ToDictionary(e => e.itemId, e => store.Quantity(e.itemId)); Assert.AreEqual(PurchaseResult.Success, eco.Buy(s)); foreach (var e in s.items) Assert.AreEqual(before[e.itemId] + e.count, store.Quantity(e.itemId)); Assert.AreEqual(PurchaseResult.AlreadyOwned, eco.Buy(s));
            var t = cat.bundles.First(b => b.coins > 0); int c = store.Coins, g = store.Gems; Assert.AreEqual(PurchaseResult.Success, eco.Buy(t)); Assert.AreEqual(c + t.coins, store.Coins); Assert.AreEqual(g - t.price, store.Gems); CheckLedger();
        }
        [Test] public void UpgradesImproveAndStopAtTheirCap()
        {
            Give(900000); foreach (var u in cat.upgrades) { for (int l = 0; l < u.Levels; l++) { float v = u.Value(l); int c = store.Coins; Assert.AreEqual(PurchaseResult.Success, eco.BuyUpgrade(u), u.id); Assert.Greater(u.Value(l + 1), v, u.id); Assert.AreEqual(c - u.CostFrom(l), store.Coins); } int k = store.Coins; Assert.AreEqual(PurchaseResult.MaxLevel, eco.BuyUpgrade(u)); Assert.AreEqual(k, store.Coins); }
        }
        [Test] public void WalletStaysWithinLimits() { Give(PlayerStore.MaxCurrency); Give(PlayerStore.MaxCurrency); Assert.AreEqual(PlayerStore.MaxCurrency, store.Coins); Assert.IsFalse(store.Consume(ItemId.Revive, 999)); Assert.GreaterOrEqual(store.Quantity(ItemId.Revive), 0); }
        [Test] public void CatalogueIdsAreUnique() { var ids = cat.characters.Cast<ShopItem>().Concat(cat.boards).Concat(cat.skins).Concat(cat.trails).Concat(cat.companions).Concat(cat.consumables).Concat(cat.bundles).Select(i => i.id).ToList(); CollectionAssert.AllItemsAreUnique(ids); CollectionAssert.AllItemsAreUnique(cat.missions.Concat(cat.achievements).Select(m => m.id).ToList()); }

        [Test] public void LockedItemsOpenAtTheirLevelAndOwnedOnesStayUsable()
        {
            var k = Hero("knight"); Assert.Greater(k.unlockLevel, 1); Give(50000); int c = store.Coins; Assert.AreEqual(PurchaseResult.Locked, eco.Buy(k)); Assert.AreEqual(c, store.Coins); Assert.IsFalse(store.Owns("knight"));
            store.Write(() => store.Grant("knight", Slots.Character)); Assert.AreEqual(PurchaseResult.Success, eco.Equip(k), "Owned before the rule existed"); store.Write(() => store.Database.Sql.Execute("UPDATE PlayerProfile SET level=?", Hero("guardian").unlockLevel)); Assert.AreEqual(PurchaseResult.Success, eco.Buy(Hero("guardian"))); CheckLedger();
        }
        [Test] public void UnknownItemsAreRefused()
        {
            Give(50000); int c = store.Coins; var fake = ScriptableObject.CreateInstance<CharacterData>(); fake.id = "hacker"; fake.price = 0; Assert.AreEqual(PurchaseResult.NotAvailable, eco.Buy(fake)); fake.id = "neon"; Assert.AreEqual(PurchaseResult.NotAvailable, eco.Buy(fake), "Same id but not the catalogue item"); Assert.AreEqual(PurchaseResult.NotAvailable, eco.Buy(null));
            var up = ScriptableObject.CreateInstance<UpgradeData>(); up.id = "magnet"; up.costs = new[] { 0 }; up.values = new[] { 1f, 2f }; Assert.AreEqual(PurchaseResult.NotAvailable, eco.BuyUpgrade(up)); Assert.AreEqual(c, store.Coins); Assert.IsFalse(store.Owns("hacker")); UnityEngine.Object.DestroyImmediate(fake); UnityEngine.Object.DestroyImmediate(up);
        }
        [Test] public void CompanionsCanBeTakenOffButOutfitsCannot()
        {
            Give(20000); var p = cat.companions[0]; Assert.IsNull(store.Equipped(Slots.Companion)); Assert.AreEqual(PurchaseResult.Success, eco.Buy(p)); Assert.IsTrue(eco.IsEquipped(p)); Reopen(); Assert.IsTrue(eco.IsEquipped(p)); Assert.AreEqual(PurchaseResult.Success, eco.TakeOff(p)); Assert.IsFalse(eco.IsEquipped(p)); Assert.IsTrue(eco.Owns(p)); Assert.AreEqual(PurchaseResult.NotAvailable, eco.TakeOff(p));
            Assert.AreEqual(PurchaseResult.NotAvailable, eco.TakeOff(Hero("younis"))); Reopen(); Assert.IsNull(store.Equipped(Slots.Companion)); Assert.AreEqual(PurchaseResult.Success, eco.Equip(p));
        }

        // ---------- records ----------
        [Test] public void StatisticsAddUpAndKeepRecords()
        {
            var m = new MissionManager(cat, store, () => now); m.Report(StatType.Jumps, 3); m.Report(StatType.Jumps, 4); m.Report(StatType.Combo, 12); m.Report(StatType.Combo, 5); Assert.AreEqual(0, store.Stat(StatType.Jumps)); m.Flush(); m.Flush(); Assert.AreEqual(7, store.Stat(StatType.Jumps)); Assert.AreEqual(12, store.Stat(StatType.Combo));
            m.Report(StatType.Combo, 9); m.Report(StatType.Jumps, 1000000); m.Flush(); Reopen(); Assert.AreEqual(1000007, store.Stat(StatType.Jumps), "Totals go on after an achievement is done"); Assert.AreEqual(12, store.Stat(StatType.Combo));
        }
        [Test] public void RunHistoryListsTheNewestFirst()
        {
            store.BankRun("r1", 100, 80, 4, 0, "a", "reef", out _); store.BankRun("r2", 300, 210, 9, 1, "a", "city", out _); store.BankRun("r2", 320, 230, 9, 1, "a", "city", out _); var l = store.RecentRuns(30); Assert.AreEqual(2, l.Count); Assert.AreEqual(320, l[0].Score); Assert.AreEqual(230, l[0].Distance); Assert.AreEqual("city", l[0].World); Assert.Less(Math.Abs((DateTime.Now - l[0].Ended).TotalMinutes), 2);
        }
        [Test] public void OldRecordsAreCompactedWithoutChangingTheLedger()
        {
            store.Database.InTransaction(() => { for (int i = 0; i < 900; i++) { store.Move(Currency.Coins, 10, "run_reward", "x"); if (i % 3 == 0) store.Move(Currency.Coins, -5, "purchase", "y"); store.Database.Sql.Execute("INSERT INTO RunHistory(run_id, score, started_at, ended_at) VALUES(?,?,'a',?)", "h" + i, i, "2026-01-01T00:" + (i / 60).ToString("00") + ":" + (i % 60).ToString("00") + "Z"); } });
            Reopen(); int c = store.Coins; CheckLedger(); long one = Count("SELECT COUNT(*) FROM Transactions WHERE transaction_id LIKE 'seed:%'"); store.Compact(100, 50); Assert.LessOrEqual(Count("SELECT COUNT(*) FROM RunHistory"), 100); Assert.AreEqual(899, store.RecentRuns(1)[0].Score); Assert.Less(Count("SELECT COUNT(*) FROM Transactions"), 80); Assert.AreEqual(one, Count("SELECT COUNT(*) FROM Transactions WHERE transaction_id LIKE 'seed:%'")); Reopen(); Assert.AreEqual(c, store.Coins); CheckLedger();
        }

        // ---------- rewards ----------
        [Test] public void ARunIsPaidOnceAndAReviveOnlyPaysTheDifference()
        {
            int c = store.Coins, g = store.Gems; store.BankRun("r1", 100, 80, 40, 2, "a", "reef", out var r); Assert.AreEqual(40, r.Coins); store.BankRun("r1", 100, 80, 40, 2, "a", "reef", out r); Assert.AreEqual(0, r.Coins + r.Gems + r.Xp); store.BankRun("r1", 160, 120, 65, 3, "a", "reef", out r); Assert.AreEqual(25, r.Coins); Assert.AreEqual(1, r.Gems);
            Assert.AreEqual(c + 65, store.Coins); Assert.AreEqual(g + 3, store.Gems); Assert.AreEqual(160, store.BestScore); Assert.AreEqual(120, store.TotalDistance, 0.01); Assert.AreEqual(1, Count("SELECT COUNT(*) FROM RunHistory")); CheckLedger();
        }
        [Test] public void LevelsPayOnceAndOpenWorlds()
        {
            var city = cat.themes.First(t => t.id == "city"); Assert.AreEqual(PurchaseResult.Locked, eco.SelectWorld(city)); var seen = new List<int>(); store.LevelUp += seen.Add; int c = store.Coins; store.Write(() => store.AddXp(cat.economy.XpForNext(1) + cat.economy.XpForNext(2))); Assert.AreEqual(3, store.Level); CollectionAssert.AreEqual(new[] { 2, 3 }, seen); Assert.AreEqual(c + cat.economy.LevelCoins(2) + cat.economy.LevelCoins(3), store.Coins); Assert.AreEqual(PurchaseResult.Success, eco.SelectWorld(city)); CheckLedger();
        }
        [Test] public void DailyRewardOncePerDayStreakAndClockChanges()
        {
            int c = store.Coins; Assert.IsTrue(eco.DailyReady); Assert.AreEqual(PurchaseResult.Success, eco.ClaimDaily(out var d)); Assert.AreEqual(c + d.coins, store.Coins); Assert.AreNotEqual(PurchaseResult.Success, eco.ClaimDaily(out _)); Assert.AreEqual(1, eco.Streak);
            now = now.AddDays(1); Assert.AreEqual(PurchaseResult.Success, eco.ClaimDaily(out _)); Assert.AreEqual(2, eco.Streak); now = now.AddDays(-1); Assert.IsFalse(eco.DailyReady, "Turning the clock back must not pay again"); Reopen(); Assert.IsFalse(eco.DailyReady); now = now.AddDays(5); Assert.AreEqual(PurchaseResult.Success, eco.ClaimDaily(out _)); Assert.AreEqual(1, eco.Streak);
        }
        [Test] public void MissionsPayOnceAndRaiseTheMultiplier()
        {
            var m = new MissionManager(cat, store, () => now); Assert.AreEqual(MissionManager.PerPeriod, m.Daily.Count); Assert.AreEqual(MissionManager.PerPeriod, m.Weekly.Count); var g = m.Daily[0]; Assert.AreNotEqual(PurchaseResult.Success, m.Claim(g), "Unfinished missions cannot be claimed");
            int done = 0; m.Completed += _ => done++; foreach (var x in m.Daily) m.Report(x.Data.stat, x.Data.target); Assert.GreaterOrEqual(done, MissionManager.PerPeriod); int c = store.Coins, lv = store.Level; Assert.AreEqual(PurchaseResult.Success, m.Claim(g)); int paid = store.Coins - c; Assert.GreaterOrEqual(paid, g.Data.reward); Assert.AreNotEqual(PurchaseResult.Success, m.Claim(g)); Assert.AreEqual(c + paid, store.Coins);
            m.Claim(m.Daily[1]); m.Claim(m.Daily[2]); Assert.AreEqual(2, m.Multiplier); Reopen(); var again = new MissionManager(cat, store, () => now); Assert.IsTrue(again.Daily.First(x => x.Data.id == g.Data.id).Claimed); Assert.AreEqual(2, again.Multiplier); CheckLedger();
        }
        [Test] public void MissionsChangeDailyButNotWhenTheClockGoesBack()
        {
            var m = new MissionManager(cat, store, () => now); m.Report(m.Daily[0].Data.stat, 1); m.Flush(); string key = m.Daily[0].PeriodKey; now = now.AddDays(-3); Assert.IsFalse(m.Roll()); Assert.AreEqual(key, m.Daily[0].PeriodKey); now = now.AddDays(4); Assert.IsTrue(m.Roll()); Assert.AreNotEqual(key, m.Daily[0].PeriodKey); Assert.IsTrue(m.Daily.All(x => x.Progress == 0 && !x.Claimed)); CollectionAssert.AllItemsAreUnique(m.Daily.Select(x => x.Data.stat).ToList());
        }
        [Test] public void AchievementsKeepProgressAndPayOnce()
        {
            var m = new MissionManager(cat, store, () => now); var a = m.Achievements.First(x => x.Data.id == "a_jump"); m.Report(StatType.Jumps, 400); m.Flush(); Reopen(); m = new MissionManager(cat, store, () => now); a = m.Achievements.First(x => x.Data.id == "a_jump"); Assert.AreEqual(400, a.Progress); m.Report(StatType.Jumps, 600); int stars = store.Stars; Assert.AreEqual(PurchaseResult.Success, m.Claim(a)); Assert.AreNotEqual(PurchaseResult.Success, m.Claim(a)); Assert.AreEqual(stars, store.Stars);
        }

        // ---------- power-ups and score ----------
        [Test] public void PowerUpsRefreshRunTogetherAndExpire()
        {
            var p = new PowerUpManager(cat, eco, store); int ended = 0; p.Expired += _ => ended++; float d = p.DurationOf(PowerUpType.ScoreMultiplier); p.Activate(PowerUpType.ScoreMultiplier); Assert.AreEqual(2, p.ScoreFactor); p.Tick(d - 1f); p.Activate(PowerUpType.ScoreMultiplier); Assert.AreEqual(d, p.TimeLeft(PowerUpType.ScoreMultiplier), 0.001f, "Same type restarts, it does not add up");
            p.Activate(PowerUpType.CoinMagnet); Assert.IsTrue(p.IsActive(PowerUpType.CoinMagnet) && p.IsActive(PowerUpType.ScoreMultiplier)); p.Tick(d + 0.1f); Assert.AreEqual(1, p.ScoreFactor); Assert.AreEqual(2, ended); p.Activate(PowerUpType.Boost, 8f); p.Activate(PowerUpType.Boost, 1f); Assert.AreEqual(8f, p.TimeLeft(PowerUpType.Boost), 0.001f);
        }
        [Test] public void ShieldAndBoardEachAbsorbOneCrash()
        {
            var p = new PowerUpManager(cat, eco, store); Assert.IsFalse(p.AbsorbHit(out _)); int c = store.Quantity(ItemId.BoardCharge); Assert.IsTrue(p.TryBoard()); Assert.IsFalse(p.TryBoard()); Assert.AreEqual(c - 1, store.Quantity(ItemId.BoardCharge)); p.Activate(PowerUpType.Shield);
            Assert.IsTrue(p.AbsorbHit(out bool board)); Assert.IsTrue(board); Assert.IsTrue(p.IsActive(PowerUpType.Shield)); Assert.IsTrue(p.Invulnerable); Assert.IsTrue(p.AbsorbHit(out board)); Assert.IsFalse(board); Assert.IsFalse(p.Protected);
        }
        [Test] public void UpgradedPowerUpsLastLonger() { Give(100000); var p = new PowerUpManager(cat, eco, store); var u = cat.upgrades.First(x => x.id == UpgradeId.For(PowerUpType.Jetpack)); float d = p.DurationOf(PowerUpType.Jetpack); eco.BuyUpgrade(u); Assert.Greater(p.DurationOf(PowerUpType.Jetpack), d); }
        [Test] public void ScoreUsesTheMultiplierAndCoinsCountOnce() { var s = new ScoreManager(cat.economy); s.Reset(1); s.Tick(10f, 1f); int a = s.Score; Assert.Greater(a, 0); s.SetFactor(2); s.Tick(20f, 1f); Assert.AreEqual(a * 3, s.Score, 1); s.AddCoin(); Assert.AreEqual(1, s.Coins); }

        // ---------- reef, talents and worlds ----------
        [Test] public void TheReefIsRestoredStepByStepAndPaidOnce()
        {
            Assert.AreEqual(PurchaseResult.NotAvailable, eco.Restore()); Assert.AreEqual(0, eco.ReefStage); var reef = cat.economy.reef; int c = store.Coins, need = 0; foreach (var s in reef) need += s.pearls; store.Write(() => store.AddItem(ItemId.Pearl, need));
            for (int i = 0; i < reef.Length; i++) { int p = store.Quantity(ItemId.Pearl); Assert.AreEqual(PurchaseResult.Success, eco.Restore(), reef[i].title); c += reef[i].coins; Assert.AreEqual(c, store.Coins); Assert.AreEqual(p - reef[i].pearls, store.Quantity(ItemId.Pearl)); Assert.AreEqual(i + 1, eco.ReefStage); if (i == 3) Reopen(); }
            Assert.AreEqual(PurchaseResult.MaxLevel, eco.Restore()); Assert.AreEqual(0, store.Quantity(ItemId.Pearl)); Assert.AreEqual(c, store.Coins); CheckLedger();
        }
        [Test] public void EveryHeroHasATalentAndEveryWorldATrait()
        {
            Assert.AreEqual(cat.characters.Length, cat.characters.Select(x => x.perk).Distinct().Count()); foreach (var h in cat.characters) { Assert.AreNotEqual(Perk.None, h.perk, h.id); Assert.IsNotEmpty(h.perkText); } Assert.AreEqual(cat.themes.Length, cat.themes.Select(x => x.trait).Distinct().Count()); foreach (var w in cat.themes) { Assert.IsNotEmpty(w.traitText); Assert.AreEqual(6, w.segments.Length); }
            foreach (var s in cat.economy.reef) { Assert.IsNotEmpty(s.story); Assert.Greater(s.pearls, 0); Assert.IsTrue(File.Exists("Assets/_Game/UI/Sprites/" + s.picture + ".png"), s.picture); }
        }
    }
}

using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace EndlessRunner.Tests
{
    public sealed class ProgressionTests
    {
        private string path; private GameCatalog cat; private SaveSystem save;
        [SetUp] public void SetUp()
        {
            path = Path.Combine(Path.GetTempPath(), "cr_" + Guid.NewGuid().ToString("N") + ".json"); save = new SaveSystem(path); cat = ScriptableObject.CreateInstance<GameCatalog>(); cat.gameplay = ScriptableObject.CreateInstance<GameplayConfig>();
            cat.characters = new[] { Make<CharacterData>(c => c.id = "younis"), Make<CharacterData>(c => { c.id = "rio"; c.price = 1000; }) }; cat.boards = new[] { Make<HoverboardData>(b => b.id = "tide") };
            cat.upgrades = new UpgradeData[4]; for (int i = 0; i < 4; i++) { int k = i; cat.upgrades[i] = Make<UpgradeData>(u => u.type = (PowerUpType)k); }
            cat.missions = new[] { Goal("a", StatType.Coins, 10, 50), Goal("b", StatType.Jumps, 2, 60), Goal("c", StatType.Slides, 1, 70), Goal("d", StatType.Coins, 99, 1) }; cat.achievements = new[] { Goal("x", StatType.Coins, 5, 5) };
        }
        [TearDown] public void TearDown() { foreach (var s in new[] { "", ".bak", ".tmp" }) if (File.Exists(path + s)) File.Delete(path + s); }
        private static T Make<T>(Action<T> f) where T : ScriptableObject { var o = ScriptableObject.CreateInstance<T>(); f(o); return o; }
        private static MissionData Goal(string id, StatType s, int target, int reward) => Make<MissionData>(m => { m.id = id; m.stat = s; m.target = target; m.reward = reward; m.description = "{0}"; });

        [Test] public void SaveRoundTrips() { save.Data.coins = 4321; save.Data.upgradeLevels[2] = 5; save.Data.characters.Add("rio"); save.Data.character = "rio"; Assert.IsTrue(save.Save()); var b = new SaveSystem(path).Data; Assert.AreEqual(4321, b.coins); Assert.AreEqual(5, b.upgradeLevels[2]); Assert.AreEqual("rio", b.character); }
        [Test] public void CorruptSaveFallsBackToBackup() { save.Data.coins = 700; save.Save(); save.Data.coins = 800; save.Save(); File.WriteAllText(path, "{ broken"); Assert.AreEqual(700, new SaveSystem(path).Data.coins); }
        [Test] public void MissingSaveUsesDefaults() { Assert.AreEqual(250, save.Data.coins); Assert.Contains("younis", save.Data.characters); }
        [Test] public void InvalidValuesAreRepaired() { var d = new SaveData { coins = -5, character = "ghost", upgradeLevels = new[] { 99, -3 }, boards = null, musicVolume = float.NaN, quality = 9 }; d.Validate(); Assert.AreEqual(0, d.coins); Assert.AreEqual("younis", d.character); CollectionAssert.AreEqual(new[] { 6, 0, 0, 0 }, d.upgradeLevels); Assert.IsNotNull(d.boards); Assert.AreEqual(0.7f, d.musicVolume); Assert.AreEqual(2, d.quality); }
        [Test] public void OldProfilesMoveOnceToTheNewDefault() { var d = new SaveData { version = 1, character = "zaya", characters = null, coins = 77 }; d.Validate(); Assert.AreEqual("younis", d.character); CollectionAssert.AreEquivalent(new[] { "younis", "zaya" }, d.characters); Assert.AreEqual(77, d.coins); d.character = "zaya"; d.Validate(); Assert.AreEqual("zaya", d.character); }
        [Test] public void ShopChargesOnceAndRefusesWhenPoor() { var s = new ShopManager(cat, save); Assert.IsFalse(s.BuyOrSelect(cat.characters[1])); save.Data.coins = 1500; Assert.IsTrue(s.BuyOrSelect(cat.characters[1])); Assert.IsTrue(s.BuyOrSelect(cat.characters[1])); Assert.AreEqual(500, save.Data.coins); }
        [Test] public void UpgradesStopAtSix() { var s = new ShopManager(cat, save); save.Data.coins = 1000000; for (int i = 0; i < 6; i++) Assert.IsTrue(s.BuyUpgrade(PowerUpType.Jetpack)); Assert.IsFalse(s.BuyUpgrade(PowerUpType.Jetpack)); Assert.AreEqual(24f, new PowerUpManager(cat, save).DurationOf(PowerUpType.Jetpack)); }
        [Test] public void DailyRewardOncePerDayAndStreakResets()
        {
            var now = new DateTime(2026, 5, 1, 9, 0, 0); var s = new ShopManager(cat, save, () => now); Assert.AreEqual(100, s.ClaimDaily()); Assert.AreEqual(0, s.ClaimDaily()); now = now.AddDays(1); Assert.AreEqual(200, s.ClaimDaily());
            now = now.AddDays(-1); Assert.AreEqual(0, s.ClaimDaily()); now = now.AddDays(4); Assert.AreEqual(100, s.ClaimDaily());
        }
        [Test] public void MissionsPayOnceAndRaiseMultiplier()
        {
            var m = new MissionManager(cat, save); int start = save.Data.coins; m.Report(StatType.Coins, 50); m.Report(StatType.Coins, 50); Assert.AreEqual(start + 55, save.Data.coins); Assert.IsFalse(m.TryAdvanceSet());
            m.Report(StatType.Jumps, 2); m.Report(StatType.Slides, 1); Assert.IsTrue(m.TryAdvanceSet()); Assert.AreEqual(2, m.Multiplier); Assert.AreEqual("d", m.Mission(0).id);
        }
        [Test] public void PowerUpsExpireAndBoardUsesCharge()
        {
            var p = new PowerUpManager(cat, save); int ended = 0; p.Expired += _ => ended++; p.Activate(PowerUpType.ScoreMultiplier); Assert.AreEqual(2, p.ScoreFactor); p.Tick(9f); Assert.AreEqual(1, p.ScoreFactor); Assert.AreEqual(1, ended);
            int c = save.Data.boardCharges; Assert.IsTrue(p.TryBoard()); Assert.IsFalse(p.TryBoard()); Assert.AreEqual(c - 1, save.Data.boardCharges); p.BreakBoard(); Assert.IsFalse(p.BoardActive); Assert.IsTrue(p.Invulnerable);
        }
        [Test] public void ScoreUsesMultiplier() { var s = new ScoreManager(); s.Reset(1); s.Tick(10f, 1f); Assert.AreEqual(50, s.Score); s.SetFactor(2); s.Tick(20f, 1f); Assert.AreEqual(150, s.Score); s.AddCoin(); Assert.AreEqual(1, s.Coins); Assert.AreEqual(154, s.Score); }
    }
}

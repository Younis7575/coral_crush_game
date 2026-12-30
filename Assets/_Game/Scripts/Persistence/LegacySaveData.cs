using System;
using System.Collections.Generic;

namespace EndlessRunner
{
    /// <summary>Progress counter used by the JSON profile of version 1.0.</summary>
    [Serializable]
    public sealed class LegacyGoal { public string id; public int value; public bool claimed; }

    /// <summary>The profile.json of version 1.0. Only read, once, to move an existing player into the database.</summary>
    [Serializable]
    public sealed class LegacySaveData
    {
        public int version = 2, coins, bestScore, bestDistance, reviveTokens, boardCharges, missionSet, dailyStreak, quality = 1;
        public string character, board;
        public List<string> characters, boards;
        public int[] upgradeLevels;
        public List<LegacyGoal> achievements;
        public long lastDailyDay;
        public float musicVolume = 0.7f, sfxVolume = 1f;
        public bool muted;

        /// <summary>Clamps every value, so a damaged file can never create an invalid profile.</summary>
        public void Validate()
        {
            coins = Clamp(coins, 0, PlayerStore.MaxCurrency); bestScore = Math.Max(0, bestScore); bestDistance = Math.Max(0, bestDistance); reviveTokens = Clamp(reviveTokens, 0, 999); boardCharges = Clamp(boardCharges, 0, 999);
            missionSet = Clamp(missionSet, 0, 1000); dailyStreak = Clamp(dailyStreak, 0, 7); quality = Clamp(quality, 0, 2); lastDailyDay = lastDailyDay < 0 || lastDailyDay > 3000000 ? 0 : lastDailyDay;
            characters = Clean(characters); boards = Clean(boards); if (version < 2 && !characters.Contains("zaya")) characters.Add("zaya"); // every version 1 profile started with Zaya
            if (string.IsNullOrEmpty(character) || version < 2 && character == "zaya" || !characters.Contains(character)) character = "younis"; if (string.IsNullOrEmpty(board) || !boards.Contains(board)) board = "tide";
            if (upgradeLevels == null) upgradeLevels = new int[4]; if (upgradeLevels.Length != 4) Array.Resize(ref upgradeLevels, 4); for (int i = 0; i < 4; i++) upgradeLevels[i] = Clamp(upgradeLevels[i], 0, UpgradeData.MaxLevel);
            achievements ??= new List<LegacyGoal>(); achievements.RemoveAll(g => g == null || string.IsNullOrEmpty(g.id)); foreach (var g in achievements) g.value = Math.Max(0, g.value);
            musicVolume = Unit(musicVolume, 0.7f); sfxVolume = Unit(sfxVolume, 1f);
        }
        private static List<string> Clean(List<string> l) { l ??= new List<string>(); l.RemoveAll(string.IsNullOrEmpty); return l; }
        private static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v;
        private static float Unit(float v, float fallback) => float.IsNaN(v) ? fallback : v < 0f ? 0f : v > 1f ? 1f : v;
    }
}

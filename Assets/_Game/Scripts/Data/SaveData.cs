using System;
using System.Collections.Generic;

namespace EndlessRunner
{
    /// <summary>Progress counter for a mission or achievement.</summary>
    [Serializable]
    public sealed class GoalProgress { public string id; public int value; public bool claimed; }

    /// <summary>Serializable player profile.</summary>
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 2;
        public const string DefaultCharacter = "younis";
        public const string DefaultBoard = "tide";

        public int version = CurrentVersion;
        public int coins = 250;
        public int bestScore;
        public int bestDistance;
        public int reviveTokens = 1;
        public int boardCharges = 3;
        public string character = DefaultCharacter;
        public string board = DefaultBoard;
        public List<string> characters = new List<string>();
        public List<string> boards = new List<string>();
        public int[] upgradeLevels = new int[4];
        public List<GoalProgress> missions = new List<GoalProgress>();
        public List<GoalProgress> achievements = new List<GoalProgress>();
        public int missionSet;
        public int dailyStreak;
        public long lastDailyDay;
        public float musicVolume = 0.7f;
        public float sfxVolume = 1f;
        public bool muted;
        public int quality = 1;

        /// <summary>Repairs missing or out of range values so a damaged file can never break the game.</summary>
        public void Validate()
        {
            // Version 1 profiles started with Zaya: they keep her and move once to the new default runner.
            if (version < 2 && (string.IsNullOrEmpty(character) || character == "zaya")) { characters = Owned(characters, "zaya"); character = DefaultCharacter; }
            version = CurrentVersion;
            coins = Math.Max(0, coins); bestScore = Math.Max(0, bestScore); bestDistance = Math.Max(0, bestDistance);
            reviveTokens = Clamp(reviveTokens, 0, 999); boardCharges = Clamp(boardCharges, 0, 999);
            missionSet = Math.Max(0, missionSet); dailyStreak = Math.Max(0, dailyStreak); lastDailyDay = Math.Max(0, lastDailyDay);
            characters = Owned(characters, DefaultCharacter); boards = Owned(boards, DefaultBoard);
            if (string.IsNullOrEmpty(character) || !characters.Contains(character)) character = DefaultCharacter;
            if (string.IsNullOrEmpty(board) || !boards.Contains(board)) board = DefaultBoard;
            if (upgradeLevels == null) upgradeLevels = new int[4];
            if (upgradeLevels.Length != 4) Array.Resize(ref upgradeLevels, 4);
            for (int i = 0; i < 4; i++) upgradeLevels[i] = Clamp(upgradeLevels[i], 0, UpgradeData.MaxLevel);
            missions = Goals(missions); achievements = Goals(achievements);
            musicVolume = Unit(musicVolume, 0.7f); sfxVolume = Unit(sfxVolume, 1f); quality = Clamp(quality, 0, 2);
        }

        private static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v;
        private static float Unit(float v, float fallback) => float.IsNaN(v) ? fallback : v < 0f ? 0f : v > 1f ? 1f : v;
        private static List<string> Owned(List<string> l, string must)
        {
            l = l ?? new List<string>(); l.RemoveAll(string.IsNullOrEmpty);
            if (!l.Contains(must)) l.Insert(0, must);
            return l;
        }
        private static List<GoalProgress> Goals(List<GoalProgress> l)
        {
            l = l ?? new List<GoalProgress>(); l.RemoveAll(g => g == null || string.IsNullOrEmpty(g.id));
            foreach (var g in l) g.value = Math.Max(0, g.value);
            return l;
        }
    }
}

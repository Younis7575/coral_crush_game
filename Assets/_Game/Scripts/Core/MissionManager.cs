using System;
using System.Collections.Generic;

namespace EndlessRunner
{
    /// <summary>Tracks the active set of three missions and all achievements.</summary>
    public sealed class MissionManager
    {
        public const int SetSize = 3, MaxMultiplier = 30;
        private readonly GameCatalog catalog; private readonly SaveSystem save;
        private readonly MissionData[] active = new MissionData[SetSize]; private readonly GoalProgress[] progress = new GoalProgress[SetSize];
        private readonly GoalProgress[] achievementProgress;
        public MissionManager(GameCatalog c, SaveSystem s)
        {
            catalog = c; save = s; achievementProgress = new GoalProgress[c.achievements.Length];
            for (int i = 0; i < achievementProgress.Length; i++) achievementProgress[i] = Find(s.Data.achievements, c.achievements[i].id);
            LoadSet();
        }

        public event Action<MissionData> MissionCompleted;
        public event Action<MissionData> AchievementCompleted;
        /// <summary>All three missions finished; carries the new score multiplier.</summary>
        public event Action<int> SetCompleted;

        /// <summary>Permanent score multiplier: one plus completed sets.</summary>
        public int Multiplier => Math.Min(MaxMultiplier, 1 + save.Data.missionSet);
        public MissionData Mission(int i) => active[i];
        public int Progress(int i) => Math.Min(progress[i].value, active[i].target);
        public bool IsDone(int i) => progress[i].value >= active[i].target;
        public int AchievementValue(int i) => Math.Min(achievementProgress[i].value, catalog.achievements[i].target);

        /// <summary>Adds to every goal that counts <paramref name="stat"/>. Rewards are paid immediately.</summary>
        public void Report(StatType stat, int amount)
        {
            if (amount <= 0) return;
            for (int i = 0; i < SetSize; i++) if (active[i].stat == stat && Advance(progress[i], active[i], amount)) MissionCompleted?.Invoke(active[i]);
            for (int i = 0; i < achievementProgress.Length; i++)
                if (catalog.achievements[i].stat == stat && Advance(achievementProgress[i], catalog.achievements[i], amount)) AchievementCompleted?.Invoke(catalog.achievements[i]);
        }

        /// <summary>Starts the next set when the current one is finished. Called between runs.</summary>
        public bool TryAdvanceSet()
        {
            for (int i = 0; i < SetSize; i++) if (!IsDone(i)) return false;
            save.Data.missionSet++; save.Data.missions.Clear(); LoadSet(); SetCompleted?.Invoke(Multiplier); return true;
        }

        private bool Advance(GoalProgress p, MissionData m, int amount)
        {
            if (p.claimed) return false;
            p.value = (int)Math.Min(int.MaxValue, (long)p.value + amount);
            if (p.value < m.target) return false;
            p.claimed = true; save.Data.coins += m.reward; return true;
        }

        private void LoadSet()
        {
            int n = catalog.missions.Length;
            for (int i = 0; i < SetSize; i++) { active[i] = catalog.missions[(save.Data.missionSet * SetSize + i) % n]; progress[i] = Find(save.Data.missions, active[i].id); }
        }

        private static GoalProgress Find(List<GoalProgress> l, string id)
        {
            foreach (var g in l) if (g.id == id) return g;
            var n = new GoalProgress { id = id }; l.Add(n); return n;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;

namespace EndlessRunner
{
    /// <summary>Progress of one goal in one period.</summary>
    public sealed class Goal
    {
        public MissionData Data; public string PeriodKey; public int Progress; public bool Claimed; internal bool Dirty;
        public bool Done => Progress >= Data.target;
        public bool CanClaim => Done && !Claimed;
    }

    /// <summary>
    /// Daily and weekly missions plus lifetime achievements. Progress is counted in memory during a run and stored
    /// in one transaction by <see cref="Flush"/>. Each reward is paid once, when the player claims it.
    /// </summary>
    public sealed class MissionManager
    {
        public const int PerPeriod = 4, MaxMultiplier = 30, StarsPerMultiplier = 3;
        private readonly GameCatalog catalog; private readonly PlayerStore store; private readonly Func<DateTime> clock; private readonly List<Goal> daily = new List<Goal>(), weekly = new List<Goal>(), achievements = new List<Goal>();
        private string dayKey, weekKey; private readonly long[] totals = new long[Enum.GetValues(typeof(StatType)).Length]; private bool counted;

        public MissionManager(GameCatalog c, PlayerStore s, Func<DateTime> now = null)
        {
            catalog = c; store = s; clock = now ?? (() => DateTime.Now); var rows = new Dictionary<string, object[]>(); foreach (var r in s.Database.Sql.Query("SELECT achievement_id, progress, claimed_at FROM Achievements")) rows[(string)r[0]] = r;
            foreach (var m in c.achievements) { rows.TryGetValue(m.id, out var r); achievements.Add(new Goal { Data = m, PeriodKey = "all", Progress = r == null ? 0 : (int)(long)r[1], Claimed = r != null && r[2] != null }); }
            Roll();
        }

        /// <summary>Raised when a goal reaches its target.</summary>
        public event Action<MissionData> Completed;
        public IReadOnlyList<Goal> Daily => daily;
        public IReadOnlyList<Goal> Weekly => weekly;
        public IReadOnlyList<Goal> Achievements => achievements;
        /// <summary>Permanent score multiplier: one, plus one for every three claimed missions.</summary>
        public int Multiplier => Math.Min(MaxMultiplier, 1 + store.Stars / StarsPerMultiplier);
        public int Claimable { get { int n = 0; foreach (var l in Lists) foreach (var g in l) if (g.CanClaim) n++; return n; } }
        private IEnumerable<List<Goal>> Lists { get { yield return daily; yield return weekly; yield return achievements; } }
        public TimeSpan DailyResetIn => clock().Date.AddDays(1) - clock();

        /// <summary>
        /// Starts new daily and weekly sets when the local date has moved on. A clock that is turned back keeps the
        /// current sets, so old missions cannot be claimed again.
        /// </summary>
        public bool Roll()
        {
            var today = clock().Date; string d = Key(today), w = Key(today.AddDays(-(((int)today.DayOfWeek + 6) % 7))); if (dayKey == null) { dayKey = Latest("daily"); weekKey = Latest("weekly"); Load(daily, GoalPeriod.Daily, dayKey); Load(weekly, GoalPeriod.Weekly, weekKey); }
            bool newDay = string.CompareOrdinal(d, dayKey) > 0, newWeek = string.CompareOrdinal(w, weekKey) > 0; if (!newDay && !newWeek) return false;
            Flush(); if (newDay) Load(daily, GoalPeriod.Daily, dayKey = d); if (newWeek) Load(weekly, GoalPeriod.Weekly, weekKey = w);
            store.Write(() =>
            {
                string old = Key(today.AddDays(-60)); store.Database.Sql.Execute("DELETE FROM Missions WHERE period_key<?", old);
                foreach (var l in new[] { daily, weekly }) foreach (var g in l) store.Database.Sql.Execute("INSERT OR IGNORE INTO Missions(mission_id, period_type, period_key, progress, target) VALUES(?,?,?,0,?)", g.Data.id, Type(g), g.PeriodKey, g.Data.target);
            });
            return true;
        }

        /// <summary>Feeds an event into every goal that counts <paramref name="stat"/>.</summary>
        public void Report(StatType stat, int amount)
        {
            if (amount <= 0) return; int n = (int)stat; totals[n] = MissionData.KeepsBest(stat) ? Math.Max(totals[n], amount) : totals[n] + amount; counted = true; Report(daily, stat, amount); Report(weekly, stat, amount); Report(achievements, stat, amount);
        }
        private void Report(List<Goal> list, StatType stat, int amount)
        {
            for (int i = 0; i < list.Count; i++)
            {
                var g = list[i]; if (g.Data.stat != stat || g.Done) continue; int v = MissionData.KeepsBest(stat) ? Math.Max(g.Progress, amount) : (int)Math.Min(g.Data.target, (long)g.Progress + amount);
                v = Math.Min(v, g.Data.target); if (v == g.Progress) continue; g.Progress = v; g.Dirty = true; if (g.Done) Completed?.Invoke(g.Data);
            }
        }

        /// <summary>Stores changed progress.</summary>
        public void Flush()
        {
            bool any = counted; foreach (var l in Lists) foreach (var g in l) any |= g.Dirty; if (!any) return;
            if (store.Write(StoreDirty) != PurchaseResult.Success) return; foreach (var l in Lists) foreach (var g in l) g.Dirty = false; Array.Clear(totals, 0, totals.Length); counted = false;
        }
        private void StoreDirty()
        {
            var sql = store.Database.Sql; for (int i = 0; i < totals.Length; i++) if (totals[i] > 0) store.AddStat((StatType)i, totals[i]);
            foreach (var l in Lists) foreach (var g in l)
                {
                    if (!g.Dirty) continue; string now = GameDatabase.Now;
                    if (g.Data.period == GoalPeriod.Lifetime) { if (sql.Execute("UPDATE Achievements SET progress=?, unlocked_at=COALESCE(unlocked_at,?) WHERE achievement_id=?", g.Progress, g.Done ? now : null, g.Data.id) == 0) sql.Execute("INSERT INTO Achievements(achievement_id, progress, unlocked_at) VALUES(?,?,?)", g.Data.id, g.Progress, g.Done ? now : null); }
                    else sql.Execute("UPDATE Missions SET progress=?, status=? WHERE mission_id=? AND period_type=? AND period_key=? AND status<>'claimed'", g.Progress, g.Done ? "completed" : "active", g.Data.id, Type(g), g.PeriodKey);
                }
        }

        /// <summary>Pays a finished goal once.</summary>
        public PurchaseResult Claim(Goal g)
        {
            if (g.Claimed) return PurchaseResult.AlreadyOwned; if (!g.Done) return PurchaseResult.Locked; Flush(); bool life = g.Data.period == GoalPeriod.Lifetime; string id = (life ? "achievement:" : "mission:") + g.Data.id + ":" + g.PeriodKey;
            var r = store.Write(() =>
            {
                var sql = store.Database.Sql; int n = life ? sql.Execute("UPDATE Achievements SET claimed_at=? WHERE achievement_id=? AND claimed_at IS NULL AND unlocked_at IS NOT NULL", GameDatabase.Now, g.Data.id)
                    : sql.Execute("UPDATE Missions SET status='claimed', claimed_at=? WHERE mission_id=? AND period_type=? AND period_key=? AND status='completed'", GameDatabase.Now, g.Data.id, Type(g), g.PeriodKey);
                if (n != 1) PlayerStore.Decline(PurchaseResult.AlreadyOwned); store.Move(Currency.Coins, g.Data.reward, life ? "achievement" : "mission", g.Data.id, id + ":coins"); store.Move(Currency.Gems, g.Data.gems, life ? "achievement" : "mission", g.Data.id, id + ":gems"); store.AddXp(g.Data.xp); if (!life) store.AddStar();
            });
            if (r == PurchaseResult.Success) g.Claimed = true; return r;
        }

        private void Load(List<Goal> into, GoalPeriod p, string key)
        {
            into.Clear(); if (key == "") return; var rows = new Dictionary<string, object[]>(); foreach (var r in store.Database.Sql.Query("SELECT mission_id, progress, status FROM Missions WHERE period_type=? AND period_key=?", TypeName(p), key)) rows[(string)r[0]] = r;
            foreach (var m in Pick(p, key)) { rows.TryGetValue(m.id, out var r); into.Add(new Goal { Data = m, PeriodKey = key, Progress = r == null ? 0 : Math.Min((int)(long)r[1], m.target), Claimed = r != null && (string)r[2] == "claimed" }); }
        }
        /// <summary>The same date always gives the same missions, never two with the same statistic.</summary>
        private IEnumerable<MissionData> Pick(GoalPeriod p, string key)
        {
            var pool = new List<MissionData>(); foreach (var m in catalog.missions) if (m.period == p) pool.Add(m); int seed = 17; foreach (char c in key) seed = unchecked(seed * 31 + c); var rng = new Random(seed); var used = new HashSet<StatType>();
            for (int n = 0; n < PerPeriod && pool.Count > 0;) { int i = rng.Next(pool.Count); var m = pool[i]; pool.RemoveAt(i); if (!used.Add(m.stat)) continue; n++; yield return m; }
        }
        private string Latest(string type) { var r = store.Database.Sql.Query("SELECT MAX(period_key) FROM Missions WHERE period_type=?", type); return r.Count == 0 || r[0][0] == null ? "" : (string)r[0][0]; }
        private static string Key(DateTime d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        private static string TypeName(GoalPeriod p) => p == GoalPeriod.Daily ? "daily" : "weekly";
        private static string Type(Goal g) => TypeName(g.Data.period);
    }
}

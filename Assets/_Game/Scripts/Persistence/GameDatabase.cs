using System;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace EndlessRunner
{
    /// <summary>
    /// Owns coral_rush.db: opens it, applies ordered migrations, verifies integrity, keeps a backup and
    /// restores that backup when the live file is damaged.
    /// </summary>
    public sealed class GameDatabase : IDisposable
    {
        public const string FileName = "coral_rush.db";
        /// <summary>Each entry upgrades the schema by one version. Never edit a released entry: append a new one.</summary>
        private static readonly string[][] Migrations =
        {
            new[]
            {
                "CREATE TABLE PlayerProfile (player_id TEXT PRIMARY KEY, display_name TEXT NOT NULL DEFAULT 'Diver', level INTEGER NOT NULL DEFAULT 1 CHECK(level >= 1), xp INTEGER NOT NULL DEFAULT 0 CHECK(xp >= 0), total_distance REAL NOT NULL DEFAULT 0 CHECK(total_distance >= 0), best_score INTEGER NOT NULL DEFAULT 0 CHECK(best_score >= 0), best_distance INTEGER NOT NULL DEFAULT 0 CHECK(best_distance >= 0), mission_stars INTEGER NOT NULL DEFAULT 0 CHECK(mission_stars >= 0), created_at TEXT NOT NULL, updated_at TEXT NOT NULL)",
                "CREATE TABLE Wallet (player_id TEXT PRIMARY KEY, coins INTEGER NOT NULL DEFAULT 0 CHECK(coins >= 0), gems INTEGER NOT NULL DEFAULT 0 CHECK(gems >= 0), updated_at TEXT NOT NULL, FOREIGN KEY(player_id) REFERENCES PlayerProfile(player_id) ON DELETE CASCADE)",
                "CREATE TABLE Characters (character_id TEXT PRIMARY KEY, owned INTEGER NOT NULL DEFAULT 0 CHECK(owned IN (0,1)), unlocked_at TEXT)",
                "CREATE TABLE Inventory (item_id TEXT PRIMARY KEY, item_type TEXT NOT NULL, quantity INTEGER NOT NULL DEFAULT 1 CHECK(quantity >= 0), acquired_at TEXT NOT NULL)",
                "CREATE TABLE EquippedItems (slot TEXT PRIMARY KEY, item_id TEXT NOT NULL, updated_at TEXT NOT NULL)",
                "CREATE TABLE Upgrades (upgrade_id TEXT PRIMARY KEY, level INTEGER NOT NULL DEFAULT 0 CHECK(level >= 0), updated_at TEXT NOT NULL)",
                "CREATE TABLE Missions (mission_id TEXT NOT NULL, period_type TEXT NOT NULL, period_key TEXT NOT NULL, progress INTEGER NOT NULL DEFAULT 0 CHECK(progress >= 0), target INTEGER NOT NULL CHECK(target > 0), status TEXT NOT NULL DEFAULT 'active' CHECK(status IN ('active','completed','claimed')), claimed_at TEXT, PRIMARY KEY(mission_id, period_type, period_key))",
                "CREATE TABLE Achievements (achievement_id TEXT PRIMARY KEY, progress INTEGER NOT NULL DEFAULT 0 CHECK(progress >= 0), unlocked_at TEXT, claimed_at TEXT)",
                "CREATE TABLE RunHistory (run_id TEXT PRIMARY KEY, score INTEGER NOT NULL DEFAULT 0 CHECK(score >= 0), distance REAL NOT NULL DEFAULT 0 CHECK(distance >= 0), coins_earned INTEGER NOT NULL DEFAULT 0 CHECK(coins_earned >= 0), gems_earned INTEGER NOT NULL DEFAULT 0 CHECK(gems_earned >= 0), started_at TEXT NOT NULL, ended_at TEXT NOT NULL)",
                "CREATE TABLE DailyRewards (reward_day TEXT PRIMARY KEY, claimed_at TEXT NOT NULL, streak INTEGER NOT NULL CHECK(streak >= 1))",
                "CREATE TABLE Transactions (transaction_id TEXT PRIMARY KEY, type TEXT NOT NULL, currency TEXT, amount INTEGER NOT NULL, item_id TEXT, created_at TEXT NOT NULL, metadata_json TEXT)",
                "CREATE TABLE Settings (setting_key TEXT PRIMARY KEY, setting_value TEXT NOT NULL, updated_at TEXT NOT NULL)",
                "CREATE INDEX idx_runhistory_ended_at ON RunHistory(ended_at)",
                "CREATE INDEX idx_transactions_created_at ON Transactions(created_at)",
                "CREATE INDEX idx_missions_status ON Missions(status)",
            },
            new[] { "ALTER TABLE RunHistory ADD COLUMN xp_earned INTEGER NOT NULL DEFAULT 0", "ALTER TABLE RunHistory ADD COLUMN world_id TEXT" },
            // Lifetime statistics, started from what the older tables already know.
            new[]
            {
                "CREATE TABLE PlayerStats (stat TEXT PRIMARY KEY, value INTEGER NOT NULL DEFAULT 0 CHECK(value >= 0))",
                "INSERT INTO PlayerStats(stat, value) SELECT 'Runs', COUNT(*) FROM RunHistory UNION ALL SELECT 'Coins', COALESCE(SUM(coins_earned),0) FROM RunHistory UNION ALL SELECT 'Gems', COALESCE(SUM(gems_earned),0) FROM RunHistory",
                "INSERT INTO PlayerStats(stat, value) SELECT CASE achievement_id WHEN 'a_jump' THEN 'Jumps' WHEN 'a_slide' THEN 'Slides' WHEN 'a_power' THEN 'PowerUps' WHEN 'a_board' THEN 'BoardsUsed' WHEN 'a_clean' THEN 'CleanDistance' ELSE 'Combo' END, progress FROM Achievements WHERE achievement_id IN ('a_jump','a_slide','a_power','a_board','a_clean','a_combo')",
            },
        };
        public static int LatestVersion => Migrations.Length;

        private readonly string path; private bool changed;
        public ISqlDatabase Sql { get; private set; }
        /// <summary>True when the damaged live file was replaced by the backup, or by a new profile when there was none.</summary>
        public bool Recovered { get; private set; }
        public int Version { get; private set; }
        public string BackupPath => path + ".bak";

        public GameDatabase(string file, int targetVersion = int.MaxValue)
        {
            path = file; int target = Math.Min(targetVersion, LatestVersion);
            if (!TryOpen(target, out var why))
            {
                Debug.LogWarning("Database could not be used, restoring the backup. " + why); Recovered = true; SetAside();
                if (File.Exists(BackupPath)) File.Copy(BackupPath, path, true);
                if (!TryOpen(target, out why)) { SetAside(); if (!TryOpen(target, out why)) throw new SqlException("Database cannot be created: " + why); }
            }
        }

        /// <summary>Runs <paramref name="body"/> atomically: either every statement is stored or none is.</summary>
        public void InTransaction(Action body)
        {
            Sql.Begin();
            try { body(); Sql.Commit(); changed = true; }
            catch { try { Sql.Rollback(); } catch (SqlException e) { Debug.LogWarning("Rollback: " + e.Message); } throw; }
        }

        /// <summary>Copies the database to its backup file. Called at launch and when the app is left.</summary>
        public void Backup(bool force = false)
        {
            if (Sql == null || !changed && !force) return;
            try { Sql.Query("PRAGMA wal_checkpoint(TRUNCATE)"); string tmp = BackupPath + ".tmp"; File.Copy(path, tmp, true); if (File.Exists(BackupPath)) File.Delete(BackupPath); File.Move(tmp, BackupPath); changed = false; }
            catch (Exception e) when (e is IOException || e is SqlException || e is UnauthorizedAccessException) { Debug.LogWarning("Backup skipped: " + e.Message); }
        }
        public void Dispose() { Sql?.Dispose(); Sql = null; }

        public static string Now => DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
        public long Scalar(string sql, params object[] args) { var r = Sql.Query(sql, args); return r.Count == 0 || r[0][0] == null ? 0 : Convert.ToInt64(r[0][0]); }

        private bool TryOpen(int target, out string why)
        {
            why = null; bool hadFile = File.Exists(path) && new FileInfo(path).Length > 0;
            try
            {
                if (hadFile && !HasHeader()) { why = "not a database file"; return false; }
                Sql = SqlDatabase.Open(path); Sql.Query("PRAGMA journal_mode=WAL"); Sql.Query("PRAGMA synchronous=NORMAL"); Sql.Query("PRAGMA foreign_keys=ON"); Sql.Query("PRAGMA busy_timeout=3000");
                var ok = Sql.Query("PRAGMA quick_check(1)"); if (ok.Count == 0 || (string)ok[0][0] != "ok") throw new SqlException("integrity check failed");
                bool blank = Scalar("SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='SchemaMigrations'") == 0;
                // Android deletes a damaged file by itself. A blank database beside a backup means exactly that happened.
                if (blank && File.Exists(BackupPath) && !Recovered) throw new SqlException("the live file is missing or was cleared");
                Migrate(target); return true;
            }
            catch (Exception e) when (e is SqlException || e is IOException || e is UnauthorizedAccessException) { why = e.Message; Dispose(); return false; }
        }

        private void Migrate(int target)
        {
            Sql.Execute("CREATE TABLE IF NOT EXISTS SchemaMigrations (version INTEGER PRIMARY KEY, applied_at TEXT NOT NULL)");
            Version = (int)Scalar("SELECT MAX(version) FROM SchemaMigrations");
            for (int v = Version + 1; v <= target; v++) { int n = v; InTransaction(() => { foreach (var s in Migrations[n - 1]) Sql.Execute(s); Sql.Execute("INSERT INTO SchemaMigrations(version, applied_at) VALUES(?,?)", n, Now); }); Version = v; }
        }
        private bool HasHeader() { var b = new byte[15]; using var f = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite); return f.Read(b, 0, 15) == 15 && System.Text.Encoding.ASCII.GetString(b) == "SQLite format 3"; }
        /// <summary>Keeps the damaged file for diagnosis instead of deleting it.</summary>
        private void SetAside() { Dispose(); foreach (var s in new[] { "-wal", "-shm" }) if (File.Exists(path + s)) File.Delete(path + s); if (!File.Exists(path)) return; if (File.Exists(path + ".corrupt")) File.Delete(path + ".corrupt"); File.Move(path, path + ".corrupt"); }
    }
}

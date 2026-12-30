# Database

File `coral_rush.db` in the app's private folder (`Application.persistentDataPath`), with `coral_rush.db.bak` as backup. Android uses the system SQLite through `android.database.sqlite`; the editor uses the SQLite library of the operating system. No package was added.

* WAL journal, foreign keys on, every value bound as a parameter, every change in one transaction.
* Versions are listed in `SchemaMigrations`. Migrations live in `GameDatabase.Migrations`: never edit a released entry, append a new one.
* On start: open, `integrity_check`, migrate. If that fails the file is set aside as `.corrupt`, the backup is restored, and only without a usable backup a new profile begins.
* Data is seeded only when `PlayerProfile` is empty. An old `profile.json` is imported once and renamed to `.imported`.

| Table | Key | Content |
|---|---|---|
| PlayerProfile | player_id | level, xp, best score and distance, total distance, mission stars |
| Wallet | player_id | coins, gems; both `CHECK >= 0` |
| Characters | character_id | owned characters |
| Inventory | item_id | boards, outfits, trails, consumables with quantity |
| EquippedItems | slot | character, board, skin, trail, world |
| Upgrades | upgrade_id | level |
| Missions | mission_id, period_type, period_key | progress, target, status |
| Achievements | achievement_id | progress, unlocked, claimed |
| RunHistory | run_id | score, distance, earnings, XP, world |
| DailyRewards | reward_day | streak |
| Transactions | transaction_id | every coin and gem movement |
| Settings | setting_key | value |

## Rules
* The wallet always equals the sum of `Transactions`, up to the cap of 999,999,999. Tests check this.
* Rewards use fixed transaction ids, for example `level:4:coins`, so they cannot be paid twice.
* A run is stored under its `run_id`. After a revive only the difference is paid.

## Differences from the schema in the brief
* Prices, names and mission texts stay in ScriptableObjects, because they are design data and change with an app update. The database holds only player data.
* Version 2 adds `xp_earned` and `world_id` to `RunHistory`.
* Version 3 adds `PlayerStats` (stat, value): lifetime totals and records, started from the older tables.
* At start, runs beyond the newest 500 are dropped, and old repeatable currency movements are replaced by one `archive` row for each currency, so the ledger still equals the wallet.
* `EquippedItems` may have no `companion` row: that means no pal is equipped.

# Missing features after 3.0

| Feature | What it needs |
|---|---|
| Test with real players | 12 or more testers, see `StoreListing/LAUNCH_GUIDE.md` |
| Leaderboard, friend scores | Google Play Games account of the owner and an SDK |
| Advertisements, purchases | AdMob and Play Billing accounts, SDKs, new privacy texts |
| Crash reports and analytics | An account and an SDK. Android vitals in Play Console works without one |
| Seasonal events | A calendar and new content, or a server |
| Urdu and Hindi | Translation, fonts and right-to-left layout |

# Older list: 2.1 request

| Severity | Requested | State in 2.0 | Work in 2.1 | Audit | Files |
|---|---|---|---|---|---|
| High | Realistic running without foot sliding | Missing | New gait clips for several speeds, foot speed measured in a test | A1-A3 | `build_characters.py`, `CharacterVisual.cs` |
| Medium | Natural jump, landing, slide, dodge, crash, recovery, victory | Basic poses | New clips | A4 | same |
| High | Protection against double clicks | Incomplete | Fix and test | S1 | `ShopView.cs` |
| Medium | Protection against invalid ids | Missing | Fix and test | S2 | `EconomyService.cs` |
| Medium | Unlock conditions per item | Missing | Level requirement | S3 | `ShopItem.cs` |
| Medium | Special cosmetics, unequip | Missing | Swimming companions that can be taken off | S4 | new `CompanionData.cs` |
| Medium | Run history and player statistics | Stored, not shown | New screen | P1 | `ProgressViews.cs` |
| Medium | Varied, lively interface | One look | Colours follow the world, daily pick, hero reactions, next goal | U1-U3 | `UI/*` |
| Low | Interfaces for interstitials and leaderboards | Missing | Added, disconnected | C1 | `OnlineServices.cs` |

Already complete in 2.0 and kept: coin wallet and ledger, atomic purchases, persistent ownership, six requested characters, four worlds, daily and weekly missions, achievements, daily rewards, levels, upgrades, save migration, pause and resume.

Not planned, because it needs the owner's accounts or decisions: live advertisements, Google Play Billing, cloud save, online leaderboards, analytics, release signing.

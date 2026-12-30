# Systems map

`GameManager` creates every system and ticks them in one order. Systems report through C# events; the interface only calls public methods of `GameManager`, `EconomyService` and `MissionManager`.

| System | File in `Assets/_Game/Scripts` | 1.0 to 2.0 |
|---|---|---|
| State and run flow | `Core/GameManager.cs` | Extended |
| Movement, collisions, input, camera | `Player/*` | Kept, small additions |
| Track, fairness, worlds | `World/PatternGenerator`, `TrackSpawner`, `ThemeDirector` | Generator kept, rest extended |
| Sea life | `World/AmbientLife`, `Creature` | New |
| Power-ups | `Collectibles/PowerUpManager` | Extended |
| Storage | `Persistence/*` | New, replaces `SaveSystem` |
| Purchases, equipment, daily reward | `Core/EconomyService` | New, replaces `ShopManager` |
| Missions, achievements | `Core/MissionManager` | Rewritten |
| Definitions | `Data/*` and assets in `ScriptableObjects` | Extended |
| Interface | `UI/*` | Rewritten |
| Online services | `Services/OnlineServices.cs` | New interfaces only, nothing connected |
| Scene, prefabs, data | `Editor/GameSceneBuilder` | Extended |

Data flow of a purchase: `ShopView` > `EconomyService.Buy` > `PlayerStore.Write` (one SQLite transaction: wallet, ledger, item) > cache refresh > `Changed` event > interface.

# Audit report

State audited: commit b0b3b54 (version 2.0.0), 30 December 2026, before any change of the 2.1 upgrade.
`Docs/PROJECT_AUDIT.md` is the older audit of version 1.0. `ShopManager` and `SaveSystem`, named in the request, were already replaced by `EconomyService` and `PlayerStore` in version 2.0.

## Baseline
| Check | Result |
|---|---|
| Compilation | No errors, no warnings from project code |
| EditMode tests | 51 of 51 passed |
| PlayMode tests | 7 of 7 passed (bot: six tracks of 2,200 m) |
| Missing references | None (`ProjectValidator`) |
| Phone | Version 2.0.0 installs on an Infinix X6853. It had not been started there |

## Findings
Severity: **High** hurts the player or the data, **Medium** is clearly noticeable, **Low** is polish or housekeeping.

| # | Severity | Finding | Evidence | Files |
|---|---|---|---|---|
| A1 | High | The run cycle is two sine curves per joint, not a gait. There is no heel strike, push-off or weight transfer | `run(p)` sets thigh and shin from `sin(a)`; 70% of the cycle is airborne | `Tools/Blender/build_characters.py`, `Art/Characters/CR_Animations.fbx` |
| A2 | High | Feet slide | Measured on the clip: a foot on the ground moves 5.8 to 6.6 m/s, but the clip is played as if it covered 8.5 m/s. Playback is also capped at 2.4x, reached at 20.4 m/s, while the game reaches 26 m/s | `Player/CharacterVisual.cs`, same clip |
| A3 | Medium | One run clip for 11 to 26 m/s, so fast running is slow running played faster | `Runner.controller` has one Run state | `Editor/GameSceneBuilder.cs` |
| A4 | Medium | Jump, land, dodge and stumble all start from one fixed pose, so the legs jump to it from any phase of the run | `R0` is the first key of these clips | `build_characters.py` |
| A5 | Low | Root motion is off on every character and the motor owns the position. This is correct and stays | `applyRootMotion = false` | `GameSceneBuilder.cs`, `PlayerMotor.cs` |
| S1 | High | A second press on the confirm button while the dialog fades repeats the purchase. Owned items are refused, but supplies and upgrades are charged twice | `DialogView`: the action stays set after the first press | `UI/ShopView.cs` |
| S2 | Medium | The economy accepts an item object that is not in the catalogue | `EconomyService.Buy` never looks the id up | `Core/EconomyService.cs` |
| S3 | Medium | Items have no unlock conditions, only worlds have | `ShopItem` has no such field | `Data/ShopItem.cs` |
| S4 | Medium | No special cosmetics beyond outfits and trails, and nothing can be taken off | Six tabs in `ShopView` | `UI/ShopView.cs` |
| U1 | Medium | The interface always has the same blue look, whatever world is selected | Fixed colours | `UI/UITheme.cs` |
| U2 | Medium | The menu hero stands still and does not react to a tap | `CharacterVisual.OnIdle` | `Player/CharacterVisual.cs` |
| U3 | Low | The result screen does not point to a next goal | `ShowSummary` | `UI/UIManager.cs` |
| P1 | Medium | Runs are stored, but no screen shows them. Statistics are four lines | `RunHistory` is only written | `UI/ProgressViews.cs` |
| P2 | Low | `RunHistory` and `Transactions` grow without limit | No clean-up | `Persistence/PlayerStore.cs` |
| T1 | High | `Build Game Scene` overwrites the scene, prefabs and data assets without asking | `BuildAll` | `Editor/GameSceneBuilder.cs` |
| C1 | Low | No interfaces for interstitial advertisements and leaderboards | `OnlineServices` | `Services/OnlineServices.cs` |
| C2 | High for release | No release keystore. Bundles are signed with the debug key and Google Play refuses them | `androidUseCustomKeystore: 0` | Project settings; only the owner can do this |
| C3 | Medium | Frame rate, memory and storage of 2.0 are not verified on a phone | No record | `Docs/IMPLEMENTATION_REPORT.md` |
| M1 | Low | Music and sounds were never judged by ear | No record | `Audio/` |

## Scenes, prefabs and assets
* One scene, `CoralRush.unity`. Scene, prefabs, materials and data assets come from `GameSceneBuilder`; git shows no manual edit in them, so running the builder loses nothing today.
* Twelve characters share one skeleton of 17 bones and 14 clips (Generic rigs, no Avatar retargeting needed). A better clip therefore improves all of them.
* No third-party art. Fonts: Inter and Liberation Sans, both OFL.

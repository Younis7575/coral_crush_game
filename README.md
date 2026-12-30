# Coral Rush

A 3D underwater endless runner for **Android**, built with Unity and URP. All models, animations, sounds, music, icons and shaders were made for this project. The font is Inter (SIL Open Font License).

| | |
|---|---|
| Unity | 6000.3.31f1 with Android Build Support |
| Packages | URP 17.3.0, Input System 1.17.0, uGUI 2.0.0 (TextMeshPro), Test Framework 1.6.0 |
| Target | Android 8.0 (API 26) and newer, ARM64, portrait, IL2CPP, Vulkan with OpenGL ES 3 fallback |
| Scene | `Assets/_Game/Scenes/CoralRush.unity` |

![Worlds](Docs/Previews/worlds.png)

![Ocean Current, Shark Hunt, bubbles, crystals and My Reef](Docs/Previews/moments.png)

## Play

Open the folder from Unity Hub, open the scene, set the Game view to a portrait size (for example 1080x2400) and press Play.

| Action | Phone | Keyboard |
|---|---|---|
| Change lane | Swipe left / right | A, D or arrow keys |
| Jump | Swipe up | W, Up or Space |
| Slide (fast fall in the air) | Swipe down | S or Down |
| Hoverboard | Double tap or the board button | H or E |
| Pause / back | Pause button or Back | Esc |

Sections of the run: the Ocean Current (swim up and down through rings) and the Shark Hunt (leave the red lanes). Close calls, rings and coin streaks fill the Ocean Rush bar.

## Architecture

`GameManager` is the composition root: it owns the state (Menu, Running, Paused, Crashed, GameOver) and ticks the systems in a fixed order. Systems talk through C# events. There are no singletons and no `Find` calls in game code.

| Folder in `Assets/_Game/Scripts` | Contents |
|---|---|
| `Core` | GameManager, EconomyService, MissionManager, ScoreManager, SpeedManager, ObjectPool, VfxManager, QualityManager, Haptics |
| `Persistence` | SQLite access, migrations, backup, `PlayerStore` (all player data) |
| `Player` | InputReader, PlayerMotor (pure movement rules), PlayerController, CollisionHandler, CharacterVisual, CompanionSwimmer, CameraRig |
| `World` | PatternGenerator (always leaves a fair route), TrackSpawner, ObstacleField, Obstacle, ThemeDirector, AmbientLife |
| `Collectibles`, `Chaser`, `Audio`, `UI` | Coins, gems and power-ups, chasing shark, sound, all screens |
| `Data` | ScriptableObject definitions |
| `Services` | Interfaces for ads, purchases, leaderboards, analytics, crash reports and cloud save. Not connected |
| `Editor` | GameSceneBuilder, ProjectValidator, BuildTools |

Collisions use a small custom volume field instead of physics, so results do not depend on frame rate. Track pieces, obstacles, coins and pickups are pooled.

Tuning lives in `Assets/_Game/ScriptableObjects`: `GameplayConfig` (speed, jump, spacing), `EconomyConfig` (rewards, levels), `Character_*`, `Skin_*`, `Trail_*`, `Board_*`, `Pal_*`, `Item_*`, `Bundle_*`, `Upgrade_*`, `Goal_*` (missions and achievements), `World_*` and `GameCatalog`.

> **Important:** the menu item **Coral Rush > Build Game Scene** regenerates the scene, prefabs and data assets, and overwrites manual edits to them, except `GameplayConfig` and `EconomyConfig`. After hand editing, either stop using that menu item or make the change in `GameSceneBuilder.cs`.

## Replace a character (FBX or GLB)

1. Import the model. Unity reads FBX directly; convert GLB to FBX in Blender, or add a glTF importer package.
2. In the model's **Rig** tab choose Generic, or Humanoid if its clips are Humanoid.
3. Create a prefab: an empty root with `CharacterVisual`, and the model as a child, facing +Z with feet at y = 0 and about 1.6 m tall.
4. Put the `Animator` on the object the clip paths start from (for the included characters this is the `Rig` child).
5. Assign the Animator to `CharacterVisual`, and assign the prefab to a `Character_*` asset.

Bones named `Chest`, `FootL`, `FootR` and `HandR` receive the jetpack, boots and magnet. Without them the gear follows the character root.

## Animator

`Assets/_Game/Animations/Runner.controller` has one state per clip. The states need these exact names; code crossfades between them, so no transitions are needed.

`Idle IdleLook Wave Run Jump JumpR Fall Land Slide Roll Stumble Crash Victory Hoverboard Jetpack Swim`

`Run`, `Land` and `Stumble` are blend trees over the float parameter `Speed` (metres per second). Each running clip covers one stride at the speed in its name (`Run8` to `Run32`), with the left foot landing at the start and the right foot halfway, so the feet stay planted at every speed. `Rate` only corrects speeds outside that range. The clips come from `Tools/Blender/motion.py`; `MotionTests` measures the foot sliding. To use other clips, create an Animator Override Controller.

## Worlds

Each `World_*` asset sets water, fog, sun, caustics, light rays, music, unlock level, six 40 m track segments, obstacles and sea life. The order is the `themes` array in `GameCatalog`; the length of each is `themeLength` in `GameplayConfig`. Colours of the models come from the palettes `Art/CR_World.png` and `Art/CR_World_Glow.png`.

The source of the art is in `Tools/` (Blender and Python scripts).

## Build for Android

* **Coral Rush > Build Android APK** writes `Builds/CoralRush.apk`, signed with a debug key, for testing on your own phone.
* **Coral Rush > Build Play Store Bundle (AAB)** writes `Builds/CoralRush.aab`. First create your own keystore in Project Settings > Player > Publishing Settings, and set your own package name (now `com.coralrush.runner`). Keep the keystore safe: updates need the same key.

Install over USB or wireless debugging:

```bash
adb install -r Builds/CoralRush.apk
```

## Tests

Window > General > Test Runner. EditMode covers rules, fairness, database, migration, recovery, economy, missions and missing references. PlayMode runs the real scene: button flow, every menu page, keyboard, power-ups, every character, a bot that runs six tracks, and allocations. Set the environment variable `CR_SHOTS` to a folder to also save screenshots.

## Known limitations

* Art and animation are stylised, low-poly and generated by script. They are not equal to the work of a professional art team.
* No online features: no ads, real money purchases, leaderboards or cloud save. The database is local and protected against damage, but not against a rooted phone.
* The interface is in English only.

## Documents

See `Docs/`: audit, systems map, plan, risks, report, database schema, asset licences, Android release guide and manual test checklist.

## Command line

`Tools/ci/build.sh EndlessRunner.EditorTools.BuildTools.BuildApk -buildTarget Android` builds the APK and `Tools/ci/test.sh A EditMode` or `Tools/ci/test.sh B PlayMode` runs the tests in a copy of the project. Tests are always silent.

# Implementation report, version 3.0.0

Version 3.0 answers the design audit made after 2.1: the game looked good but had no idea of its own. The older reports are in the git history.

## What changed

| Audit finding | Answer in 3.0 | Main files |
|---|---|---|
| No identity of its own | **Ocean Current**: the runner is lifted off the road and swims at three depths through rings | `CurrentTunnel.cs`, `PlayerMotor.cs`, `TrackSpawner.cs` |
| Weak shark | **Shark Hunt**: red lanes announce each strike, then the shark charges through. Escaping pays a bonus | `SharkHunt.cs` |
| No reward for risk | Close calls, rings and coin streaks fill the **Ocean Rush** bar, which doubles the score for a few seconds | `FlowMeter.cs` |
| Worlds only looked different | One rule each: bubbles, falling pillars, crystals, lanterns | `TrackSpecial.cs`, `GameManager.cs` |
| Random obstacles | 14 hand-made patterns mixed into the generated track; a fair route always stays open | `PatternGenerator.cs` |
| No tutorial | Slows down and teaches each move once; can be repeated from Settings | `GameManager.cs`, `HudView.cs` |
| Repeating scenery | Six track pieces per world instead of three, baked shading, surface grain, detailed road | `build_world.py`, `CRWorld.shader` |
| Obstacles hard to see in dark worlds | Bright rim on obstacles | `CRWorld.shader` |
| Heroes were only costumes | A different perk for each of the 12 heroes | `GameTypes.cs`, `PowerUpManager.cs` |
| Short music loops | Arranged songs of 62 to 76 seconds, 13 new sounds | `make_audio.py` |
| No long goal | Pearls and **My Reef** with 12 chapters | `ReefView.cs`, `EconomyService.cs` |
| No way to share | Share button that opens the Android share menu | `ShareSheet.cs` |

The store listing, graphics, privacy policy, form answers and launch guide are in `StoreListing/`.

## Automated checks
Unity editor on macOS, 30 and 31 December 2026.

| Suite | Result |
|---|---|
| EditMode | 66 of 66 passed |
| PlayMode | 15 of 15 passed, plus the two screenshot runs |
| Bot | Six different tracks, 2,200 m each. In each it swam two perfect currents and escaped one hunt. Up to four pooled objects were added during a run, none in three of the six |
| Builds | APK 59 MB and AAB 53 MB built without errors, version 3.0.0 (4), target API 36. The AAB was not tested |

The bot has perfect reactions. It shows that every track can be survived, not that it is comfortable for a person.

## Phone
Infinix X6853, Android 16, sound off, one short run of 44 m on 31 December 2026.

* The update over 2.1 kept the best score, coins and gems.
* Menu, run, crash and result screen work. No exception in the log.
* 59.6 frames per second over about two seconds that cover the first metres and the result screen. This says nothing about long runs.
* 449 MB of memory (PSS) in use.
* The Ocean Current, Shark Hunt, world rules, My Reef and the share menu were tested only in the editor, not on the phone. The share menu exists only on Android, so it has not been tried at all.

## Not done or limited
* No real player has tested this version. Whether it is fun, too hard or too easy is not known. This is the most important open point before a launch.
* Music and sounds are synthesised and were not judged by ear.
* The art and animation are made by script. They are consistent, but below what a team of artists produces for the largest runners.
* During a boost above 40 m/s the feet slide.
* No advertisements, purchases with real money, leaderboards, cloud save, analytics or crash reports. Only interfaces exist, and no button offers them. The game therefore earns nothing yet.
* English only.
* The bundle is signed with the debug key. Google Play refuses it until the owner creates a release keystore.
* The save file is not protected against cheating on Android 8 to 10.
* One phone model is available for testing. Long runs, heat, slow phones and calls during a run are not checked.

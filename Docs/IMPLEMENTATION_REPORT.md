# Implementation report, version 2.1.0

The audit is in `AUDIT_REPORT.md`, the gaps in `MISSING_FEATURES.md`, the stages in `IMPLEMENTATION_PLAN.md`.

## What changed
**Animation.** The run was rebuilt. Seven running clips, from 8 to 32 m/s, place each foot with inverse kinematics, roll from heel to toe, move the hips and turn the shoulders against them. The game blends between them by the real speed. Landing and stumbling are full strides, so they flow back into the run. Jump (both legs), slide, roll, crash, victory and standing are new, and the runner now looks around, waves and cheers in the menu. All twelve characters use the same clips.

| Foot speed error while a foot is on the ground (median) | 11 m/s | 18 m/s | 26 m/s |
|---|---|---|---|
| Version 2.1 | 0.2 m/s | 0.6 m/s | 0.6 m/s |

Version 2.0 kept its feet moving at about 6 m/s where the clip needed 8.5 m/s, and stopped speeding up at 20.4 m/s. That was measured on the clip in Blender, so the two sets of numbers are not measured in exactly the same way.

**Shop.** Seven pals that swim beside the runner and can be taken off. Level requirements for ten items; anything already owned stays usable. Unknown or altered items are refused. A second press on the confirm button no longer buys twice.

**Interface.** Its colours follow the selected world. The menu shows a different item each day at its normal price. The runner reacts to taps. The result screen names one next goal. Cards appear one after another.

**Progression.** Run history with a chart, lifetime statistics and collection progress. The database keeps its size.

**Release preparation.** Interfaces for interstitial advertisements and leaderboards, not connected. The scene builder asks before it overwrites. Build and test scripts in `Tools/ci`. Tests are silent.

## Automated checks
Run in the Unity editor on macOS, 30 December 2026.

| Suite | Result |
|---|---|
| EditMode | 57 of 57 passed |
| PlayMode | 11 of 11 passed, plus the screenshot run |
| Bot | Six different tracks, 2,200 m each, without a crash |
| Builds | APK 52 MB and AAB 48 MB built without errors, version 2.1.0 (3). The APK was installed, the AAB was not tested |

## Phone
Infinix X6853, Android 16, sound off, one short run of 44 m on 30 December 2026.

* The update over 2.0 kept the best score, coins and gems, so the database and its migration work with the SQLite of Android.
* Menu, run, crash and result screen work. No exception in the log.
* 59 frames per second over about two seconds that cover the first metres and the result screen. This is too short to say anything about long runs.
* 428 MB of memory (PSS) in use.

## Not done or limited
* On the phone only one short run was made. Long runs, heat, the shop, other worlds, pause and resume through a call, and sound are not checked there.
* The save file lies in the app folder of the shared storage. Android 11 and newer hide it from other apps. On Android 8 to 10 an app with storage permission could read or change it, so scores and coins are not protected against cheating.
* The animation is made by script, not motion capture. It is natural for a stylised character but not equal to recorded human movement. The transition from slide or jump into the run is a short blend, not a planted step. During a boost above 40 m/s the feet slide.
* Items have one short description and a picture; there is no second, longer text.
* Pals reuse the sea life of the game. No hats or other wearable extras exist.
* The world models were not changed in this version.
* Advertisements, purchases with real money, leaderboards, analytics, crash reports and cloud save are interfaces only. No button offers them.
* The bundle is signed with the debug key. Google Play refuses it until the owner creates a release keystore.
* Music and sounds are synthesised and were not judged by ear.
* The interface is in English only. One phone model is available for testing.

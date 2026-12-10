# Assignment 11 — Data and Saves

## Existing game and scope
Sakura is a 2D platform game with movement, jumping, shooting, patrol enemies, falling hazards, hearts and a final boss. The existing campaign is MainMenu -> Level1 -> Level2 -> BossFight. These scenes, art, mobile controls and win/lose panels are reused. The separate Assignment10 trial and old assignment scene are not campaign levels and are not included in this build.

## Level data
Three LevelData ScriptableObjects are saved in Assets/Assignment11/Data:
- Level1Data.asset -> Level1
- Level2Data.asset -> Level2
- Level3Data.asset -> BossFight

Each gameplay scene has an Assignment11 - Level and Saves GameObject with a LevelContext component and a direct asset reference. Its early Awake selects the data before actors initialize. Typed LevelBalance.Apply methods read that asset in actor Awake, including newly spawned projectiles and hazards. Data includes player movement, jump, health, invulnerability, shooting, enemy health and movement, damage, score rewards, hazard timing and boss attacks. Geometry, input thresholds, animation visuals and UI sizes remain technical or presentation settings.

The first level has one-hit enemies moving at 1.5 units/second. The second has two-hit enemies moving at 2 units/second. The final level reuses the existing eight-health boss with a faster second attack phase. Hazard intervals are 3, 2.5 and 2 seconds where a spawner is present. Player jump and movement are retained to preserve platform reachability. No extra combat mechanics are introduced. Inactive legacy scenes retain their serialized values when no LevelContext is present.

The old Enemy.TakeDamage implementation discarded the supplied damage and always used one. It now respects configured bullet damage.

## JSON progress
SaveSystem uses JsonUtility and stores sakura-progress.json under Application.persistentDataPath. Schema version 1 stores highest unlocked level, current level, three completed flags, three best scores and master volume. Indices are zero-based. PlayerPrefs is not used.

The existing company/product identity is retained. On this Windows installation the production file is:
C:/Users/Дария/AppData/LocalLow/DefaultCompany/My project (2)/sakura-progress.json

Missing, empty, malformed, incomplete, incompatible and inconsistent data recover to defaults. Defaults unlock only Level 1, clear completed flags and scores, and use full volume. Validation rejects invalid array lengths, negative scores, impossible progression and invalid volume. Writes use a temporary file and atomic replacement. Storage exceptions are caught and reported; gameplay can continue in memory.

## Automatic saving
Saving occurs on successful level completion, changing volume, in-game pause, application pause, loss of focus and quit. Choosing a level also saves the current level. Failed attempts do not unlock levels. Best scores never decrease. The normal Play button resumes the saved current unlocked level.

## Interface and reset
The existing MainMenu canvas and card are reused. Existing gameplay HUD and controls remain intact. Level Select, Settings and Reset Confirmation panels are saved in the scene, with serialized references and persistent button listeners. Buttons use soft pink, panels pale pink, and text dark rose. One master-volume slider controls existing audio through AudioListener.volume. The existing SafeArea component now uses the Game View dimensions on desktop and valid device safe bounds on mobile; visual testing found and corrected an off-screen desktop menu.

Reset Progress opens an in-game confirmation. Cancel only closes the panel. Yes, Reset restores progression, best scores and volume, writes JSON and immediately refreshes menu controls. Reset is available from the main menu settings, so no active level needs to be interrupted.

## Verification and limitations
The automated Unity Play Mode harness uses an isolated Assignment11Tests/progress.json file. It checks missing and corrupt files, validation, settings, reset/cancel, locked levels, each scene's LevelData, a changed data value, movement, spawned bullets, pause/focus saves and existing portal/boss completion paths. Combat victories are simulated through the actual damage/completion code; this is not a claim of a full manual playthrough.
See Logs/Assignment11-tests.txt and Logs/Assignment11-restart.txt for observed results.

## Android and video
The four campaign scenes are enabled in build settings. Tools > Sakura > Build Assignment 11 APK builds Builds/Android/Sakura-Assignment11.apk once Android Build Support, SDK/NDK Tools and OpenJDK are installed for Unity 6000.6.2f1. This installation currently lacks Android Build Support, so no APK is claimed.
A screen-recording checklist is provided in DEMONSTRATION.md. No video is claimed unless a recording is supplied separately.


### Assignment 12 — Sound Pass (24–25 November 2026)
- Request: integrate mixer buses, sound events, enemy warnings, two music loops, pause snapshots and saved volume controls into the existing Sakura project.
- Found: normal enemies and boss contact damage had no preparation; added a 0.45-second warning and a contact recheck, and connected the existing Assignment 10 preparation states.
- Corrected: repeated Play Mode testing exposed an unreliable Master slider callback; all three sliders now use explicit enable/disable listener binding, with the former persistent Master callback removed.
- Corrected: audio fields must be optional when reading old saves; invalid/missing audio values now default without resetting valid progress. Final Play Mode suite passed 37 assertions; a separate Unity process verified persisted settings and score.
- Review required from the student: listen to the original synthesized audio, test on a physical phone and record the English defense. The first APK attempt failed because Android Tools rejected the Cyrillic project path; the short-path retry reached Gradle but failed with a loopback connection error and also reported missing Player scripts. No working APK is claimed.

### Assignment 13 — Juice Pass (30 November 2026)
- Request: add the assignment's juice pass to the existing Sakura campaign; preserve existing art, controls and earlier work. Student review of these decisions is still required.
- Chosen: six short particle events, a 12-system bounded pool, a shared Sprite Unlit Shader Graph flash material, subtle URP Volume, strong-hit shake and 0.05-second hit stop.
- Corrected: Unity compilation rejected a plain AnimationCurve for particle size; used MinMaxCurve. Delayed the old invulnerability blink by 0.1 seconds so it does not immediately hide the flash; clamped the FPS display to Game View bounds on desktop.
- Corrected: GameManager explicitly cancels owned hit stop before changing timeScale; 21 Editor Play Mode checks passed, including pause, victory, material restore and pool stress. Shader import reported zero errors.
- Pending real evidence: iPhone performance, connected Profiler capture and the student's narrated MP4. APK building is left to the student at her request; no phone results, video, commits or upload are claimed.

### Unity Remote iPhone input repair (30 November 2026)
- Diagnosed Input System 1.20.1 looking up UnityEditor.Remote.GenericRemote in UnityEditor.CoreModule, while Unity 6000.6.2f1 exposes it in UnityEditor.GenericRemoteModule; the original lookup silently registered no input callback.
- Added editor-only SakuraRemoteCompatibility: registers the package's own message parser through the actual module only when the original lookup fails, and unregisters on assembly reload/quit. No player input or build settings changed.
- Editor compilation and handler registration confirmed in Logs/Editor.log. End-to-end iPhone touch verification requires reconnecting Unity Remote after the editor restart; not yet confirmed.

### Mobile control comfort (30 November 2026)
- Student confirmed Unity Remote touch now works; requested more distance from iPhone screen cutouts and easier movement left.
- Fixed joystick math: saved pad pivot is bottom-left, so raw local X was positive across the pad. Subtract rect.center.x and use the handle travel radius, with a small symmetric dead zone. Track the owning pointer so another finger cannot reset movement; disable the drag threshold for responsive dragging.
- SafeArea now preserves valid hardware/simulator safe bounds and adds minimum comfort margins; wide landscape screens reserve 14% of screen height on each side even when Remote reports a full viewport. World rendering is unchanged.
- Passed 15 centre/left/right/pivot/safe-area checks; inspected the landscape notch simulator. Physical comfort on the student's iPhone remains for her to verify. Backups: Backups/MobileComfort-before.

### Mobile performance preparation (3 December 2026)
- Request: optimize Sakura for at least 30 FPS on a phone. No actual installed-device benchmark was supplied; Remote's FPS is not a phone measurement.
- Added a device-only 60 FPS target and runtime URP clone: render scale targets approximately 900 pixels on the short side, bounded between 0.5 and 0.85; overlay UI and touch coordinates remain native. Saved pipeline assets are not modified.
- Mobile Bloom retains intensity/threshold but uses quarter-resolution filtering and four iterations. Mobile bursts emit about 30% fewer particles with a cap of 24 per pooled system. All six events and required effects remain enabled.
- Cached the FPS GUI style/label and hit-flash material to avoid repeated allocations/resource lookups. Verify a fresh native build on the phone with FX ON; 30+ FPS is a target, not a measured or guaranteed result.

### Assignment 14–15 — Release Sprint (10 December 2026)
- Asked the agent to prepare ads, a signed build, pooling and kz/ru/en for store release. Student review and rewording of these lines is still required.
- Ads: only Google sample unit IDs. The rewarded x2 score is applied inside the user-earned-reward callback, not on close; interstitial only on CONTINUE between levels with a 180 s gap; banner only in MainMenu. AdMob plugin not yet installed, so a labelled simulated test ad runs the same rules until SAKURA_ADMOB is detected.
- Corrected: the victory-panel ad button first checked CanDoubleScore before the level was won and showed "doubled" at start; now it checks only whether the reward was used.
- Pooling: bullets and boss projectiles go through ObjectPool; Bullet state (collider, Rigidbody2D, Animator, lifetime) is reset in OnEnable. Removed per-shot editor file logging and CircleCastAll allocations, which would hide the GC Alloc difference in the Profiler.
- Fonts: Oswald has no Cyrillic (checked the glyph table); Roboto Bold has ә ғ қ ң ө ұ ү һ і, added as a runtime TMP fallback. Keystore kept outside the repo, *.keystore/*.jks ignored; passwords typed only in Publishing Settings.
- Verified: runtime and editor scripts compile with Unity's Roslyn against the project references. Not verified: Play Mode, phones, real AdMob SDK, AAB build, Profiler, store screenshots.
- Play test (Tools > Sakura > Release > 4): 40/40 checks passed at 1920x1080 and at 2796x1290 — languages, glyphs, banner only in menu, reward only after the callback, interstitial gap, pooling. Uses a test save file.
- Corrected after reviewing the screenshots: the language bar was off-screen (Screen.safeArea not ready at scene load) — now inside a SafeArea container; ПРЫЖОК broke letter by letter — one-word labels now shrink instead of wrapping; the ad button hung below the victory box — the three buttons are now laid out inside it.

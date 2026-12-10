# Assignment 13 — Sakura Juice Pass

## Implemented

- Six particle events: accepted damage, heart pickup, death, landing, victory, shooting. Short pink bursts; hearts use green and landing uses muted dust.
- `Assets/Assignment13/SakuraHitFlash.shadergraph`: URP Sprite Unlit Shader Graph. Sprite texture alpha preserves the silhouette; warm white Base Color creates a brief hit flash. `SakuraHitFlash` swaps shared materials for 0.09 real-time seconds and restores the original. No per-hit material creation.
- `Assets/Resources/SakuraJuiceVolume.asset`: Bloom threshold 1.1 / intensity 0.18, contrast 4, saturation 3, vignette 0.12. Runtime enables post-processing on the main camera.
- Player and boss damage: 0.05-second hit stop and small 0.14-second screen shake. Ordinary enemy hits use particles and flash.
- A pool of 12 particle systems, each capped at 32 particles. Busy pools drop extra bursts rather than allocating more systems.
- Bottom-centre FPS / FX button toggles the entire pass; F8 does the same on desktop. Counter measures actual rendered frames over roughly half a second. Desktop readings are not phone performance evidence.

## Script map

`PlayerHealth`, `Enemy`, `BossController`, `HeartPickup`, `PlayerMovement`, `GameManager`
→ `SakuraJuice.Play(event, position, optional sprite, strong)`
→ pooled particles; hit flash; strong-hit time stop and shake.

`SakuraHitFlash` → shared Shader Graph material → original material after 0.09 seconds.

`SakuraJuice` → global URP Volume and FPS/FX control.

`CameraFollow` removes its last shake offset before following, clamps the normal camera position, then adds the current shake offset. This prevents camera drift.

`GameManager` calls `CancelHitStop()` before taking ownership of time for pause, resume, finish, restart or scene changes. The effect also restores its owned stop on disable, loss of focus and application pause.

The sceneLoaded bootstrap adds the service to Level1, Level2 and BossFight; no manual scene wiring is required. Assets are created by `Tools > Sakura > Assignment 13 > Prepare Juice Assets`.

## Verification performed

Unity Editor Play Mode: **21 checks passed**, including real player/boss damage, flash material restoration, pause during hit stop, victory during hit stop, FX off, particle emission for all six event types, a burst stress check and scene recreation. See `Logs/Assignment13-tests.txt`. Tests use a separate save file under `Logs/Assignment13TestSave`.

Shader import: **0 shader errors**, see `Logs/Assignment13-import.txt`. Normal boss gameplay and the clickable FX ON/OFF display were inspected in Game View. This is not a full campaign playthrough or an iPhone test.

Run checks again with `Tools > Sakura > Assignment 13 > Run Play Mode Checks` while out of Play Mode.

## Still required from the student

- Review and understand the implementation and DECISIONS.md. Commit the changes to your repository and use the real repository URL in the submission. No commits or uploads are claimed by this report.
- Record actual gameplay on your iPhone. The assignment allows iPhone users to supply a short phone recording instead of an APK. An APK is an Android package and does not run on iPhone.
- Capture a real phone screenshot showing at least 30 FPS with FX ON during active gameplay, and a Profiler screenshot connected to the phone during a busy moment. Neither has been recorded here.
- Record a 2–3 minute MP4 with your own English narration, including the before/after comparison, five events, Shader Graph and script map. Do not substitute desktop FPS for phone FPS.

## Suggested video, 2–3 minutes

0:00–0:25 — Restart the same level and record the same action twice: once with FX OFF, once with FX ON. Edit these clips side by side. Keep the same camera, enemy and action as closely as possible.

0:25–1:10 — Show landing dust, shooting, hitting an enemy, a heart pickup, a death and victory. Explain that effects are short and do not cover controls.

1:10–1:35 — Open SakuraHitFlash.shadergraph and explain sprite alpha and warm white Base Color. Show the flash in gameplay.

1:35–2:10 — Explain the script map above and why pause cancels hit stop before setting timeScale.

2:10–2:45 — Show the actual phone FPS and connected Profiler evidence. Describe the fixed pool and the measurements you really observed.

Suggested narration to adapt after testing: “I added six feedback events to Sakura. Gameplay scripts send events to one scene service. It reuses twelve particle systems. The hit flash uses a Shader Graph and shared materials. Strong hits stop gameplay for fifty milliseconds, measured with unscaled time. The game manager cancels the stop before applying pause or victory, so the effect cannot resume a paused game. The FX button lets me compare the same action before and after.”

## Files and backup

New implementation and checks are in `Assets/Assignment13`; supporting runtime materials and Volume are in `Assets/Resources`. Seven pre-edit scripts are backed up in `Backups/Assignment13-before`. Existing changes from earlier assignments were retained.

APK building is left to the student, as requested. An Android development-build command is available under `Tools > Sakura > Assignment 13 > Build Development APK`; it is not an iPhone build command.

## Mobile performance update — 3 December 2026

New native Android/iOS builds automatically use SakuraMobilePerformance: 60 FPS target, reduced world render scale (approximately 900 pixels on the short side, scale 0.5–0.85), lower-cost Bloom and smaller particle bursts. Overlay UI remains native-resolution. Editor/Remote intentionally does not activate this device profile. Rebuild the app to include these changes. There is no claim of measured 30+ FPS until a physical-device test has been completed with FX ON. Configuration checks are in Logs/MobilePerformance-checks.txt.

# Assignment 14–15 — Release Sprint (Sakura World)

Everything up to the Publish button. Code is in `Assets/Release/`, store material in `Store/`, privacy policy in `docs/`.

## What is in the project

| Part | Where | What it does |
|---|---|---|
| A · Ads | `Assets/Release/SakuraAds.cs` | Google **test** IDs only. Rewarded = "AD: x2 SCORE" button on the Level Complete / Victory panel; score is doubled and saved **only in the user-earned-reward callback**. Interstitial only when pressing CONTINUE between levels, ≥ 180 s apart (clock starts at launch). Banner only in MainMenu, hidden in levels. Without the AdMob plugin a labelled *simulated* test ad runs the same rules (Editor testing). |
| A · Privacy | `docs/privacy-policy.html` | kz/ru/en policy. Public URL after GitHub Pages is on: `https://daria-andr.github.io/Sakura-2d-game/privacy-policy.html`. Also opened by the PRIVACY button in the menu. |
| B · Pooling | `Assets/Release/SakuraPool.cs`, `Bullet.cs`, `BossProjectile.cs` | `UnityEngine.Pool.ObjectPool` per prefab; bullets (prewarm 8) and boss projectiles (prewarm 4) are released, not destroyed. Bullets also use a non-allocating CircleCast. |
| B · Build | `Assets/Release/Editor/SakuraReleaseBuild.cs` | Menu **Tools › Sakura › Release**: 1) settings (IL2CPP, ARM64, AAB, `com.sakuraworld.adventure`, 1.0.0), 2) signed AAB (+1 version code each time), 3) signed APK for phones. Refuses to build if the keystore is missing or inside the project. Output: `Builds/Release/`. |
| C · Languages | `Assets/Release/SakuraLocalization.cs` | Whole UI in Kazakh / Russian / English. Language bar ҚАЗ · РУС · ENG in the top-right of the main menu, saved in the progress JSON. Roboto Bold (has ә ғ қ ң ө ұ ү һ і) is added as a TMP fallback font, because Oswald has no Cyrillic. |
| C · Store | `Store/store-listing.html`, `Store/graphics/` | Name ≤ 30, short ≤ 80, full description in 3 languages with live character counters; icon 512 × 512, feature graphic 1024 × 500; store settings (category, data safety, rating). |

## What you still must do yourself (cannot be faked)

1. **Open Unity** and let it compile. Play MainMenu → switch ҚАЗ/РУС/ENG → check no text overflows (the long title "САКУРА ӘЛЕМІНДЕГІ ОҚИҒА" especially) and the language bar does not cover menu buttons. Finish Level 1 → press "AD: x2 SCORE" → wait for the reward → CONTINUE.
2. **Install the Google Mobile Ads Unity plugin** (Window › Package Manager › + › *Add package by name* after adding the OpenUPM scoped registry for `com.google.ads.mobile`, or import the `.unitypackage` from github.com/googleads/googleads-mobile-unity/releases). Then *Assets › Google Mobile Ads › Settings* → Android App ID = `ca-app-pub-3940256099942544~3347511713` (test). `SAKURA_ADMOB` switches on automatically and real test ads replace the simulation.
3. **Create the keystore outside the repo** (you choose and type the passwords):
   ```powershell
   New-Item -ItemType Directory -Force C:\sakura-keys
   ```
   ```powershell
   & "C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK\bin\keytool.exe" -genkeypair -v -keystore C:\sakura-keys\sakura-release.keystore -alias sakura -keyalg RSA -keysize 2048 -validity 10000
   ```
   Back it up (USB / cloud drive). Lose it = you can never update the app.
4. In Unity: **Tools › Sakura › Release › 1**, then type both passwords in *Player Settings › Android › Publishing Settings*, then **2 (AAB)** and **3 (APK)**.
5. **Profiler proof:** connect a phone build (Development Build + Autoconnect Profiler), shoot for 20 s. Screenshot *CPU › GC Alloc* **before** (checkout the commit before pooling) and **after**.
6. **Two phones:** install the APK on yours and a friend's, record a short clip on each with the FPS counter (FX ON).
7. **Screen recording of all three ads** (banner in menu, interstitial after 3+ minutes between levels, rewarded x2).
8. **Screenshots: done** — `Tools › Sakura › Release › 4` captures them; captioned sets in `Store/screenshots/googleplay/<lang>/` (1920×1080) and `Store/screenshots/appstore/<lang>/` (2796×1290); `Store/store-listing.pdf` is printed. Phone screenshots are still a nice extra.
9. **GitHub Pages:** repository Settings › Pages › Deploy from branch `main` / folder `/docs`. Check the privacy URL opens.
10. **DECISIONS.md** — rewrite the AI lines in your own words; **commit in steps** (not one dump); 2–3 min English video with script map.

## Script map (for the video)

```
MainMenu ── SakuraLocalization (language bar, PRIVACY) ──► SaveSystem.language
   │              ▲ T("...") used by ProgressMenu, SakuraVolumeSettings, GameManager HUD, VictoryPanelView
   │  SakuraAds: banner only while MainMenu is loaded
   ▼
Level scene ── PlayerMovement.Shoot ─► SakuraPool.Spawn(bullet) ─► Bullet hit/lifetime ─► SakuraPool.Release
            ── BossController.Attack ─► SakuraPool.Spawn(projectile)
GameManager.FinishLevel ─► SaveSystem.Complete ─► VictoryPanelView
   ├─ "AD: x2 SCORE" ─► SakuraAds.ShowRewarded ─► reward callback ─► score×2 ─► SaveSystem.Complete
   └─ CONTINUE ─► SakuraAds.ShowInterstitialBetweenLevels (≥180 s) ─► SaveSystem.PlayLevel(next)
```

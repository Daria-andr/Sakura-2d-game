#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Editor-only Release Sprint play test. Menu: Tools > Sakura > Release > Play test + store screenshots.
// Walks menu -> 3 languages -> Level1 -> rewarded ad -> Level2 -> interstitial -> BossFight -> menu,
// checks the rules of parts A/B/C, saves screenshots to Store/screenshots/raw/<tag>/ and a log to
// Logs/Release-playtest-<tag>.txt. Uses a test save file, so real progress is not touched.
public class SakuraPlaytest : MonoBehaviour
{
    public const string FlagKey = "SakuraPlaytest.Run";
    public const string TagKey = "SakuraPlaytest.Tag";

    readonly StringBuilder log = new StringBuilder();
    int passed, failed;
    string shotDir, tag;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Start_()
    {
        if (!EditorPrefs.GetBool(FlagKey, false)) return;
        EditorPrefs.SetBool(FlagKey, false);
        var go = new GameObject("SakuraPlaytest");
        DontDestroyOnLoad(go);
        go.AddComponent<SakuraPlaytest>();
    }

    void Check(bool ok, string what)
    {
        if (ok) passed++; else failed++;
        log.AppendLine((ok ? "PASS  " : "FAIL  ") + what);
    }

    IEnumerator Shot(string name)
    {
        yield return new WaitForEndOfFrame();
        string path = Path.Combine(shotDir, name + ".png");
        ScreenCapture.CaptureScreenshot(path);
        yield return null; yield return null;
        log.AppendLine("SHOT  " + name + ".png (" + Screen.width + "x" + Screen.height + ")");
    }

    static IEnumerator Wait(float seconds) { yield return new WaitForSecondsRealtime(seconds); }

    IEnumerator Load(string scene)
    {
        SceneManager.LoadScene(scene);
        yield return null; yield return null;
        yield return Wait(1.2f);
    }

    void CheckGlyphs(string context)
    {
        int missing = 0; var examples = new List<string>();
        foreach (var t in FindObjectsByType<TMP_Text>())
        {
            if (!t.isActiveAndEnabled || string.IsNullOrEmpty(t.text) || t.font == null) continue;
            if (!t.font.HasCharacters(t.text, out uint[] miss, true, true) && miss != null && miss.Length > 0)
            { missing++; if (examples.Count < 3) examples.Add("'" + t.text + "' missing " + string.Join("", System.Array.ConvertAll(miss, c => char.ConvertFromUtf32((int)c)))); }
        }
        Check(missing == 0, context + ": every visible label has all glyphs" + (missing > 0 ? " — " + string.Join("; ", examples) : ""));
    }

    void CheckOverflow(string context)
    {
        int over = 0; var examples = new List<string>();
        foreach (var t in FindObjectsByType<TMP_Text>())
        {
            if (!t.isActiveAndEnabled || string.IsNullOrEmpty(t.text)) continue;
            t.ForceMeshUpdate();
            if (t.isTextOverflowing || t.preferredWidth > t.rectTransform.rect.width + 2f && t.textWrappingMode == TextWrappingModes.NoWrap)
            { over++; if (examples.Count < 4) examples.Add("'" + t.text + "'"); }
        }
        Check(over == 0, context + ": no label overflows its box" + (over > 0 ? " — " + string.Join(", ", examples) : ""));
    }

    static object Field(object target, System.Type type, string name)
        => type.GetField(name, BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static)?.GetValue(target);
    static void SetStatic(System.Type type, string name, object value)
        => type.GetField(name, BindingFlags.NonPublic | BindingFlags.Static)?.SetValue(null, value);

    IEnumerator Start()
    {
        tag = Screen.width + "x" + Screen.height;
        shotDir = Path.GetFullPath("Store/screenshots/raw/" + tag);
        Directory.CreateDirectory(shotDir);
        Directory.CreateDirectory("Logs/ReleaseTest");
        log.AppendLine("Sakura Release Sprint play test — " + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm") + " — Game view " + Screen.width + "x" + Screen.height);

        // Isolated save file.
        SaveSystem.TestPath = Path.GetFullPath("Logs/ReleaseTest/progress.json");
        if (File.Exists(SaveSystem.TestPath)) File.Delete(SaveSystem.TestPath);
        SaveSystem.Reload();
        SakuraJuice.HideCounter = true;        // clean store screenshots
        SakuraAds.HideSimulatedBanner = true;

        // ---------- Main menu, three languages (part C) ----------
        yield return Load("MainMenu");
        var bar = GameObject.Find("LanguageBar");
        Check(bar != null && bar.GetComponentsInChildren<Button>().Length == 4, "Menu: language bar with ҚАЗ/РУС/ENG + PRIVACY");
        Check((bool)Field(SakuraAds.Instance, typeof(SakuraAds), "bannerVisible"), "Menu: banner visible in main menu (part A)");
        string[] langs = { "kk", "ru", "en" };
        foreach (var lang in langs)
        {
            SakuraLocalization.SetLanguage(lang);
            yield return Wait(0.6f);
            Check(SakuraLocalization.Language == lang && SaveSystem.Data.language == lang, "Menu: language " + lang + " applied and saved");
            CheckGlyphs("Menu " + lang);
            CheckOverflow("Menu " + lang);
            yield return Shot("01_menu_" + lang);
        }
        // Settings panel in Kazakh
        var progress = FindAnyObjectByType<ProgressMenu>();
        if (progress != null)
        {
            SakuraLocalization.SetLanguage("kk");
            progress.OpenLevels(); yield return Wait(0.5f);
            CheckGlyphs("Level select kk"); CheckOverflow("Level select kk");
            yield return Shot("02_levels_kk");
            progress.CloseLevels();
            progress.OpenSettings(); yield return Wait(0.5f);
            CheckGlyphs("Settings kk"); CheckOverflow("Settings kk");
            yield return Shot("03_settings_kk");
            progress.CloseSettings();
        }

        // ---------- Level 1 gameplay, pooling (part B) ----------
        SakuraLocalization.SetLanguage("en");
        yield return Load("Level1");
        Check(!(bool)Field(SakuraAds.Instance, typeof(SakuraAds), "bannerVisible"), "Level1: no banner during gameplay");
        var player = FindAnyObjectByType<PlayerMovement>();
        var health = player ? player.GetComponent<PlayerHealth>() : null;
        if (health) health.Heal(99);
        int createdBefore = SakuraPool.CreatedCount;
        for (int i = 0; i < 12 && player; i++)
        {
            player.MobileShoot();
            if (i == 4) StartCoroutine(Shot("04_level1_en"));
            yield return Wait(0.35f);
        }
        yield return Wait(1.5f);
        Check(player != null, "Level1: player found");
        Check(SakuraPool.CreatedCount - createdBefore <= 8 && SakuraPool.ReusedCount > 0,
              $"Level1: bullets pooled (created {SakuraPool.CreatedCount}, reused {SakuraPool.ReusedCount})");
        CheckGlyphs("Level1 en");

        // ---------- Victory + rewarded ad (part A) ----------
        var gm = GameManager.Instance;
        gm.EnemyKilled();
        gm.FinishLevel();
        yield return Wait(0.6f);
        var adButton = GameObject.Find("RewardedAdButton");
        Check(adButton != null && adButton.activeInHierarchy, "Level1: victory panel shows rewarded-ad button");
        yield return Shot("05_level1_complete_en");
        int scoreBefore = gm.Score;
        adButton?.GetComponent<Button>().onClick.Invoke();
        yield return Wait(1.0f);
        Check(!gm.RewardUsed, "Rewarded: no reward before the video is watched");
        yield return Shot("06_ad_rewarded");
        yield return Wait(2.6f);
        Check(gm.RewardUsed && gm.Score == scoreBefore * 2, $"Rewarded: reward callback doubled score {scoreBefore} -> {gm.Score}");
        Check(SaveSystem.Data.bestScores[0] == gm.Score, "Rewarded: doubled score saved");
        typeof(SakuraAds).GetMethod("Close", BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(SakuraAds.Instance, null);
        yield return Wait(0.4f);
        yield return Shot("07_score_doubled_en");

        // ---------- CONTINUE before 3 minutes: no interstitial ----------
        gm.ContinueGame();
        yield return Wait(0.3f);
        Check(System.Convert.ToInt32(Field(SakuraAds.Instance, typeof(SakuraAds), "showing")) == 0, "Interstitial: not shown before 3 minutes");
        yield return Wait(1.2f);
        Check(SceneManager.GetActiveScene().name == "Level2", "Continue: Level2 loaded");

        // ---------- Level 2 in Kazakh, then interstitial after the gap ----------
        SakuraLocalization.SetLanguage("kk");
        yield return Load("Level2");
        player = FindAnyObjectByType<PlayerMovement>();
        if (player) { player.MobileShoot(); yield return Wait(0.3f); player.MobileShoot(); }
        CheckGlyphs("Level2 kk"); CheckOverflow("Level2 kk");
        yield return Shot("08_level2_kk");
        gm = GameManager.Instance;
        gm.FinishLevel();
        yield return Wait(0.6f);
        CheckGlyphs("Level2 complete kk"); CheckOverflow("Level2 complete kk");
        yield return Shot("09_level2_complete_kk");
        SetStatic(typeof(SakuraAds), "lastInterstitialTime", Time.realtimeSinceStartup - 181f); // pretend 3 minutes passed
        gm.ContinueGame();
        yield return Wait(0.4f);
        Check(System.Convert.ToInt32(Field(SakuraAds.Instance, typeof(SakuraAds), "showing")) == 2, "Interstitial: shown between levels after 3 minutes");
        yield return Shot("10_ad_interstitial");
        Check(SceneManager.GetActiveScene().name == "Level2", "Interstitial: next level waits for the ad to close");
        typeof(SakuraAds).GetMethod("Close", BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(SakuraAds.Instance, null);
        yield return Wait(1.5f);
        Check(SceneManager.GetActiveScene().name == "BossFight", "Interstitial: BossFight loads after the ad");
        Check(SakuraAds.SecondsUntilInterstitialAllowed > 170f, "Interstitial: 3-minute timer restarted");

        // ---------- Boss fight in Russian, projectile pooling ----------
        SakuraLocalization.SetLanguage("ru");
        yield return Load("BossFight");
        player = FindAnyObjectByType<PlayerMovement>();
        health = player ? player.GetComponent<PlayerHealth>() : null;
        for (int i = 0; i < 14; i++)
        {
            if (health) health.Heal(99);
            if (player) player.MobileShoot();
            if (i == 7) StartCoroutine(Shot("11_boss_ru"));
            yield return Wait(0.4f);
        }
        CheckGlyphs("BossFight ru"); CheckOverflow("BossFight ru");
        // pause menu
        var bossGm = GameManager.Instance;
        bossGm.SetPaused(true); yield return Wait(0.4f);
        CheckGlyphs("Pause ru"); CheckOverflow("Pause ru");
        yield return Shot("12_pause_ru");
        bossGm.SetPaused(false);
        Check(SakuraPool.ReusedCount > 0, "BossFight: pooled objects reused (" + SakuraPool.ReusedCount + ")");

        // ---------- Back to menu: banner again ----------
        bossGm.BackToMenu();
        yield return Wait(1.2f);
        Check((bool)Field(SakuraAds.Instance, typeof(SakuraAds), "bannerVisible"), "Back in menu: banner visible again");
        Check(SakuraLocalization.Language == "ru", "Language kept after scene changes");

        SaveSystem.TestPath = null;
        SakuraJuice.HideCounter = false; SakuraAds.HideSimulatedBanner = false;
        log.AppendLine($"RESULT  {passed} passed, {failed} failed");
        File.WriteAllText("Logs/Release-playtest-" + tag + ".txt", log.ToString());
        Debug.Log("Sakura play test finished: " + passed + " passed, " + failed + " failed. See Logs/Release-playtest-" + tag + ".txt");
        yield return Wait(0.5f);
        EditorApplication.isPlaying = false;
    }
}
#endif

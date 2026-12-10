using System;
using UnityEngine;
using UnityEngine.SceneManagement;
#if SAKURA_ADMOB
using GoogleMobileAds.Api;
#endif

// Assignment 14-15, part A: AdMob with Google's TEST ad unit IDs only.
//  • Rewarded:     the bonus (x2 score) is given ONLY from the user-earned-reward callback.
//  • Interstitial: only between levels (Continue on the "Level complete" panel), at least 3 minutes apart.
//  • Banner:       only in the main menu; hidden as soon as a level scene loads.
// SAKURA_ADMOB is defined automatically (Editor/SakuraReleaseBuild.cs) once the Google Mobile Ads
// Unity plugin is installed. Without the plugin the same rules run with a clearly labelled
// simulated test ad, so the flow can still be tested in the Editor.
public class SakuraAds : MonoBehaviour
{
    // Google's public sample IDs for Android — safe for testing, never earn money.
    public const string TestAppId          = "ca-app-pub-3940256099942544~3347511713";
    public const string TestBannerId       = "ca-app-pub-3940256099942544/6300978111";
    public const string TestInterstitialId = "ca-app-pub-3940256099942544/1033173712";
    public const string TestRewardedId     = "ca-app-pub-3940256099942544/5224354917";

    public const float InterstitialGapSeconds = 180f; // at least 3 minutes between interstitials

    public static SakuraAds Instance { get; private set; }
    static float lastInterstitialTime;
    public static bool HideSimulatedBanner; // editor store screenshots only

    public static bool RewardedReady => Instance != null && Instance.IsRewardedLoaded();
    public static float SecondsUntilInterstitialAllowed =>
        Mathf.Max(0f, lastInterstitialTime + InterstitialGapSeconds - Time.realtimeSinceStartup);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Instance = null; lastInterstitialTime = 0f; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Create()
    {
        var go = new GameObject("SakuraAds");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<SakuraAds>();
    }

    void Awake()
    {
        // The game session starts the 3-minute clock, so the first interstitial never appears
        // right after the first level.
        lastInterstitialTime = Time.realtimeSinceStartup;
        SceneManager.sceneLoaded += OnSceneLoaded;
#if SAKURA_ADMOB
        MobileAds.RaiseAdEventsOnUnityMainThread = true;
        MobileAds.Initialize(_ => { LoadRewarded(); LoadInterstitial(); UpdateBanner(SceneManager.GetActiveScene().name); });
#endif
    }

    void OnDestroy() { SceneManager.sceneLoaded -= OnSceneLoaded; }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode) => UpdateBanner(scene.name);

    // ---------------- public API used by the game ----------------

    /// Shows a rewarded ad. onReward runs ONLY when the player earned the reward.
    public static void ShowRewarded(Action onReward, Action onClosed = null)
    {
        if (Instance == null) { onClosed?.Invoke(); return; }
        Instance.ShowRewardedInternal(onReward, onClosed);
    }

    /// Called when the player moves to the next level. Shows an interstitial only if
    /// 3+ minutes passed since the previous one; then continues with next().
    public static void ShowInterstitialBetweenLevels(Action next)
    {
        if (Instance == null || SecondsUntilInterstitialAllowed > 0f || !Instance.IsInterstitialLoaded())
        { next(); return; }
        lastInterstitialTime = Time.realtimeSinceStartup;
        Instance.ShowInterstitialInternal(next);
    }

    void Pause(bool paused) { AudioListener.pause = paused; }

#if SAKURA_ADMOB
    // ---------------- real Google Mobile Ads SDK ----------------
    RewardedAd rewarded;
    InterstitialAd interstitial;
    BannerView banner;

    bool IsRewardedLoaded() => rewarded != null && rewarded.CanShowAd();
    bool IsInterstitialLoaded() => interstitial != null && interstitial.CanShowAd();

    void LoadRewarded()
    {
        rewarded?.Destroy(); rewarded = null;
        RewardedAd.Load(TestRewardedId, new AdRequest(), (ad, error) =>
        {
            if (error != null || ad == null) { Debug.LogWarning("Sakura ads: rewarded failed to load: " + error); return; }
            rewarded = ad;
        });
    }

    void LoadInterstitial()
    {
        interstitial?.Destroy(); interstitial = null;
        InterstitialAd.Load(TestInterstitialId, new AdRequest(), (ad, error) =>
        {
            if (error != null || ad == null) { Debug.LogWarning("Sakura ads: interstitial failed to load: " + error); return; }
            interstitial = ad;
        });
    }

    void ShowRewardedInternal(Action onReward, Action onClosed)
    {
        if (!IsRewardedLoaded()) { LoadRewarded(); onClosed?.Invoke(); return; }
        var ad = rewarded;
        bool finished = false;
        void Finish() { if (finished) return; finished = true; Pause(false); onClosed?.Invoke(); LoadRewarded(); }
        ad.OnAdFullScreenContentClosed += Finish;
        ad.OnAdFullScreenContentFailed += _ => Finish();
        Pause(true);
        // The reward is granted ONLY here — in the user-earned-reward callback, never on close.
        ad.Show(reward => onReward?.Invoke());
    }

    void ShowInterstitialInternal(Action next)
    {
        var ad = interstitial;
        bool finished = false;
        void Finish() { if (finished) return; finished = true; Pause(false); LoadInterstitial(); next(); }
        ad.OnAdFullScreenContentClosed += Finish;
        ad.OnAdFullScreenContentFailed += _ => Finish();
        Pause(true);
        ad.Show();
    }

    void UpdateBanner(string sceneName)
    {
        if (sceneName == "MainMenu")
        {
            if (banner == null)
            {
                banner = new BannerView(TestBannerId, AdSize.Banner, AdPosition.Bottom);
                banner.LoadAd(new AdRequest());
            }
            banner.Show();
        }
        else banner?.Hide(); // never during gameplay
    }
#else
    // ---------------- simulated test ads (plugin not installed) ----------------
    enum Fake { None, Rewarded, Interstitial }
    Fake showing;
    float shownAt;
    bool earned;
    Action fakeReward, fakeClosed;
    bool bannerVisible;
    const float RewardSeconds = 3f;
    GUIStyle big, small, buttonStyle;

    bool IsRewardedLoaded() => true;
    bool IsInterstitialLoaded() => true;

    void ShowRewardedInternal(Action onReward, Action onClosed)
    { Open(Fake.Rewarded, onReward, onClosed); }

    void ShowInterstitialInternal(Action next)
    { Open(Fake.Interstitial, null, next); }

    void Open(Fake kind, Action reward, Action closed)
    {
        showing = kind; shownAt = Time.realtimeSinceStartup; earned = false;
        fakeReward = reward; fakeClosed = closed;
        Pause(true);
    }

    void UpdateBanner(string sceneName) { bannerVisible = sceneName == "MainMenu"; }

    void Update()
    {
        // Same rule as the SDK: the reward callback fires when the video is watched, not on close.
        if (showing == Fake.Rewarded && !earned && Time.realtimeSinceStartup - shownAt >= RewardSeconds)
        { earned = true; fakeReward?.Invoke(); }
    }

    void Close()
    {
        showing = Fake.None; Pause(false);
        var closed = fakeClosed; fakeClosed = null; fakeReward = null;
        closed?.Invoke();
    }

    void OnGUI()
    {
        if (big == null)
        {
            big = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = true };
            small = new GUIStyle(big) { fontStyle = FontStyle.Normal };
            buttonStyle = new GUIStyle(GUI.skin.button);
        }
        int unit = Mathf.Max(12, Screen.height / 30);
        big.fontSize = unit * 2; small.fontSize = unit; buttonStyle.fontSize = unit;
        GUI.depth = -1000;

        if (bannerVisible && showing == Fake.None && !HideSimulatedBanner)
        {
            float h = Mathf.Max(50f, Screen.height * 0.08f);
            var r = new Rect(Screen.width * 0.2f, Screen.height - h, Screen.width * 0.6f, h);
            GUI.color = new Color(1, 1, 1, 0.9f); GUI.Box(r, GUIContent.none); GUI.color = Color.white;
            GUI.Label(r, SakuraLocalization.T("Test ad") + " · banner (menu only)", small);
        }
        if (showing == Fake.None) return;

        var full = new Rect(0, 0, Screen.width, Screen.height);
        GUI.color = Color.black; GUI.DrawTexture(full, Texture2D.whiteTexture); GUI.color = Color.white;
        string kind = showing == Fake.Rewarded ? "Rewarded" : "Interstitial";
        GUI.Label(new Rect(0, Screen.height * 0.25f, Screen.width, unit * 3), SakuraLocalization.T("Test ad") + " · " + kind, big);
        GUI.Label(new Rect(0, Screen.height * 0.25f + unit * 3, Screen.width, unit * 2), "simulated — Google Mobile Ads plugin not installed", small);
        float left = RewardSeconds - (Time.realtimeSinceStartup - shownAt);
        if (showing == Fake.Rewarded && left > 0f)
            GUI.Label(new Rect(0, Screen.height * 0.5f, Screen.width, unit * 2), SakuraLocalization.T("Reward in") + " " + Mathf.CeilToInt(left) + " s", small);
        var close = new Rect(Screen.width - unit * 9 - 20, 20 + Screen.safeArea.y, unit * 9, unit * 3);
        if (GUI.Button(close, SakuraLocalization.T("CLOSE"), buttonStyle)) Close();
    }
#endif
}

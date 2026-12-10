using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Assignment 14-15, part B: Android release settings and a signed App Bundle.
// The keystore lives OUTSIDE the repository (default C:/sakura-keys/sakura-release.keystore)
// and its passwords are typed in Player Settings > Publishing Settings each Editor session
// (Unity does not save them to disk), or read from environment variables. Nothing secret is committed.
[InitializeOnLoad]
public static class SakuraReleaseBuild
{
    public const string PackageName = "com.sakuraworld.adventure";
    public const string ProductName = "Sakura World";
    public const string Version = "1.0.0";
    public const string DefaultKeystore = "C:/sakura-keys/sakura-release.keystore";
    public const string DefaultAlias = "sakura";
    const string AdMobDefine = "SAKURA_ADMOB";

    static SakuraReleaseBuild() { EditorApplication.delayCall += SyncAdMobDefine; }

    // Turns SAKURA_ADMOB on only when the Google Mobile Ads plugin is really in the project,
    // so the game compiles with or without it.
    static void SyncAdMobDefine()
    {
        bool hasSdk = AppDomain.CurrentDomain.GetAssemblies()
            .Any(a => a.GetType("GoogleMobileAds.Api.MobileAds", false) != null);
        foreach (var target in new[] { NamedBuildTarget.Android, NamedBuildTarget.iOS, NamedBuildTarget.Standalone })
        {
            var defines = PlayerSettings.GetScriptingDefineSymbols(target).Split(';').Where(d => d.Length > 0).ToList();
            bool has = defines.Contains(AdMobDefine);
            if (has == hasSdk) continue;
            if (hasSdk) defines.Add(AdMobDefine); else defines.Remove(AdMobDefine);
            PlayerSettings.SetScriptingDefineSymbols(target, string.Join(";", defines));
            Debug.Log("Sakura release: " + (hasSdk ? "Google Mobile Ads found, " : "Google Mobile Ads missing, ") +
                      AdMobDefine + (hasSdk ? " enabled" : " disabled") + " for " + target.TargetName);
        }
    }

    [MenuItem("Tools/Sakura/Release/1. Apply Android release settings")]
    public static void ApplySettings()
    {
        var android = NamedBuildTarget.Android;
        PlayerSettings.productName = ProductName;
        PlayerSettings.SetApplicationIdentifier(android, PackageName);
        PlayerSettings.bundleVersion = Version;
        PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto; // highest installed
        EditorUserBuildSettings.buildAppBundle = true;

        string keystore = Env("SAKURA_KEYSTORE", DefaultKeystore);
        PlayerSettings.Android.useCustomKeystore = true;
        PlayerSettings.Android.keystoreName = keystore;
        PlayerSettings.Android.keyaliasName = Env("SAKURA_KEY_ALIAS", DefaultAlias);
        string storePass = Environment.GetEnvironmentVariable("SAKURA_KEYSTORE_PASS");
        string keyPass = Environment.GetEnvironmentVariable("SAKURA_KEY_PASS");
        if (!string.IsNullOrEmpty(storePass)) PlayerSettings.Android.keystorePass = storePass;
        if (!string.IsNullOrEmpty(keyPass)) PlayerSettings.Android.keyaliasPass = keyPass;
        AssetDatabase.SaveAssets();
        Debug.Log($"Sakura release: {PackageName} {Version} (code {PlayerSettings.Android.bundleVersionCode}), IL2CPP, ARM64, AAB, keystore {keystore}");
    }

    [MenuItem("Tools/Sakura/Release/2. Build signed AAB (Play Store)")]
    public static void BuildAab() => Build(true);

    [MenuItem("Tools/Sakura/Release/3. Build signed APK (testing on phones)")]
    public static void BuildApk() => Build(false);

    static void Build(bool bundle)
    {
        ApplySettings();
        string keystore = PlayerSettings.Android.keystoreName;
        if (!File.Exists(keystore))
        { Fail("Keystore not found: " + keystore + "\nCreate it with keytool (see RELEASE_SPRINT.md). Keep it outside the repository."); return; }
        string full = Path.GetFullPath(keystore).Replace('\\', '/');
        string project = Path.GetFullPath(".").Replace('\\', '/');
        if (full.StartsWith(project, StringComparison.OrdinalIgnoreCase))
        { Fail("The keystore is inside the project folder. Move it outside the repository."); return; }
        if (string.IsNullOrEmpty(PlayerSettings.Android.keystorePass) || string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass))
        {
            SettingsService.OpenProjectSettings("Project/Player");
            Fail("Type the keystore and key passwords in Player Settings > Android > Publishing Settings, then build again.");
            return;
        }

        if (bundle) PlayerSettings.Android.bundleVersionCode++; // every Play upload needs a new version code
        EditorUserBuildSettings.buildAppBundle = bundle;
        int code = PlayerSettings.Android.bundleVersionCode;
        Directory.CreateDirectory("Builds/Release");
        string path = $"Builds/Release/SakuraWorld-{Version}-{code}.{(bundle ? "aab" : "apk")}";
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            target = BuildTarget.Android,
            locationPathName = path,
            options = BuildOptions.None
        });
        EditorUserBuildSettings.buildAppBundle = true;
        Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/Release-build.txt",
            $"{DateTime.Now:yyyy-MM-dd HH:mm}  {report.summary.result}  {path}\nErrors: {report.summary.totalErrors}\nBytes: {report.summary.totalSize}\n");
        if (report.summary.result != BuildResult.Succeeded) { Fail("Build failed — see the Console and Logs/Release-build.txt."); return; }
        AssetDatabase.SaveAssets();
        EditorUtility.RevealInFinder(path);
        Debug.Log("Sakura release: built " + path);
    }

    [MenuItem("Tools/Sakura/Release/4. Play test + store screenshots")]
    public static void PlayTest()
    {
        if (EditorApplication.isPlaying) return;
        if (!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
        EditorPrefs.SetBool(SakuraPlaytest.FlagKey, true);
        EditorApplication.isPlaying = true;
    }

    static string Env(string name, string fallback)
    {
        string v = Environment.GetEnvironmentVariable(name);
        return string.IsNullOrEmpty(v) ? fallback : v;
    }

    static void Fail(string message)
    {
        Debug.LogError("Sakura release: " + message);
        if (!Application.isBatchMode) EditorUtility.DisplayDialog("Sakura release", message, "OK");
    }
}

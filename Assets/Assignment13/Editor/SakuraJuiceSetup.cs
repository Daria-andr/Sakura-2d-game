using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[InitializeOnLoad]
public static class SakuraJuiceSetup
{
    static SakuraJuiceSetup() { EditorApplication.delayCall += EnsureAssets; }
    [MenuItem("Tools/Sakura/Assignment 13/Prepare Juice Assets")]
    public static void EnsureAssets()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
        const string dir = "Assets/Resources/";
        Directory.CreateDirectory(dir);
        var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Assignment13/SakuraHitFlash.shadergraph");
        if (!shader) { Debug.LogError("Juice Pass: hit flash Shader Graph has not imported."); return; }
        if (!AssetDatabase.LoadAssetAtPath<Material>(dir + "SakuraHitFlash.mat"))
            AssetDatabase.CreateAsset(new Material(shader), dir + "SakuraHitFlash.mat");
        if (!AssetDatabase.LoadAssetAtPath<Material>(dir + "SakuraJuiceParticles.mat"))
            AssetDatabase.CreateAsset(new Material(Shader.Find("Sprites/Default")), dir + "SakuraJuiceParticles.mat");
        if (!AssetDatabase.LoadAssetAtPath<VolumeProfile>(dir + "SakuraJuiceVolume.asset"))
        {
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, dir + "SakuraJuiceVolume.asset");
            var bloom = profile.Add<Bloom>(true); bloom.threshold.Override(1.1f); bloom.intensity.Override(.18f); bloom.scatter.Override(.45f);
            var color = profile.Add<ColorAdjustments>(true); color.contrast.Override(4); color.saturation.Override(3); color.postExposure.Override(0);
            var vignette = profile.Add<Vignette>(true); vignette.intensity.Override(.12f); vignette.smoothness.Override(.35f);
            foreach (var component in profile.components) AssetDatabase.AddObjectToAsset(component, profile);
            EditorUtility.SetDirty(profile);
        }
        AssetDatabase.SaveAssets();
        Directory.CreateDirectory("Logs");
        var errors = ShaderUtil.GetShaderMessages(shader).Where(m => m.severity.ToString() == "Error").ToArray();
        File.WriteAllText("Logs/Assignment13-import.txt", "Shader: " + shader.name + "\nShader errors: " + errors.Length + "\n" + string.Join("\n", errors.Select(e => e.message)));
        Debug.Log("Assignment 13: juice assets ready; shader errors: " + errors.Length);
    }
    [MenuItem("Tools/Sakura/Assignment 13/Build Development APK")]
    public static void BuildAndroid()
    {
        EnsureAssets();
        Directory.CreateDirectory("Builds/Android");
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            target = BuildTarget.Android, locationPathName = "Builds/Android/Sakura-Assignment13.apk",
            options = BuildOptions.Development | BuildOptions.ConnectWithProfiler
        });
        File.WriteAllText("Logs/Assignment13-build.txt", report.summary.result + "\nErrors: " + report.summary.totalErrors);
        if (report.summary.result != BuildResult.Succeeded) throw new Exception("Assignment 13 APK build failed. See Console.");
    }
}

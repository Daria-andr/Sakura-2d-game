using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

[InitializeOnLoad]
public static class SakuraMobilePerformanceChecks
{
    static SakuraMobilePerformanceChecks() { EditorApplication.delayCall += Run; }
    [MenuItem("Tools/Sakura/Check Mobile Performance Settings")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        int count = 0;
        Action<bool, string> check = (ok, label) => { if (!ok) throw new Exception(label); count++; };
        var source = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/UniversalRP.asset");
        var clone = UnityEngine.Object.Instantiate(source);
        var bloom = ScriptableObject.CreateInstance<Bloom>();
        try
        {
            float savedScale = source.renderScale;
            SakuraMobilePerformance.ConfigurePipeline(clone, 2800, 1300);
            check(clone.renderScale > .69f && clone.renderScale < .70f, "High-resolution render budget");
            check(source.renderScale == savedScale, "Saved URP asset is unchanged");
            check(clone.msaaSampleCount == 1, "MSAA disabled for pixel art");
            check(SakuraMobilePerformance.RenderScaleFor(1300, 2800) == clone.renderScale, "Orientation-independent budget");
            check(SakuraMobilePerformance.RenderScaleFor(1280, 720) == .85f, "Small displays keep quality ceiling");
            check(SakuraMobilePerformance.RenderScaleFor(8000, 4000) == .5f, "Lower quality bound");
            bloom.intensity.Override(.18f);
            SakuraMobilePerformance.ConfigureBloom(bloom);
            check(bloom.active && bloom.intensity.value == .18f, "Bloom remains enabled at intended intensity");
            check(bloom.downscale.value == BloomDownscaleMode.Quarter && bloom.maxIterations.value == 4, "Bloom cost reduced");
            check(!SakuraMobilePerformance.DeviceBuild, "Editor and Remote are not treated as device benchmarks");
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/MobilePerformance-checks.txt", "PASS: " + count + " configuration checks. No physical-phone FPS measurement performed.");
            Debug.Log("Mobile performance settings: " + count + " checks passed.");
        }
        finally { UnityEngine.Object.DestroyImmediate(clone); UnityEngine.Object.DestroyImmediate(bloom); }
    }
}
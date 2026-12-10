using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Actual device builds only. Remote FPS belongs to the editor/computer.
public sealed class SakuraMobilePerformance : MonoBehaviour
{
    public static bool DeviceBuild => Application.isMobilePlatform && !Application.isEditor;
    RenderPipelineAsset previousOverride;
    UniversalRenderPipelineAsset mobilePipeline;
    int previousTarget, previousVsync;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        if (DeviceBuild) new GameObject("Sakura mobile performance").AddComponent<SakuraMobilePerformance>();
    }
    void Awake()
    {
        DontDestroyOnLoad(gameObject);
        previousTarget = Application.targetFrameRate;
        previousVsync = QualitySettings.vSyncCount;
        Application.targetFrameRate = 60;
        QualitySettings.vSyncCount = 0;
        previousOverride = QualitySettings.renderPipeline;
        var source = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (!source) return;
        // Clone so runtime tuning cannot modify the saved project asset.
        mobilePipeline = Instantiate(source);
        mobilePipeline.name = "Sakura mobile URP (runtime)";
        ConfigurePipeline(mobilePipeline, Screen.width, Screen.height);
        QualitySettings.renderPipeline = mobilePipeline;
    }
    public static float RenderScaleFor(int width, int height)
    {
        // About 900 pixels on the short side on high-resolution phones.
        // Overlay UI stays at native resolution, including touch coordinates.
        return Mathf.Clamp(900f / Mathf.Max(1, Mathf.Min(width, height)), .5f, .85f);
    }
    public static void ConfigurePipeline(UniversalRenderPipelineAsset pipeline, int width, int height)
    {
        pipeline.renderScale = RenderScaleFor(width, height);
        pipeline.msaaSampleCount = 1; // Pixel-art sprites do not need multisampling.
    }
    public static void ConfigureBloom(Bloom bloom)
    {
        bloom.highQualityFiltering.Override(false);
        bloom.downscale.Override(BloomDownscaleMode.Quarter);
        bloom.maxIterations.Override(4);
        // Keep bloom enabled, with the original artistic threshold/intensity.
    }
    void OnDestroy()
    {
        if (mobilePipeline)
        {
            if (QualitySettings.renderPipeline == mobilePipeline) QualitySettings.renderPipeline = previousOverride;
            Destroy(mobilePipeline);
        }
        Application.targetFrameRate = previousTarget;
        QualitySettings.vSyncCount = previousVsync;
    }
}

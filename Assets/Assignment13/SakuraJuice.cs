using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

// Scene-local service: bounded particle pool, shared materials, real-time hit stop.
public sealed class SakuraJuice : MonoBehaviour
{
    public enum Event { Hit, Pickup, Death, Land, Win, Shot }
    public static SakuraJuice Instance { get; private set; }
    public static bool EffectsEnabled { get; private set; } = true;
    public static bool HideCounter; // store screenshots only; the counter stays on for phone FPS clips
    public static Vector3 ShakeOffset { get; private set; }
    readonly ParticleSystem[] pool = new ParticleSystem[12];
    Volume volume;
    Material particleMaterial;
    float stopUntil, previousScale = 1, shakeUntil, shakeStrength;
    bool ownsStop;
    float sampleTime;
    int frames;
    string fps = "FPS: measuring";
    string counterLabel = "FPS: measuring | FX ON";
    GUIStyle counterStyle;
    bool mobileBudget;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Instance = null; EffectsEnabled = true; ShakeOffset = Vector3.zero; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap() { SceneManager.sceneLoaded -= Loaded; SceneManager.sceneLoaded += Loaded; }
    static void Loaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "Level1" || scene.name == "Level2" || scene.name == "BossFight")
            new GameObject("Assignment 13 - Juice Pass").AddComponent<SakuraJuice>();
    }
    void Awake()
    {
        Instance = this;
        mobileBudget = SakuraMobilePerformance.DeviceBuild;
        particleMaterial = Resources.Load<Material>("SakuraJuiceParticles");
        for (int i = 0; i < pool.Length; i++)
        {
            var go = new GameObject("Burst " + i);
            go.transform.SetParent(transform);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false; main.playOnAwake = false; main.duration = .65f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.2f, .5f);
            main.startSize = new ParticleSystem.MinMaxCurve(.035f, .09f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.5f, 1.8f);
            main.maxParticles = mobileBudget ? 24 : 32; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.useUnscaledTime = true; main.gravityModifier = .16f;
            var emission = ps.emission; emission.enabled = false;
            var shape = ps.shape; shape.enabled = true; shape.shapeType = ParticleSystemShapeType.Circle; shape.radius = .07f;
            var fade = ps.colorOverLifetime; fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
            fade.color = gradient;
            var size = ps.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, 1), new Keyframe(1, .15f)));
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = particleMaterial; renderer.sortingOrder = 20;
            pool[i] = ps;
        }
        volume = gameObject.AddComponent<Volume>(); volume.isGlobal = true; volume.priority = 10;
        volume.sharedProfile = Resources.Load<VolumeProfile>("SakuraJuiceVolume");
        if (mobileBudget && volume.sharedProfile && volume.profile.TryGet<Bloom>(out var bloom))
            SakuraMobilePerformance.ConfigureBloom(bloom);
        volume.weight = EffectsEnabled ? 1 : 0;
        if (Camera.main) Camera.main.GetUniversalAdditionalCameraData().renderPostProcessing = true;
    }
    public static void Play(Event cue, Vector3 position, SpriteRenderer target = null, bool strong = false)
    {
        if (!Instance || !EffectsEnabled) return;
        Instance.Burst(cue, position);
        if (cue == Event.Hit)
        {
            if (target)
            {
                var flash = target.GetComponent<SakuraHitFlash>();
                if (!flash) flash = target.gameObject.AddComponent<SakuraHitFlash>();
                flash.Play();
            }
            if (strong) Instance.Impact();
        }
    }
    void Burst(Event cue, Vector3 position)
    {
        ParticleSystem ps = null;
        foreach (var candidate in pool) if (!candidate.IsAlive()) { ps = candidate; break; }
        if (!ps) return; // Never allocate extra particles during a busy fight.
        ps.transform.position = position;
        var main = ps.main;
        Color pink = new Color(1, .48f, .7f);
        main.startColor = cue == Event.Pickup ? new Color(.65f, 1, .7f) : cue == Event.Land ? new Color(.85f, .75f, .78f) : pink;
        main.startSpeed = new ParticleSystem.MinMaxCurve(.4f, cue == Event.Win ? 3f : cue == Event.Land ? .8f : 1.8f);
        int count = cue == Event.Win ? 30 : cue == Event.Death ? 20 : cue == Event.Shot ? 5 : 10;
        if (mobileBudget) count = Mathf.Max(4, Mathf.RoundToInt(count * .7f));
        ps.Play(); ps.Emit(count);
    }
    void Impact()
    {
        shakeUntil = Time.unscaledTime + .14f; shakeStrength = .065f;
        if (Time.timeScale <= 0 && !ownsStop) return;
        if (!ownsStop) { previousScale = Time.timeScale; ownsStop = true; Time.timeScale = 0; }
        stopUntil = Time.unscaledTime + .05f;
    }
    // Called before the game manager takes ownership of pause/end/restart time.
    public static void CancelHitStop() { if (Instance) Instance.RestoreTime(); }
    void RestoreTime() { if (!ownsStop) return; ownsStop = false; Time.timeScale = previousScale; }
    public static void SetEffects(bool enabled)
    {
        EffectsEnabled = enabled;
        if (!Instance) return;
        Instance.counterLabel = Instance.fps + " | FX " + (enabled ? "ON" : "OFF");
        Instance.volume.weight = enabled ? 1 : 0;
        if (!enabled)
        {
            Instance.RestoreTime(); Instance.shakeUntil = 0; ShakeOffset = Vector3.zero;
            foreach (var ps in Instance.pool) ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            foreach (var flash in FindObjectsByType<SakuraHitFlash>()) flash.Restore();
        }
    }
    void Update()
    {
        if (ownsStop && Time.unscaledTime >= stopUntil) RestoreTime();
        float remaining = Mathf.Clamp01((shakeUntil - Time.unscaledTime) / .14f);
        ShakeOffset = new Vector3(Mathf.Sin(Time.unscaledTime * 143), Mathf.Cos(Time.unscaledTime * 127), 0) * (shakeStrength * remaining);
        if (Keyboard.current != null && Keyboard.current.f8Key.wasPressedThisFrame) SetEffects(!EffectsEnabled);
        sampleTime += Time.unscaledDeltaTime; frames++;
        if (sampleTime >= .5f) { fps = "FPS: " + Mathf.RoundToInt(frames / sampleTime); sampleTime = 0; frames = 0; counterLabel = fps + " | FX " + (EffectsEnabled ? "ON" : "OFF"); }
    }
    void OnGUI()
    {
        if (HideCounter) return;
        float scale = Mathf.Max(1, Screen.height / 720f);
        var safe = Screen.safeArea;
        if (!Application.isMobilePlatform || safe.width <= 0 || safe.height <= 0 || safe.xMax > Screen.width || safe.yMax > Screen.height)
            safe = new Rect(0, 0, Screen.width, Screen.height);
        float width = 190 * scale, height = 34 * scale;
        var rect = new Rect(safe.center.x - width / 2, Screen.height - safe.yMin - height - 6 * scale, width, height);
        if (counterStyle == null) counterStyle = new GUIStyle(GUI.skin.button);
        counterStyle.fontSize = Mathf.RoundToInt(15 * scale);
        if (GUI.Button(rect, counterLabel, counterStyle)) SetEffects(!EffectsEnabled);
    }
    void OnApplicationPause(bool paused) { if (paused) RestoreTime(); }
    void OnApplicationFocus(bool focused) { if (!focused) RestoreTime(); }
    void OnDisable() { RestoreTime(); ShakeOffset = Vector3.zero; if (Instance == this) Instance = null; }
}

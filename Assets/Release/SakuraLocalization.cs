using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Assignment 14-15, part C: the whole UI in English, Russian and Kazakh.
// English text in the scenes is the key. On every scene load each TMP text whose text is a key
// gets a SakuraLocalizedText component; code-driven texts call SakuraLocalization.T(...).
// Oswald (the UI font) has no Cyrillic, so Roboto Bold (has ә ғ қ ң ө ұ ү һ і) is added as a
// global TMP fallback font at runtime.
public static class SakuraLocalization
{
    public static readonly string[] Codes = { "kk", "ru", "en" };
    public static readonly string[] Labels = { "ҚАЗ", "РУС", "ENG" };
    public const string PrivacyPolicyUrl = "https://daria-andr.github.io/Sakura-2d-game/privacy-policy.html";

    public static string Language { get; private set; } = "en";
    public static event Action Changed;

    // key (English) -> { Russian, Kazakh }
    static readonly Dictionary<string, string[]> table = new Dictionary<string, string[]>
    {
        { "PLAY", new[] { "ИГРАТЬ", "ОЙНАУ" } },
        { "PLAY / CONTINUE", new[] { "ИГРАТЬ / ДАЛЕЕ", "ОЙНАУ / ЖАЛҒАСТЫРУ" } },
        { "SETTINGS", new[] { "НАСТРОЙКИ", "БАПТАУЛАР" } },
        { "QUIT", new[] { "ВЫХОД", "ШЫҒУ" } },
        { "BACK", new[] { "НАЗАД", "АРТҚА" } },
        { "CANCEL", new[] { "ОТМЕНА", "БАС ТАРТУ" } },
        { "LEVEL SELECT", new[] { "ВЫБОР УРОВНЯ", "ДЕҢГЕЙ ТАҢДАУ" } },
        { "SELECT LEVEL", new[] { "ВЫБРАТЬ УРОВЕНЬ", "ДЕҢГЕЙДІ ТАҢДАУ" } },
        { "A 2D platform adventure", new[] { "2D-платформер о приключениях", "2D платформерлік шытырман оқиға" } },
        { "ADVENTURE IN SAKURA WORLD", new[] { "ПРИКЛЮЧЕНИЕ В МИРЕ САКУРЫ", "САКУРА ӘЛЕМІНДЕГІ ОҚИҒА" } },
        { "SAKURA", new[] { "САКУРА", "САКУРА" } },
        { "Levels, best scores and volume will reset.", new[] { "Уровни, рекорды и громкость будут сброшены.", "Деңгейлер, рекордтар және дыбыс өшіріледі." } },
        { "Master volume", new[] { "Общая громкость", "Жалпы дыбыс" } },
        { "Music volume", new[] { "Громкость музыки", "Музыка дыбысы" } },
        { "Music", new[] { "Музыка", "Музыка" } },
        { "SFX", new[] { "Эффекты", "Эффектілер" } },
        { "SFX volume", new[] { "Громкость эффектов", "Эффектілер дыбысы" } },
        { "Progress saved automatically", new[] { "Прогресс сохраняется автоматически", "Прогресс автоматты түрде сақталады" } },
        { "Progress could not be saved. Check available storage.", new[] { "Не удалось сохранить прогресс. Проверьте память.", "Прогресс сақталмады. Жадты тексеріңіз." } },
        { "RESET PROGRESS", new[] { "СБРОСИТЬ ПРОГРЕСС", "ПРОГРЕСТІ ӨШІРУ" } },
        { "Reset all progress?", new[] { "Сбросить весь прогресс?", "Барлық прогресті өшіру керек пе?" } },
        { "YES, RESET", new[] { "ДА, СБРОСИТЬ", "ИӘ, ӨШІРУ" } },
        { "Monsters", new[] { "Монстры", "Құбыжықтар" } },
        { "Score", new[] { "Очки", "Ұпай" } },
        { "BOSS", new[] { "БОСС", "БОСС" } },
        { "GAME OVER", new[] { "ИГРА ОКОНЧЕНА", "ОЙЫН АЯҚТАЛДЫ" } },
        { "JUMP", new[] { "ПРЫЖОК", "СЕКІРУ" } },
        { "SHOOT", new[] { "ОГОНЬ", "АТУ" } },
        { "MAIN MENU", new[] { "ГЛАВНОЕ МЕНЮ", "БАСТЫ МӘЗІР" } },
        { "PAUSE", new[] { "ПАУЗА", "ҮЗІЛІС" } },
        { "PAUSED", new[] { "ПАУЗА", "ҮЗІЛІС" } },
        { "RESTART", new[] { "ЗАНОВО", "ҚАЙТА БАСТАУ" } },
        { "RESUME", new[] { "ПРОДОЛЖИТЬ", "ЖАЛҒАСТЫРУ" } },
        { "VICTORY!", new[] { "ПОБЕДА!", "ЖЕҢІС!" } },
        { "LEVEL COMPLETE!", new[] { "УРОВЕНЬ ПРОЙДЕН!", "ДЕҢГЕЙ ӨТІЛДІ!" } },
        { "CONTINUE", new[] { "ДАЛЕЕ", "ЖАЛҒАСТЫРУ" } },
        { "Level", new[] { "Уровень", "Деңгей" } },
        { "Boss", new[] { "Босс", "Босс" } },
        { "Locked", new[] { "Закрыт", "Жабық" } },
        { "Complete", new[] { "Пройден", "Өтілді" } },
        { "Best", new[] { "Рекорд", "Рекорд" } },
        { "Ready", new[] { "Доступен", "Дайын" } },
        { "AD: x2 SCORE", new[] { "РЕКЛАМА: x2 ОЧКИ", "ЖАРНАМА: x2 ҰПАЙ" } },
        { "SCORE DOUBLED", new[] { "ОЧКИ УДВОЕНЫ", "ҰПАЙ ЕКІ ЕСЕ" } },
        { "AD NOT READY", new[] { "РЕКЛАМА НЕ ГОТОВА", "ЖАРНАМА ДАЙЫН ЕМЕС" } },
        { "PRIVACY", new[] { "КОНФИДЕНЦИАЛЬНОСТЬ", "ҚҰПИЯЛЫЛЫҚ" } },
        { "Test ad", new[] { "Тестовая реклама", "Сынақ жарнамасы" } },
        { "Reward in", new[] { "Награда через", "Сыйлыққа дейін" } },
        { "CLOSE", new[] { "ЗАКРЫТЬ", "ЖАБУ" } },
    };

    public static string T(string key)
    {
        if (key == null) return null;
        int i = Language == "ru" ? 0 : Language == "kk" ? 1 : -1;
        return i >= 0 && table.TryGetValue(key, out var v) ? v[i] : key;
    }

    public static bool IsKey(string text) => text != null && table.ContainsKey(text);

    // Finds the English key for a text in any language (used when code changed a label).
    public static bool TryFindKey(string text, out string key)
    {
        key = null;
        if (text == null) return false;
        if (table.ContainsKey(text)) { key = text; return true; }
        foreach (var pair in table)
            if (pair.Value[0] == text || pair.Value[1] == text) { key = pair.Key; return true; }
        return false;
    }

    public static string LevelName(int index) =>
        Language == "kk" ? (index + 1) + "-" + T("Level").ToLowerInvariant() : T("Level") + " " + (index + 1);

    public static void SetLanguage(string code)
    {
        if (Array.IndexOf(Codes, code) < 0) code = "en";
        if (code == Language) return;
        Language = code;
        SaveSystem.SetLanguage(code);
        Changed?.Invoke();
    }

    static string DefaultLanguage()
    {
        switch (Application.systemLanguage)
        {
            case SystemLanguage.Russian: case SystemLanguage.Belarusian: case SystemLanguage.Ukrainian: return "ru";
            default: return "en";
        }
    }

    // ---------- start-up, font fallback, scene scan ----------

    static TMP_FontAsset fallbackFont;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Changed = null; Language = "en"; fallbackFont = null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        SaveSystem.EnsureLoaded();
        string saved = SaveSystem.Data.language;
        Language = Array.IndexOf(Codes, saved) >= 0 ? saved : DefaultLanguage();
        EnsureFallbackFont();
        SceneManager.sceneLoaded += (scene, mode) => LocalizeScene(scene);
        Application.quitting += RemoveFallbackFont;
    }

    static void EnsureFallbackFont()
    {
        if (fallbackFont != null) return;
        var font = Resources.Load<Font>("Fonts/SakuraRoboto-Bold");
        if (font == null) { Debug.LogWarning("Sakura: Kazakh/Russian fallback font missing in Resources/Fonts."); return; }
        fallbackFont = TMP_FontAsset.CreateFontAsset(font); // dynamic atlas: glyphs are added when first shown
        fallbackFont.name = "Sakura Cyrillic Fallback (runtime)";
        var list = TMP_Settings.fallbackFontAssets;
        if (list != null && !list.Contains(fallbackFont)) list.Add(fallbackFont);
    }

    static void RemoveFallbackFont()
    {
        // Keep the TMP Settings asset clean in the Editor after Play Mode.
        var list = TMP_Settings.fallbackFontAssets;
        if (list != null) list.RemoveAll(f => f == null || f == fallbackFont);
    }

    static void LocalizeScene(Scene scene)
    {
        foreach (var root in scene.GetRootGameObjects())
            foreach (var text in root.GetComponentsInChildren<TMP_Text>(true))
                if (IsKey(text.text.Trim()) && !text.TryGetComponent<SakuraLocalizedText>(out _))
                    text.gameObject.AddComponent<SakuraLocalizedText>();

        if (scene.name == "MainMenu") BuildLanguageBar(scene);
    }

    // A small bar in the top-right corner of the main menu: ҚАЗ | РУС | ENG | PRIVACY.
    static void BuildLanguageBar(Scene scene)
    {
        Canvas canvas = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            canvas = root.GetComponentInChildren<Canvas>();
            if (canvas != null && canvas.isRootCanvas) break;
        }
        if (canvas == null) return;
        var template = canvas.GetComponentInChildren<TMP_Text>(true);

        // Full-screen container kept inside the notch-safe area by the project's SafeArea component
        // (Screen.safeArea is not reliable yet while the scene is loading).
        var safe = new GameObject("LanguageBarSafeArea", typeof(RectTransform));
        var safeRect = (RectTransform)safe.transform;
        safeRect.SetParent(canvas.transform, false);
        safeRect.anchorMin = Vector2.zero; safeRect.anchorMax = Vector2.one;
        safeRect.offsetMin = safeRect.offsetMax = Vector2.zero;
        safe.AddComponent<SafeArea>();
        safeRect.SetAsLastSibling();

        var bar = new GameObject("LanguageBar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        var rect = (RectTransform)bar.transform;
        rect.SetParent(safeRect, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(-8f, -8f);
        rect.sizeDelta = new Vector2(560f, 64f);
        var layout = bar.GetComponent<HorizontalLayoutGroup>();
        layout.spacing = 10f; layout.childAlignment = TextAnchor.UpperRight;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;

        for (int i = 0; i < Codes.Length; i++)
        {
            string code = Codes[i];
            AddBarButton(bar.transform, template, Labels[i], 100f, () => SetLanguage(code), code);
        }
        AddBarButton(bar.transform, template, "PRIVACY", 210f, () => Application.OpenURL(PrivacyPolicyUrl), null);
    }

    static void AddBarButton(Transform parent, TMP_Text template, string label, float width, Action onClick, string code)
    {
        var go = new GameObject("Btn_" + label, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        go.transform.SetParent(parent, false);
        var element = go.GetComponent<LayoutElement>();
        element.preferredWidth = width; element.preferredHeight = 64f; // big enough for a thumb
        var image = go.GetComponent<Image>();
        var button = go.GetComponent<Button>();
        button.onClick.AddListener(() => onClick());

        var textGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        textGo.transform.SetParent(go.transform, false);
        var tr = (RectTransform)textGo.transform;
        tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = tr.offsetMax = Vector2.zero;
        var text = textGo.GetComponent<TextMeshProUGUI>();
        if (template != null) text.font = template.font;
        text.text = label;
        text.alignment = TextAlignmentOptions.Center;
        text.enableAutoSizing = true; text.fontSizeMin = 14; text.fontSizeMax = 28;
        text.color = Color.white;
        if (code == null) textGo.AddComponent<SakuraLocalizedText>();

        void Paint()
        {
            if (image == null) return;
            bool selected = code != null && code == Language;
            image.color = selected ? new Color(1f, 0.38f, 0f, 0.95f) : new Color(0.17f, 0.17f, 0.17f, 0.75f);
        }
        Paint();
        Action handler = Paint;
        Changed += handler;
        go.AddComponent<SakuraOnDestroy>().action = () => Changed -= handler;
    }
}

// Translates one static TMP label and re-translates it when the language changes.
public class SakuraLocalizedText : MonoBehaviour
{
    TMP_Text label;
    string key;
    string lastApplied;

    void Awake()
    {
        label = GetComponent<TMP_Text>();
        SakuraLocalization.TryFindKey(label.text.Trim(), out key);
        // One-word buttons (JUMP -> ПРЫЖОК, СЕКІРУ) must shrink, never break inside the word.
        if (key != null && key.IndexOf(' ') < 0 && !label.enableAutoSizing)
        {
            float size = label.fontSize;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.enableAutoSizing = true;
            label.fontSizeMax = size;
            label.fontSizeMin = Mathf.Max(8f, size * 0.55f);
        }
    }

    void OnEnable() { SakuraLocalization.Changed += Apply; Apply(); }
    void OnDisable() { SakuraLocalization.Changed -= Apply; }

    void Apply()
    {
        if (label == null) return;
        // If game code replaced the text (e.g. CONTINUE -> RESTART), follow the new key.
        if (lastApplied != null && label.text != lastApplied)
        {
            if (!SakuraLocalization.TryFindKey(label.text.Trim(), out key)) { lastApplied = null; return; }
        }
        if (key == null) return;
        label.text = lastApplied = SakuraLocalization.T(key);
    }
}

public class SakuraOnDestroy : MonoBehaviour
{
    public Action action;
    void OnDestroy() => action?.Invoke();
}

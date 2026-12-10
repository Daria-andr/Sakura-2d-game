using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

// Все элементы оформлены в Canvas. Здесь только надписи и действия кнопок.
// Assignment 14-15: labels go through SakuraLocalization; the victory panel gets a
// rewarded-ad button "x2 score" (a copy of the primary button, created at runtime).
public class VictoryPanelView : MonoBehaviour
{
    public TMP_Text titleText;
    public TMP_Text primaryButtonText;
    public Button primaryButton;
    public Button menuButton;

    Button adButton;
    TMP_Text adButtonText;
    GameManager manager;

    public void Prepare(GameManager manager, bool defeat = false)
    {
        this.manager = manager;
        primaryButton.onClick.RemoveAllListeners();
        menuButton.onClick.RemoveAllListeners();
        menuButton.onClick.AddListener(manager.BackToMenu);

        if (defeat)
        {
            titleText.text = SakuraLocalization.T("GAME OVER");
            primaryButtonText.text = SakuraLocalization.T("RESTART");
            primaryButton.onClick.AddListener(manager.RestartGame);
        }
        else
        {
            if (SceneManager.GetActiveScene().name == "BossFight")
            {
                titleText.text = SakuraLocalization.T("VICTORY!");
                primaryButtonText.text = SakuraLocalization.T("RESTART");
                primaryButton.onClick.AddListener(manager.RestartGame);
            }
            else
            {
                titleText.text = SakuraLocalization.T("LEVEL COMPLETE!");
                primaryButtonText.text = SakuraLocalization.T("CONTINUE");
                primaryButton.onClick.AddListener(manager.ContinueGame);
            }
            CreateAdButton();
        }
    }

    void CreateAdButton()
    {
        if (adButton != null) return;
        adButton = Instantiate(primaryButton, primaryButton.transform.parent);
        adButton.name = "RewardedAdButton";
        adButton.onClick.RemoveAllListeners();
        adButton.onClick.AddListener(WatchAd);
        foreach (var t in adButton.GetComponentsInChildren<SakuraLocalizedText>(true)) Destroy(t);
        adButtonText = adButton.GetComponentInChildren<TMP_Text>(true);

        adButton.transform.SetSiblingIndex(primaryButton.transform.GetSiblingIndex() + 1);
        RefreshAdButton(false);
        if (isActiveAndEnabled) LayoutButtons();
    }

    void OnEnable() { if (adButton != null) LayoutButtons(); }

    // Fits CONTINUE / MAIN MENU / AD into the panel box under the title, instead of letting the
    // third button hang below the box.
    void LayoutButtons()
    {
        var parent = (RectTransform)primaryButton.transform.parent;
        if (parent.GetComponent<LayoutGroup>() != null) return;
        Canvas.ForceUpdateCanvases();
        var canvas = parent.GetComponentInParent<Canvas>()?.rootCanvas;
        // The box is the closest ancestor clearly smaller than the screen.
        RectTransform box = parent;
        while (box != null && canvas != null && box.rect.height > ((RectTransform)canvas.transform).rect.height * 0.9f)
            box = box.parent as RectTransform;
        if (box == null) return;

        float top = box.rect.yMax - 20f;
        if (titleText != null && titleText.transform.IsChildOf(box))
        {
            var corners = new Vector3[4];
            titleText.rectTransform.GetWorldCorners(corners);
            top = Mathf.Min(top, box.InverseTransformPoint(corners[0]).y - 24f);
        }
        float bottom = box.rect.yMin + 36f;
        var buttons = new[] { (RectTransform)primaryButton.transform, (RectTransform)menuButton.transform, (RectTransform)adButton.transform };
        float slot = (top - bottom) / buttons.Length;
        foreach (var b in buttons)
        {
            float h = Mathf.Min(b.rect.height, slot - 18f);
            if (Mathf.Approximately(b.anchorMin.y, b.anchorMax.y)) b.sizeDelta = new Vector2(b.sizeDelta.x, h);
        }
        for (int i = 0; i < buttons.Length; i++)
        {
            var b = buttons[i];
            var corners = new Vector3[4];
            b.GetWorldCorners(corners);
            Vector3 centre = (corners[0] + corners[2]) * 0.5f;
            Vector3 local = box.InverseTransformPoint(centre);
            Vector3 target = box.TransformPoint(new Vector3(local.x, top - slot * (i + 0.5f), local.z));
            b.position += target - centre;
        }
    }

    void WatchAd()
    {
        if (manager == null || !manager.CanDoubleScore) return;
        adButton.interactable = false;
        manager.WatchAdForDoubleScore(RefreshAdButton);
    }

    void RefreshAdButton(bool rewarded)
    {
        if (adButton == null) return;
        bool used = manager != null && manager.RewardUsed;
        adButton.interactable = !used;
        if (adButtonText == null) return;
        if (used) adButtonText.text = SakuraLocalization.T("SCORE DOUBLED") + ": " + manager.Score;
        else adButtonText.text = SakuraLocalization.T("AD: x2 SCORE");
    }
}

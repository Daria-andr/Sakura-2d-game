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

        // Without a layout group, place the copy under the primary button.
        if (adButton.transform.parent.GetComponent<LayoutGroup>() == null)
        {
            var src = (RectTransform)primaryButton.transform;
            var dst = (RectTransform)adButton.transform;
            var menu = (RectTransform)menuButton.transform;
            float step = Mathf.Abs(src.anchoredPosition.y - menu.anchoredPosition.y);
            if (step < 1f) step = src.rect.height * 1.25f;
            float lowest = Mathf.Min(src.anchoredPosition.y, menu.anchoredPosition.y);
            dst.anchoredPosition = new Vector2(src.anchoredPosition.x, lowest - step);
        }
        adButton.transform.SetSiblingIndex(primaryButton.transform.GetSiblingIndex() + 1);
        RefreshAdButton(false);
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

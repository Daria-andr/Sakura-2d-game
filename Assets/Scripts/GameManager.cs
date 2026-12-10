using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    public Portal portal;
    public BossController boss;
    public TextMeshProUGUI enemyText;
    public TextMeshProUGUI scoreText;
    public GameObject gameOverPanel;
    public GameObject winPanel;
    public GameObject pausePanel;

    private int enemiesLeft;
    private int score;
    private bool levelFinished;
    private bool levelWon;
    private bool rewardUsed;
    private bool loadingNext;
    private PlayerMovement player;

    void Awake()
    {
        Instance = this;
        SakuraJuice.CancelHitStop();
        Time.timeScale = 1f;
    }

    void Start()
    {
        player = FindAnyObjectByType<PlayerMovement>();
        if (pausePanel != null) pausePanel.SetActive(false);
        PreparePanel(winPanel, false);
        PreparePanel(gameOverPanel, true);

        enemiesLeft = FindObjectsByType<Enemy>().Length;
        if (boss == null) boss = FindAnyObjectByType<BossController>();
        UpdateEnemyUI();

        if (enemiesLeft == 0 && boss == null) OpenPortal();
    }

    void PreparePanel(GameObject panel, bool defeat)
    {
        if (panel == null) return;
        panel.SetActive(false);
        VictoryPanelView view = panel.GetComponent<VictoryPanelView>();
        if (view != null) view.Prepare(this, defeat);
    }

    // Основа из лекции 8–9: показываем панель и останавливаем игровое время.
    public void SetPaused(bool paused)
    {
        if (levelFinished) return;
        if (paused) SaveSystem.Save();
        if (pausePanel != null) pausePanel.SetActive(paused);
        SakuraJuice.CancelHitStop();
        Time.timeScale = paused ? 0f : 1f;
        if(SakuraAudio.Instance) SakuraAudio.Instance.SetPaused(paused);

        // После паузы не должны оставаться удержанные команды движения.
        if (player != null) player.ClearInput();
        foreach (MobileController control in FindObjectsByType<MobileController>())
        {
            control.ResetControl();
        }
    }

    public void EnemyKilled()
    {
        if (levelFinished) return;
        enemiesLeft = Mathf.Max(0, enemiesLeft - 1);
        score += LevelContext.Current != null ? LevelContext.Current.enemyScore : 0;
        UpdateEnemyUI();
        if (enemiesLeft == 0 && boss == null) OpenPortal();
    }

    public void BossKilled()
    {
        if (levelFinished) return;
        score += LevelContext.Current != null ? LevelContext.Current.bossScore : 0;
        UpdateEnemyUI();
        FinishLevel();
    }

    void UpdateEnemyUI()
    {
        if (enemyText != null) enemyText.text = SakuraLocalization.T("Monsters") + ": " + enemiesLeft;
        if (scoreText != null) scoreText.text = SakuraLocalization.T("Score") + ": " + score;
    }

    void OpenPortal()
    {
        if (portal != null) portal.OpenPortal();
    }

    public void GameOver()
    {
        if (levelFinished) return;
        SakuraAudio.Play(SakuraAudio.Cue.Defeat);
        EndLevel(gameOverPanel);
    }

    public void FinishLevel()
    {
        if (levelFinished) return;
        levelWon = true;
        if (LevelContext.Current != null) SaveSystem.Complete(LevelContext.Current.levelIndex, score);
        SakuraAudio.Play(SakuraAudio.Cue.Victory);
        SakuraJuice.Play(SakuraJuice.Event.Win, player ? player.transform.position : Vector3.zero);
        EndLevel(winPanel);
    }

    void EndLevel(GameObject panel)
    {
        levelFinished = true;
        if (pausePanel != null) pausePanel.SetActive(false);
        if (panel != null) panel.SetActive(true);
        if (player != null) player.ClearInput();
        SakuraJuice.CancelHitStop();
        Time.timeScale = 0f;
    }

    public void RestartGame()
    {
        SakuraJuice.CancelHitStop();
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void ContinueGame()
    {
        string sceneName = SceneManager.GetActiveScene().name;
        int next = sceneName == "Level1" ? 1 : sceneName == "Level2" ? 2 : -1;
        if (next < 0 || loadingNext) return;
        loadingNext = true;
        // Part A: an interstitial may appear only here, between levels, and at most once per 3 minutes.
        SakuraAds.ShowInterstitialBetweenLevels(() =>
        {
            SakuraJuice.CancelHitStop();
            Time.timeScale = 1f;
            SaveSystem.PlayLevel(next);
        });
    }

    public int Score => score;
    public bool CanDoubleScore => levelWon && !rewardUsed;
    public bool RewardUsed => rewardUsed;

    // Part A: rewarded ad on the victory panel. The bonus is applied only inside the
    // reward callback, so closing the ad early gives nothing.
    public void WatchAdForDoubleScore(System.Action<bool> finished)
    {
        if (!CanDoubleScore) { finished?.Invoke(false); return; }
        bool rewarded = false;
        SakuraAds.ShowRewarded(
            onReward: () =>
            {
                if (rewardUsed) return;
                rewardUsed = rewarded = true;
                score *= 2;
                if (LevelContext.Current != null) SaveSystem.Complete(LevelContext.Current.levelIndex, score);
                UpdateEnemyUI();
            },
            onClosed: () => finished?.Invoke(rewarded));
    }

    // Как в лекции: перед переходом в меню возвращаем обычную скорость времени.
    public void BackToMenu()
    {
        SakuraJuice.CancelHitStop();
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}

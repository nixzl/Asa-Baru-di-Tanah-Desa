using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class GameOverManager : MonoBehaviour
{
    public static GameOverManager Instance;

    [Header("Game Over / Completion UI")]
    public GameObject gameOverPanel;
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI summaryText;

    [Header("Action Buttons")]
    public Button continueBuildingButton;
    public Button mainMenuButton;
    public Button restartButton;

    [Header("Scene & Reset Settings")]
    [Tooltip("Exact scene name of your Main Menu in Build Settings.")]
    public string mainMenuSceneName = "MainMenu";
    [Tooltip("Resets the progressive tutorial when restarting the game.")]
    public bool resetTutorialOnRestart = true;

    private bool hasTriggered = false;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else
        {
            Destroy(gameObject);
            return;
        }

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }
    }

    void Start()
    {
        if (continueBuildingButton != null)
        {
            continueBuildingButton.onClick.RemoveListener(ContinueBuilding);
            continueBuildingButton.onClick.AddListener(ContinueBuilding);
        }

        if (mainMenuButton != null)
        {
            mainMenuButton.onClick.RemoveListener(GoToMainMenu);
            mainMenuButton.onClick.AddListener(GoToMainMenu);
        }

        if (restartButton != null)
        {
            restartButton.onClick.RemoveListener(RestartGame);
            restartButton.onClick.AddListener(RestartGame);
        }
    }

    // Call this from QuestManager once all quests have been completed & claimed
    public void TriggerGameOver()
    {
        if (hasTriggered) return;
        hasTriggered = true;

        // Close any active tutorial prompt so it doesn't overlap the completion screen
        if (TutorialManager.Instance != null)
        {
            TutorialManager.Instance.ClearTutorial();
        }

        if (titleText != null)
        {
            titleText.text = "Semua Misi Selesai!";
        }

        if (summaryText != null)
        {
            int villageLevel = ReputationManager.Instance != null ? ReputationManager.Instance.currentLevel : 1;
            summaryText.text = $"Selamat! Seluruh tugas desa telah diselesaikan (Level Desa: {villageLevel}).\nKamu bisa terus membangun desa atau memulai ulang permainan.";
        }

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }

        Time.timeScale = 0f;
    }

    // 1. Continue Building (Sandbox Mode)
    public void ContinueBuilding()
    {
        PlayClickSFX();

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }

        Time.timeScale = 1f;
    }

    // 2. Return to Main Menu
public void GoToMainMenu()
{
    PlayClickSFX();

    if (SaveManager.Instance != null && SaveManager.Instance.autoSaveOnQuit)
    {
        SaveManager.Instance.SaveGame();
    }

    Time.timeScale = 1f;
    SceneManager.LoadScene(mainMenuSceneName);
}

    // 3. Restart Current Level
    public void RestartGame()
    {
        PlayClickSFX();
        Time.timeScale = 1f;

        if (resetTutorialOnRestart)
        {
            PlayerPrefs.DeleteKey("VillageProgressiveTutorialStage");
            PlayerPrefs.Save();
        }
        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.DeleteSaveFile();
    }

        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void PlayClickSFX()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayClickSFX();
        }
    }

    [ContextMenu("Test Game Over Panel")]
    public void TestTriggerGameOver()
    {
        hasTriggered = false;
        TriggerGameOver();
    }
}
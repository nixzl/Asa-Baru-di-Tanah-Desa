using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class MainMenuManager : MonoBehaviour
{
    [Header("Scene Settings")]
    [Tooltip("Exact name of your gameplay scene in Build Settings (e.g. 'main').")]
    public string gameplaySceneName = "main";

    [Header("Menu Panels")]
    [Tooltip("Assign 'SettPanel' from the Canvas hierarchy.")]
    public GameObject settingsPanel;
    [Tooltip("Optional: Assign 'Credits' panel from the Canvas hierarchy.")]
    public GameObject creditsPanel;

    [Header("Save / Continue UI")]
    [Tooltip("Assign your 'LANJUTKAN' / Continue button here.")]
    public Button continueButton;
    public Color disabledTintColor = new Color(0.55f, 0.55f, 0.55f, 0.65f);

    private readonly Dictionary<Graphic, Color> originalButtonColors = new Dictionary<Graphic, Color>();
    private const string HAS_STARTED_GAME_KEY = "HasStartedNewGame";
    private string SaveFilePath => Path.Combine(Application.persistentDataPath, "village_save.json");

    void Awake()
    {
        if (continueButton == null)
        {
            Transform found = transform.Find("Continue");
            if (found != null) continueButton = found.GetComponent<Button>();
        }

        CacheContinueButtonColors();
    }

    void Start()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (creditsPanel != null) creditsPanel.SetActive(false);

        RefreshContinueButton();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (settingsPanel != null && settingsPanel.activeSelf)
            {
                CloseSettingsPanel();
            }
            else if (creditsPanel != null && creditsPanel.activeSelf)
            {
                CloseCreditsPanel();
            }
        }
    }

    public bool CanContinueGame()
    {
        bool hasStarted = PlayerPrefs.GetInt(HAS_STARTED_GAME_KEY, 0) == 1;
        if (!hasStarted || !File.Exists(SaveFilePath)) return false;

        FileInfo info = new FileInfo(SaveFilePath);
        return info.Length > 10;
    }

    private void CacheContinueButtonColors()
    {
        if (continueButton == null) return;

        originalButtonColors.Clear();
        foreach (Graphic g in continueButton.GetComponentsInChildren<Graphic>(true))
        {
            if (g != null && !originalButtonColors.ContainsKey(g))
            {
                originalButtonColors[g] = g.color;
            }
        }
    }

    public void RefreshContinueButton()
    {
        if (continueButton == null)
        {
            Debug.LogWarning("[MainMenuManager] Continue Button is not assigned in the Inspector!");
            return;
        }

        if (originalButtonColors.Count == 0)
        {
            CacheContinueButtonColors();
        }

        bool canContinue = CanContinueGame();
        continueButton.interactable = canContinue;

        ColorBlock colors = continueButton.colors;
        colors.disabledColor = disabledTintColor;
        continueButton.colors = colors;

        foreach (var pair in originalButtonColors)
        {
            if (pair.Key == null) continue;

            if (canContinue)
            {
                pair.Key.color = pair.Value;
            }
            else
            {
                float grey = pair.Value.grayscale * disabledTintColor.r;
                pair.Key.color = new Color(grey, grey, grey, pair.Value.a * disabledTintColor.a);
            }
        }
    }

    // --- SETTINGS & CREDITS PANELS ---
    public void OpenSettingsPanel()
    {
        if (creditsPanel != null) creditsPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(true);
    }

    public void CloseSettingsPanel()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    public void OpenCreditsPanel()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (creditsPanel != null) creditsPanel.SetActive(true);
    }

    public void CloseCreditsPanel()
    {
        if (creditsPanel != null) creditsPanel.SetActive(false);
    }

    // --- GAME START / CONTINUE / QUIT ---
    public void StartNewGame()
    {
        if (File.Exists(SaveFilePath))
        {
            File.Delete(SaveFilePath);
        }

        PlayerPrefs.DeleteKey("VillageProgressiveTutorialStage");
        PlayerPrefs.SetInt(HAS_STARTED_GAME_KEY, 1);
        PlayerPrefs.Save();

        SaveManager.LoadSaveOnSceneStart = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(gameplaySceneName);
    }

    public void StartGame()
    {
        StartNewGame();
    }

    public void ContinueGame()
    {
        if (!CanContinueGame()) return;

        SaveManager.LoadSaveOnSceneStart = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(gameplaySceneName);
    }

    public void QuitGame()
    {
        Application.Quit();
    }

    [ContextMenu("Reset All Save Data (Test First-Time Launch)")]
    public void DeleteSaveForTesting()
    {
        if (File.Exists(SaveFilePath))
        {
            File.Delete(SaveFilePath);
        }

        PlayerPrefs.DeleteKey(HAS_STARTED_GAME_KEY);
        PlayerPrefs.DeleteKey("VillageProgressiveTutorialStage");
        PlayerPrefs.Save();

        Debug.Log("[MainMenuManager] All save data cleared for first-time launch test.");
        RefreshContinueButton();
    }
}
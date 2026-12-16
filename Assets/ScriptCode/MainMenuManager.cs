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
    private string SaveFilePath => Path.Combine(Application.persistentDataPath, "village_save.json");

    void Awake()
    {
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
        if (continueButton == null) return;

        if (originalButtonColors.Count == 0)
        {
            CacheContinueButtonColors();
        }

        bool hasSave = File.Exists(SaveFilePath);
        continueButton.interactable = hasSave;

        ColorBlock colors = continueButton.colors;
        colors.disabledColor = disabledTintColor;
        continueButton.colors = colors;

        foreach (var pair in originalButtonColors)
        {
            if (pair.Key == null) continue;

            if (hasSave)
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
        if (!File.Exists(SaveFilePath)) return;

        SaveManager.LoadSaveOnSceneStart = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(gameplaySceneName);
    }

    public void QuitGame()
    {
        Application.Quit();
    }

    [ContextMenu("Delete Save File (Test Greyed Out)")]
    public void DeleteSaveForTesting()
    {
        if (File.Exists(SaveFilePath))
        {
            File.Delete(SaveFilePath);
            Debug.Log("[MainMenuManager] Save file deleted.");
        }
        RefreshContinueButton();
    }
}
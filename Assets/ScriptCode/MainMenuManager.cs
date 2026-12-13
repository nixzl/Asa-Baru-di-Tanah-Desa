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
        RefreshContinueButton();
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

        // Also update the Button's ColorBlock disabledColor so Unity doesn't override the tint
        ColorBlock colors = continueButton.colors;
        colors.disabledColor = disabledTintColor;
        continueButton.colors = colors;

        // Grey out every child Graphic (button background, icon, and TextMeshPro label)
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

    // Link to "MULAI" (New Game) — deletes old save and starts fresh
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

    // Alias so any button already pointing to StartGame() continues working
    public void StartGame()
    {
        StartNewGame();
    }

    // Link to "LANJUTKAN" (Continue) — loads village_save.json on scene start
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

    // Right-click MainMenuManager in the Inspector to test the greyed-out state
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
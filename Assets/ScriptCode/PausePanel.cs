using UnityEngine;
using UnityEngine.SceneManagement;

public class InventoryUIManager : MonoBehaviour
{
    public static InventoryUIManager Instance;

    [Header("Gameplay Panels")]
    public GameObject warehousePanel;
    public GameObject missionPanel;
    public GameObject workerPanel;
    public GameObject buildMenuPanel;

    [Header("Pause & Settings Panels")]
    public GameObject pausePanel;
    public GameObject settingsPanel;

    public bool IsAnyPanelOpen =>
        (warehousePanel != null && warehousePanel.activeSelf) ||
        (missionPanel != null && missionPanel.activeSelf) ||
        (workerPanel != null && workerPanel.activeSelf) ||
        (buildMenuPanel != null && buildMenuPanel.activeSelf) ||
        (pausePanel != null && pausePanel.activeSelf) ||
        (settingsPanel != null && settingsPanel.activeSelf);

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(false);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            HandleEscapeKey();
        }
    }

    private void HandleEscapeKey()
    {
        // 1. Close any open sub-panel or gameplay panel first
        if (settingsPanel != null && settingsPanel.activeSelf)
        {
            CloseSettingsPanel();
        }
        else if (warehousePanel != null && warehousePanel.activeSelf)
        {
            CloseWarehouse();
        }
        else if (missionPanel != null && missionPanel.activeSelf)
        {
            CloseMissions();
        }
        else if (workerPanel != null && workerPanel.activeSelf)
        {
            CloseWorkerPanel();
        }
        else if (buildMenuPanel != null && buildMenuPanel.activeSelf)
        {
            CloseBuildMenu();
        }
        // 2. Otherwise toggle the Pause Panel
        else if (pausePanel != null && pausePanel.activeSelf)
        {
            ClosePausePanel();
        }
        else
        {
            OpenPausePanel();
        }
    }

    // --- Warehouse ---
    public void OpenWarehouse()
    {
        if (warehousePanel != null) warehousePanel.SetActive(true);
        Time.timeScale = 0f;
    }

    public void CloseWarehouse()
    {
        if (warehousePanel != null) warehousePanel.SetActive(false);
        Time.timeScale = 1f;
    }

    // --- Missions ---
    public void OpenMissions()
    {
        if (missionPanel != null) missionPanel.SetActive(true);
        Time.timeScale = 0f;
    }

    public void CloseMissions()
    {
        if (missionPanel != null) missionPanel.SetActive(false);
        Time.timeScale = 1f;
    }

    // --- Worker & Build Menu ---
    public void OpenWorkerPanel()
    {
        if (workerPanel != null) workerPanel.SetActive(true);
        Time.timeScale = 0f;
    }

    public void CloseWorkerPanel()
    {
        if (workerPanel != null) workerPanel.SetActive(false);
        Time.timeScale = 1f;
    }

    public void OpenBuildMenu()
    {
        if (buildMenuPanel != null) buildMenuPanel.SetActive(true);
        Time.timeScale = 0f;
    }

    public void CloseBuildMenu()
    {
        if (buildMenuPanel != null) buildMenuPanel.SetActive(false);
        Time.timeScale = 1f;
    }

    // --- Pause & Settings ---
    public void OpenPausePanel()
    {
        if (pausePanel != null) pausePanel.SetActive(true);
        Time.timeScale = 0f;
    }

    public void ClosePausePanel()
    {
        if (pausePanel != null) pausePanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
        Time.timeScale = 1f;
    }

    public void OpenSettingsPanel()
    {
        if (settingsPanel != null) settingsPanel.SetActive(true);
        if (pausePanel != null) pausePanel.SetActive(false);
        Time.timeScale = 0f;
    }

    public void CloseSettingsPanel()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(true);
        Time.timeScale = 0f;
    }

    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }
}
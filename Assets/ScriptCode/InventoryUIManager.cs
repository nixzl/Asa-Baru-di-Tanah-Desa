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
    public GameObject dialoguePanel;

    [Header("Pause & Settings Panels")]
    public GameObject pausePanel;
    public GameObject settingsPanel;

    public bool IsAnyPanelOpen =>
        (warehousePanel != null && warehousePanel.activeSelf) ||
        (missionPanel != null && missionPanel.activeSelf) ||
        (workerPanel != null && workerPanel.activeSelf) ||
        (buildMenuPanel != null && buildMenuPanel.activeSelf) ||
        (dialoguePanel != null && dialoguePanel.activeSelf) ||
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
        // Do not open pause on top of active NPC dialogue
        if (dialoguePanel != null && dialoguePanel.activeSelf)
        {
            Debug.Log("[InventoryUIManager] Esc ignored because DialoguePanelUI is active.");
            return;
        }

        // 1. Cancel active building placement first and consume Esc so Pause does not open
        if (BuildingPlacer.Instance != null &&
        (BuildingPlacer.Instance.IsPlacing || BuildingPlacer.Instance.WasCanceledThisFrame))
        {
            Debug.Log("[InventoryUIManager] Esc canceled building placement.");
            if (BuildingPlacer.Instance.IsPlacing)
        {
            BuildingPlacer.Instance.CancelPlacement();
        }
    return;
    }

        // 2. Close the Build Menu cleanly (resets button animation & exits Drone View)
        if ((BuildMenuManager.Instance != null && BuildMenuManager.Instance.isMenuOpen) ||
            (buildMenuPanel != null && buildMenuPanel.activeSelf))
        {
            Debug.Log("[InventoryUIManager] Esc closed BuildMenuPanel.");
            CloseBuildMenu();
            return;
        }

        // 3. Close any other open sub-panel or gameplay panel
        if (settingsPanel != null && settingsPanel.activeSelf)
        {
            Debug.Log("[InventoryUIManager] Esc closed SettingsPanel.");
            CloseSettingsPanel();
        }
        else if (warehousePanel != null && warehousePanel.activeSelf)
        {
            Debug.Log("[InventoryUIManager] Esc closed WarehousePanel.");
            CloseWarehouse();
        }
        else if (missionPanel != null && missionPanel.activeSelf)
        {
            Debug.Log("[InventoryUIManager] Esc closed MissionPanel.");
            CloseMissions();
        }
        else if (workerPanel != null && workerPanel.activeSelf)
        {
            Debug.Log("[InventoryUIManager] Esc closed WorkerPanel.");
            CloseWorkerPanel();
        }
        // 4. Otherwise toggle the Pause Panel
        else if (pausePanel != null && pausePanel.activeSelf)
        {
            ClosePausePanel();
        }
        else
        {
            OpenPausePanel();
        }
    }

    // Warehouse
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

    // Missions
    public void OpenMissions()
    {
        if (missionPanel != null) missionPanel.SetActive(true);
        Time.timeScale = 0f;

        if (QuestManager.Instance != null)
            QuestManager.Instance.OnMissionPanelOpened();

        if (TutorialManager.Instance != null)
            TutorialManager.Instance.OnMissionPanelOpened();
    }

    public void CloseMissions()
    {
        if (missionPanel != null) missionPanel.SetActive(false);
        Time.timeScale = 1f;
        if (TutorialManager.Instance != null) TutorialManager.Instance.OnMissionPanelClosed();
    }

    // Worker & Build Menu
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
        if (BuildMenuManager.Instance != null)
        {
            BuildMenuManager.Instance.CloseBuildMenu(hidePanelImmediately: true);
        }
        else if (buildMenuPanel != null)
        {
            buildMenuPanel.SetActive(false);
        }

        Time.timeScale = 1f;
    }

    // Pause & Settings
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
        if (SaveManager.Instance != null && SaveManager.Instance.autoSaveOnQuit)
        {
            SaveManager.Instance.SaveGame();
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }
}
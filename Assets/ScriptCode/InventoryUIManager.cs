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
    [Tooltip("Full-screen Image placed right above SettPanelUI & PausePanelUI with Raycast Target ON.")]
    public GameObject pauseInputBlocker;

    public bool IsPauseOrSettingsOpen =>
        (pausePanel != null && pausePanel.activeInHierarchy) ||
        (settingsPanel != null && settingsPanel.activeInHierarchy);

    public bool IsGameplayMenuOpen =>
        (warehousePanel != null && warehousePanel.activeSelf) ||
        (missionPanel != null && missionPanel.activeSelf) ||
        (workerPanel != null && workerPanel.activeSelf) ||
        (buildMenuPanel != null && buildMenuPanel.activeSelf);

    public bool IsAnyPanelOpen =>
        IsGameplayMenuOpen ||
        (dialoguePanel != null && dialoguePanel.activeSelf) ||
        IsPauseOrSettingsOpen;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(false);
        UpdatePauseBlocker();
    }

    void Update()
    {
        // Keep blocker synced even if another button toggles pausePanel/settingsPanel directly
        if (pauseInputBlocker != null && pauseInputBlocker.activeSelf != IsPauseOrSettingsOpen)
        {
            pauseInputBlocker.SetActive(IsPauseOrSettingsOpen);
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            HandleEscapeKey();
        }
    }

    private void UpdatePauseBlocker()
    {
        if (pauseInputBlocker != null)
        {
            pauseInputBlocker.SetActive(IsPauseOrSettingsOpen);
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

        // 1. Always close Settings or Pause first if they are open on top
        if (settingsPanel != null && settingsPanel.activeSelf)
        {
            Debug.Log("[InventoryUIManager] Esc closed SettingsPanel.");
            CloseSettingsPanel();
            return;
        }

        if (pausePanel != null && pausePanel.activeSelf)
        {
            Debug.Log("[InventoryUIManager] Esc closed PausePanel.");
            ClosePausePanel();
            return;
        }

        // 2. Cancel active building placement and consume Esc so Pause does not open
        if (BuildingPlacer.Instance != null &&
            (BuildingPlacer.Instance.IsPlacing || BuildingPlacer.Instance.WasCanceledThisFrame))
        {
            if (BuildingPlacer.Instance.IsPlacing)
            {
                BuildingPlacer.Instance.CancelPlacement();
            }
            return;
        }

        // 3. Close the Build Menu cleanly (resets button animation & exits Drone View)
        if ((BuildMenuManager.Instance != null && BuildMenuManager.Instance.isMenuOpen) ||
            (buildMenuPanel != null && buildMenuPanel.activeSelf))
        {
            Debug.Log("[InventoryUIManager] Esc closed BuildMenuPanel.");
            CloseBuildMenu();
            return;
        }

        // 4. Close any other open gameplay panel
        if (warehousePanel != null && warehousePanel.activeSelf)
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
        // 5. Otherwise open the Pause Panel
        else
        {
            OpenPausePanel();
        }
    }

    // Warehouse
    public void OpenWarehouse()
    {
        if (IsPauseOrSettingsOpen) return;
        if (warehousePanel != null) warehousePanel.SetActive(true);
        Time.timeScale = 0f;
    }

    public void CloseWarehouse()
    {
        if (warehousePanel != null) warehousePanel.SetActive(false);
        Time.timeScale = IsAnyPanelOpen ? 0f : 1f;
    }

    // Missions
    public void OpenMissions()
    {
        if (IsPauseOrSettingsOpen) return;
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
        Time.timeScale = IsAnyPanelOpen ? 0f : 1f;
        if (TutorialManager.Instance != null) TutorialManager.Instance.OnMissionPanelClosed();
    }

    // Worker & Build Menu
    public void OpenWorkerPanel()
    {
        if (IsPauseOrSettingsOpen) return;
        if (workerPanel != null) workerPanel.SetActive(true);
        Time.timeScale = 0f;
    }

    public void CloseWorkerPanel()
    {
        if (workerPanel != null) workerPanel.SetActive(false);
        Time.timeScale = IsAnyPanelOpen ? 0f : 1f;
    }

    public void OpenBuildMenu()
    {
        if (IsPauseOrSettingsOpen) return;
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

        Time.timeScale = IsAnyPanelOpen ? 0f : 1f;
    }

    // Pause & Settings
    public void OpenPausePanel()
    {
        if (pausePanel != null) pausePanel.SetActive(true);
        UpdatePauseBlocker();
        Time.timeScale = 0f;
    }

    public void ClosePausePanel()
    {
        if (pausePanel != null) pausePanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
        UpdatePauseBlocker();
        Time.timeScale = IsGameplayMenuOpen ? 0f : 1f;
    }

    public void OpenSettingsPanel()
    {
        if (settingsPanel != null) settingsPanel.SetActive(true);
        if (pausePanel != null) pausePanel.SetActive(false);
        UpdatePauseBlocker();
        Time.timeScale = 0f;
    }

    public void CloseSettingsPanel()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(true);
        UpdatePauseBlocker();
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
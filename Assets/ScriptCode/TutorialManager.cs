using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class TutorialManager : MonoBehaviour
{
    public enum TutorialStage
    {
        Step1_WelcomeAndMove = 0,         // Welcome + click ground to move
        Step4_PointToMissionButton = 1,   // Reappear after delay + point to Mission button
        Step7A_HighlightMissionList = 2,  // Highlight SidebarScroll (Mission list)
        Step7B_HighlightDescription = 3,  // Highlight Desc & Progress
        Step7C_HighlightActionButton = 4, // Highlight Oke / Give button
        Step7D_HighlightTracker = 5,      // NEW: Highlight HUD Mission Tracker
        WaitingForFirstClear = 6,         // Hidden while player completes & claims first mission
        Step8_PointToNPC = 7,             // Point to NPC after first mission is cleared
        Step10_ElaborateNPC = 8,          // Elaborate after interacting with NPC
        Step11_ConstructBuilding = 9,     // NEW: Highlight Build button & explain construction
        Step12_AssignWorkers = 10,        // NEW: Explain clicking building & assigning workers
        Step13_ReputationSystem = 11,     // NEW: Highlight Reputation bar & explain leveling
        Step14_Cleared = 12               // Tutorial cleared & saved
    }

    public static TutorialManager Instance;

    [Header("Tutorial Panel UI")]
    public GameObject tutorialPanel;
    public CanvasGroup tutorialCanvasGroup;
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI bodyText;
    public Button nextButton;
    public TextMeshProUGUI nextButtonText;

    [Header("Mission Panel Highlight Targets")]
    public RectTransform missionButtonTarget;       // Canvas / MissionButt
    public RectTransform missionListTarget;         // MisiPanelUI / SidebarScroll
    public RectTransform missionDescriptionTarget;  // MisiPanelUI / Desc
    public RectTransform missionActionButtonTarget; // MisiPanelUI / Button

    [Header("Extended Tutorial Targets")]
    public RectTransform missionTrackerTarget;      // Canvas / Tracker
    public RectTransform buildButtonTarget;         // Canvas / ActionButt (Build button)
    public RectTransform reputationBarTarget;       // Canvas / ProgressBarUI (or Lv. bar)

    [Header("Pointers & Highlight Frame")]
    [Tooltip("Border Image inside Canvas (Raycast Target OFF) that wraps around the highlighted UI element.")]
    public RectTransform highlightFrame;
    [Tooltip("Arrow Image inside Canvas (Raycast Target OFF) that points at the active UI target.")]
    public RectTransform uiPointerArrow;
    public Vector2 uiArrowOffset = new Vector2(0f, 55f);

    [Header("Adaptive Panel Positioning")]
    public bool useAdaptivePositioning = true;
    public float panelMoveSpeed = 12f;
    public Vector2 defaultPanelPos = new Vector2(0f, 25f);
    public Vector2 listHighlightPanelPos = new Vector2(140f, 25f);
    public Vector2 descHighlightPanelPos = new Vector2(140f, 25f);
    public Vector2 buttonHighlightPanelPos = new Vector2(-150f, 10f);

    [Header("World NPC Pointer")]
    public Transform targetNPC;
    public RectTransform npcPointerArrow;
    public Vector3 npcWorldOffset = new Vector3(0f, 2.6f, 0f);

    [Header("Timing Settings")]
    public float delayBeforeMissionPrompt = 1.5f;
    public float delayAfterMissionOpen = 0.25f;
    public float finalElaborationDuration = 8.0f;
    public float fadeSpeed = 8f;

    private TutorialStage currentStage = TutorialStage.Step1_WelcomeAndMove;
    private bool isPanelVisible = false;
    private bool wasPaused = false;
    private float autoClearTimer = -1f;
    private int lastNextClickFrame = -1;
    private Coroutine delayedStepCoroutine;
    private RectTransform tutorialPanelRect;

    private const string TUTORIAL_SAVE_KEY = "VillageProgressiveTutorialStage";

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        if (tutorialPanel != null)
        {
            tutorialPanelRect = tutorialPanel.GetComponent<RectTransform>();
        }
    }

    void Start()
    {
        if (nextButton != null)
        {
            nextButton.onClick.RemoveListener(OnNextButtonClicked);
            nextButton.onClick.AddListener(OnNextButtonClicked);
        }

        int saved = PlayerPrefs.GetInt(TUTORIAL_SAVE_KEY, 0);
        currentStage = (TutorialStage)Mathf.Clamp(saved, 0, (int)TutorialStage.Step14_Cleared);

        HideAllHighlights();

        if (tutorialCanvasGroup != null)
        {
            tutorialCanvasGroup.alpha = 0f;
            tutorialCanvasGroup.blocksRaycasts = false;
        }

        if (currentStage == TutorialStage.Step14_Cleared)
        {
            if (tutorialPanel != null) tutorialPanel.SetActive(false);
            return;
        }

        if (currentStage != TutorialStage.WaitingForFirstClear)
        {
            ShowStage(currentStage);
        }
    }

    void Update()
    {
        // Hide the tutorial completely while Pause or Settings is open, then restore when closed
        if (IsPauseOpen())
        {
            wasPaused = true;
            HideForPause();
            return;
        }

        if (wasPaused)
        {
            wasPaused = false;
            RestoreAfterPause();
        }

        UpdatePanelFade();
        UpdateAdaptivePanelPosition();
        UpdateHighlightsAndPointers();

        // Step 3: Player clicks on the ground -> hide tutorial panel, then prompt Mission button
        if (currentStage == TutorialStage.Step1_WelcomeAndMove && isPanelVisible)
        {
            if (Input.GetMouseButtonDown(0) && !IsPointerOverUI())
            {
                HidePanel();
                SaveStage(TutorialStage.Step4_PointToMissionButton);
                StartDelayedStage(delayBeforeMissionPrompt, TutorialStage.Step4_PointToMissionButton);
            }
        }

        // Auto-clear after final Reputation explanation timer finishes
        if (currentStage == TutorialStage.Step13_ReputationSystem && isPanelVisible && autoClearTimer > 0f)
        {
            autoClearTimer -= Time.unscaledDeltaTime;
            if (autoClearTimer <= 0f)
            {
                ClearTutorial();
            }
        }
    }

    private bool IsPauseOpen()
    {
        if (InventoryUIManager.Instance == null) return false;

        bool pauseActive = InventoryUIManager.Instance.pausePanel != null &&
                           InventoryUIManager.Instance.pausePanel.activeInHierarchy;
        bool settingsActive = InventoryUIManager.Instance.settingsPanel != null &&
                              InventoryUIManager.Instance.settingsPanel.activeInHierarchy;

        return pauseActive || settingsActive;
    }

    private void HideForPause()
    {
        HideAllHighlights();

        if (tutorialPanel != null && tutorialPanel.activeSelf)
        {
            tutorialPanel.SetActive(false);
        }

        if (tutorialCanvasGroup != null)
        {
            tutorialCanvasGroup.alpha = 0f;
            tutorialCanvasGroup.blocksRaycasts = false;
        }
    }

    private void RestoreAfterPause()
    {
        if (!isPanelVisible || currentStage == TutorialStage.Step14_Cleared) return;

        if (tutorialPanel != null && !tutorialPanel.activeSelf)
        {
            tutorialPanel.SetActive(true);
        }

        if (tutorialCanvasGroup != null)
        {
            tutorialCanvasGroup.alpha = 1f;
            tutorialCanvasGroup.blocksRaycasts = true;
        }

        if (tutorialPanelRect != null)
        {
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(tutorialPanelRect);
        }
    }

    private bool IsPointerOverUI()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }

    private void UpdatePanelFade()
    {
        if (tutorialCanvasGroup == null) return;

        float targetAlpha = isPanelVisible ? 1f : 0f;
        tutorialCanvasGroup.alpha = Mathf.MoveTowards(
            tutorialCanvasGroup.alpha,
            targetAlpha,
            Time.unscaledDeltaTime * fadeSpeed
        );

        tutorialCanvasGroup.blocksRaycasts = isPanelVisible;
    }

    private void UpdateAdaptivePanelPosition()
    {
        if (!useAdaptivePositioning || tutorialPanelRect == null || !isPanelVisible) return;

        Vector2 targetPos = defaultPanelPos;
        switch (currentStage)
        {
            case TutorialStage.Step7A_HighlightMissionList:
                targetPos = listHighlightPanelPos;
                break;
            case TutorialStage.Step7B_HighlightDescription:
                targetPos = descHighlightPanelPos;
                break;
            case TutorialStage.Step7C_HighlightActionButton:
                targetPos = buttonHighlightPanelPos;
                break;
        }

        tutorialPanelRect.anchoredPosition = Vector2.Lerp(
            tutorialPanelRect.anchoredPosition,
            targetPos,
            Time.unscaledDeltaTime * panelMoveSpeed
        );
    }

    private void UpdateHighlightsAndPointers()
    {
        float bob = Mathf.Sin(Time.unscaledTime * 5f) * 8f;
        RectTransform activeTarget = GetCurrentUITarget();

        if (highlightFrame != null)
        {
            bool showHighlight = isPanelVisible && activeTarget != null && activeTarget.gameObject.activeInHierarchy;
            highlightFrame.gameObject.SetActive(showHighlight);
            if (showHighlight)
            {
                SnapHighlightTo(activeTarget);
            }
        }

        if (uiPointerArrow != null)
        {
            bool showArrow = isPanelVisible && activeTarget != null && activeTarget.gameObject.activeInHierarchy;
            uiPointerArrow.gameObject.SetActive(showArrow);
            if (showArrow)
            {
                Vector3[] corners = new Vector3[4];
                activeTarget.GetWorldCorners(corners);
                Vector3 topCenter = (corners[1] + corners[2]) * 0.5f;
                uiPointerArrow.position = topCenter + new Vector3(uiArrowOffset.x, uiArrowOffset.y + bob, 0f);
            }
        }

        if (npcPointerArrow != null)
        {
            bool showNPCArrow = (currentStage == TutorialStage.Step8_PointToNPC &&
                                 targetNPC != null &&
                                 targetNPC.gameObject.activeInHierarchy &&
                                 Camera.main != null);
            npcPointerArrow.gameObject.SetActive(showNPCArrow);

            if (showNPCArrow)
            {
                Vector3 screenPos = Camera.main.WorldToScreenPoint(targetNPC.position + npcWorldOffset);
                if (screenPos.z < 0f) screenPos *= -1f;

                screenPos.x = Mathf.Clamp(screenPos.x, 50f, Screen.width - 50f);
                screenPos.y = Mathf.Clamp(screenPos.y + bob, 50f, Screen.height - 50f);
                screenPos.z = 0f;

                npcPointerArrow.position = screenPos;
            }
        }
    }

    private RectTransform GetCurrentUITarget()
    {
        switch (currentStage)
        {
            case TutorialStage.Step4_PointToMissionButton:  return missionButtonTarget;
            case TutorialStage.Step7A_HighlightMissionList: return missionListTarget;
            case TutorialStage.Step7B_HighlightDescription: return missionDescriptionTarget;
            case TutorialStage.Step7C_HighlightActionButton:return missionActionButtonTarget;
            case TutorialStage.Step7D_HighlightTracker:     return missionTrackerTarget;
            case TutorialStage.Step11_ConstructBuilding:    return buildButtonTarget;
            case TutorialStage.Step13_ReputationSystem:     return reputationBarTarget;
            default: return null;
        }
    }

    private void SnapHighlightTo(RectTransform target)
    {
        RectTransform parentRect = highlightFrame.parent as RectTransform;
        if (parentRect == null || target == null) return;

        Vector3[] worldCorners = new Vector3[4];
        target.GetWorldCorners(worldCorners);

        Vector2 min = parentRect.InverseTransformPoint(worldCorners[0]);
        Vector2 max = parentRect.InverseTransformPoint(worldCorners[2]);

        Vector2 padding = new Vector2(12f, 12f);
        highlightFrame.anchoredPosition = (min + max) * 0.5f;
        highlightFrame.sizeDelta = (max - min) + padding;
    }

    //  GAMEPLAY HOOKS 

    public void OnMissionPanelOpened()
    {
        if (currentStage == TutorialStage.Step14_Cleared) return;

        if (currentStage == TutorialStage.Step1_WelcomeAndMove ||
            currentStage == TutorialStage.Step4_PointToMissionButton)
        {
            StopDelayedCoroutine();
            HidePanel();
            SaveStage(TutorialStage.Step7A_HighlightMissionList);
            StartDelayedStage(delayAfterMissionOpen, TutorialStage.Step7A_HighlightMissionList);
        }
    }

    // Closing MisiPanelUI during the tour immediately highlights the HUD Tracker
    public void OnMissionPanelClosed()
    {
        if (currentStage == TutorialStage.Step7A_HighlightMissionList ||
            currentStage == TutorialStage.Step7B_HighlightDescription ||
            currentStage == TutorialStage.Step7C_HighlightActionButton)
        {
            StopDelayedCoroutine();
            ShowStage(TutorialStage.Step7D_HighlightTracker);
        }
    }

    public void OnFirstMissionCleared()
    {
        if (currentStage == TutorialStage.Step14_Cleared) return;

        if ((int)currentStage <= (int)TutorialStage.WaitingForFirstClear)
        {
            StopDelayedCoroutine();
            ShowStage(TutorialStage.Step8_PointToNPC);
        }
    }

    public void OnNPCInteracted()
    {
        if (currentStage == TutorialStage.Step8_PointToNPC)
        {
            StopDelayedCoroutine();
            HideAllHighlights();
            ShowStage(TutorialStage.Step10_ElaborateNPC);
        }
    }

    // Called from QuestManager.OnBuildingConstructed
    public void OnBuildingConstructed()
    {
        if (currentStage == TutorialStage.Step11_ConstructBuilding)
        {
            StopDelayedCoroutine();
            ShowStage(TutorialStage.Step12_AssignWorkers);
        }
    }

    // Called from QuestManager.OnWorkerAssigned
    public void OnWorkerAssigned()
    {
        if (currentStage == TutorialStage.Step12_AssignWorkers)
        {
            StopDelayedCoroutine();
            ShowStage(TutorialStage.Step13_ReputationSystem);
        }
    }

    // Advances one step per click (frame-guarded)
    public void OnNextButtonClicked()
    {
        if (lastNextClickFrame == Time.frameCount) return;
        lastNextClickFrame = Time.frameCount;

        switch (currentStage)
        {
            case TutorialStage.Step7A_HighlightMissionList:
                ShowStage(TutorialStage.Step7B_HighlightDescription);
                break;

            case TutorialStage.Step7B_HighlightDescription:
                ShowStage(TutorialStage.Step7C_HighlightActionButton);
                break;

            case TutorialStage.Step7C_HighlightActionButton:
                // Close MisiPanelUI so the HUD Tracker behind it is clearly visible
                if (InventoryUIManager.Instance != null)
                {
                    InventoryUIManager.Instance.CloseMissions();
                }
                else
                {
                    ShowStage(TutorialStage.Step7D_HighlightTracker);
                }
                break;

            case TutorialStage.Step7D_HighlightTracker:
                HidePanel();
                SaveStage(TutorialStage.WaitingForFirstClear);
                break;

            case TutorialStage.Step10_ElaborateNPC:
                ShowStage(TutorialStage.Step11_ConstructBuilding);
                break;

            case TutorialStage.Step11_ConstructBuilding:
                ShowStage(TutorialStage.Step12_AssignWorkers);
                break;

            case TutorialStage.Step12_AssignWorkers:
                ShowStage(TutorialStage.Step13_ReputationSystem);
                break;

            case TutorialStage.Step13_ReputationSystem:
                ClearTutorial();
                break;
        }
    }

    // INTERNAL STATE & UI CONTROL

    private void ShowStage(TutorialStage stage)
    {
        SaveStage(stage);

        isPanelVisible = true;
        autoClearTimer = -1f;

        if (tutorialPanel != null)
        {
            tutorialPanel.SetActive(!IsPauseOpen());
        }

        bool showNextBtn = false;
        string btnLabel = "Lanjut";

        switch (stage)
        {
            case TutorialStage.Step1_WelcomeAndMove:
                SetText(
                    "Selamat Datang di Desa!",
                    "Untuk memulai, klik pada tanah untuk menggerakkan karaktermu."
                );
                break;

            case TutorialStage.Step4_PointToMissionButton:
                SetText(
                    "Buka Daftar Misi",
                    "Klik tombol Misi yang ditunjuk panah untuk melihat daftar tugasmu."
                );
                break;

            case TutorialStage.Step7A_HighlightMissionList:
                SetText(
                    "1/4 • Daftar Misi",
                    "Ini adalah daftar Misi Utama dan Misi Sampingan. Pilih misi di sini untuk melihat detailnya."
                );
                showNextBtn = true;
                break;

            case TutorialStage.Step7B_HighlightDescription:
                SetText(
                    "2/4 • Deskripsi & Target",
                    "Bagian ini menjelaskan cerita misi, target yang harus diselesaikan, serta hadiah yang akan kamu dapat."
                );
                showNextBtn = true;
                break;

            case TutorialStage.Step7C_HighlightActionButton:
                SetText(
                    "3/4 • Tombol Klaim",
                    "Setelah target misi tercapai, tekan tombol 'Oke' (atau 'Give') untuk mengambil hadiah!"
                );
                showNextBtn = true;
                break;

            case TutorialStage.Step7D_HighlightTracker:
                SetText(
                    "4/4 • Panel Tracker Misi",
                    "Panel di pojok ini menampilkan progres misi aktif secara langsung tanpa perlu membuka menu Misi."
                );
                showNextBtn = true;
                btnLabel = "Mulai Misi";
                break;

            case TutorialStage.Step8_PointToNPC:
                SetText(
                    "Misi Pertama Selesai!",
                    "Sekarang dekati dan bicara dengan warga desa yang ditunjuk panah untuk mengambil misi berikutnya."
                );
                break;

            case TutorialStage.Step10_ElaborateNPC:
                SetText(
                    "Misi dari Warga Desa",
                    "Warga desa memiliki berbagai Misi dan selalu muncul di sekitar lapangan hijau. Selesaikan misi mereka untuk membangun desa!"
                );
                showNextBtn = true;
                break;

            case TutorialStage.Step11_ConstructBuilding:
                SetText(
                    "Membangun Fasilitas",
                    "Tekan tombol Build yang ditunjuk panah, pilih bangunan seperti Ladang atau Pabrik, lalu klik area kosong untuk membangun."
                );
                showNextBtn = true;
                break;

            case TutorialStage.Step12_AssignWorkers:
                SetText(
                    "Menugaskan Pekerja",
                    "Klik bangunan produksi yang sudah berdiri, atur jumlah pekerja dan durasi kerja (1–5 menit), lalu tekan MULAI."
                );
                showNextBtn = true;
                break;

            case TutorialStage.Step13_ReputationSystem:
                SetText(
                    "Sistem Reputasi Desa",
                    "Setiap misi yang selesai menambah Reputasi dan menaikkan Level desa. Reputasi tinggi membuka perkembangan desa lebih lanjut!"
                );
                showNextBtn = true;
                btnLabel = "Selesai";
                autoClearTimer = finalElaborationDuration;
                break;
        }

        if (nextButton != null) nextButton.gameObject.SetActive(showNextBtn);
        if (nextButtonText != null) nextButtonText.text = btnLabel;

        if (tutorialPanelRect != null && !IsPauseOpen())
        {
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(tutorialPanelRect);
        }
    }

    private void SetText(string title, string body)
    {
        if (titleText != null) titleText.text = title;
        if (bodyText != null) bodyText.text = body;
    }

    private void HidePanel()
    {
        isPanelVisible = false;
        HideAllHighlights();

        if (tutorialCanvasGroup == null && tutorialPanel != null)
        {
            tutorialPanel.SetActive(false);
        }
    }

    private void HideAllHighlights()
    {
        if (highlightFrame != null && highlightFrame.gameObject.activeSelf)
            highlightFrame.gameObject.SetActive(false);
        if (uiPointerArrow != null && uiPointerArrow.gameObject.activeSelf)
            uiPointerArrow.gameObject.SetActive(false);
        if (npcPointerArrow != null && npcPointerArrow.gameObject.activeSelf)
            npcPointerArrow.gameObject.SetActive(false);
    }

    private void StartDelayedStage(float delay, TutorialStage nextStage)
    {
        StopDelayedCoroutine();
        delayedStepCoroutine = StartCoroutine(DelayedShowRoutine(delay, nextStage));
    }

    private void StopDelayedCoroutine()
    {
        if (delayedStepCoroutine != null)
        {
            StopCoroutine(delayedStepCoroutine);
            delayedStepCoroutine = null;
        }
    }

    private IEnumerator DelayedShowRoutine(float delay, TutorialStage nextStage)
    {
        float elapsed = 0f;
        while (elapsed < delay)
        {
            if (!IsPauseOpen())
            {
                elapsed += Time.unscaledDeltaTime;
            }
            yield return null;
        }

        delayedStepCoroutine = null;
        ShowStage(nextStage);
    }

    public void ClearTutorial()
    {
        StopDelayedCoroutine();
        HidePanel();
        SaveStage(TutorialStage.Step14_Cleared);
        if (tutorialPanel != null) tutorialPanel.SetActive(false);
    }

    private void SaveStage(TutorialStage stage)
    {
        currentStage = stage;
        PlayerPrefs.SetInt(TUTORIAL_SAVE_KEY, (int)stage);
        PlayerPrefs.Save();
    }

    [ContextMenu("Reset Tutorial")]
    public void ResetTutorial()
    {
        StopDelayedCoroutine();
        PlayerPrefs.DeleteKey(TUTORIAL_SAVE_KEY);
        ShowStage(TutorialStage.Step1_WelcomeAndMove);
        Debug.Log("[TutorialManager] Tutorial reset to Step 1.");
    }
}
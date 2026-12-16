using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public enum QuestCategory { MisiUtama, MisiSampingan }
public enum QuestType { CollectResource, BuildBuilding, DeliverToNPC, AssignWorker }

[System.Serializable]
public class QuestObjective
{
    public QuestType objectiveType = QuestType.CollectResource;
    public ResourceCategory targetResource = ResourceCategory.Wood;
    public string targetBuildingName = "House";
    public int targetAmount = 10;
    [HideInInspector] public int currentAmount = 0;

    public bool IsObjectiveComplete()
    {
        if (objectiveType == QuestType.DeliverToNPC && ResourceManager.Instance != null)
        {
            return ResourceManager.Instance.HasResource(targetResource, targetAmount);
        }
        return currentAmount >= targetAmount;
    }

    public int GetDisplayAmount(bool questLockedState)
    {
        if (objectiveType == QuestType.DeliverToNPC && !questLockedState && ResourceManager.Instance != null)
        {
            switch (targetResource)
            {
                case ResourceCategory.Stone: return Mathf.Min(ResourceManager.Instance.currentRock, targetAmount);
                case ResourceCategory.Wood:  return Mathf.Min(ResourceManager.Instance.currentWood, targetAmount);
                case ResourceCategory.Wheat: return Mathf.Min(ResourceManager.Instance.currentWheat, targetAmount);
            }
        }
        return Mathf.Min(currentAmount, targetAmount);
    }

    public string GetProgressLine(bool questLockedState)
    {
        int display = GetDisplayAmount(questLockedState);
        switch (objectiveType)
        {
            case QuestType.CollectResource:
                return $"Kumpulkan {targetResource}: {display}/{targetAmount}";
            case QuestType.BuildBuilding:
                return $"Bangun {targetBuildingName}: {display}/{targetAmount}";
            case QuestType.DeliverToNPC:
                return $"Antarkan {targetResource}: {display}/{targetAmount}";
            case QuestType.AssignWorker:
                return $"Tugaskan Pekerja ({targetBuildingName}): {display}/{targetAmount}";
            default:
                return $"• Progresi: {display}/{targetAmount}";
        }
    }
}

[System.Serializable]
public class Quest
{
    public string questTitle = "Kumpulkan Bahan";
    public QuestCategory category = QuestCategory.MisiUtama;

    [TextArea] public string description = "Gather Wood, Stone, and Wheat for the village.";

    [Header("Prerequisite (Optional)")]
    [Tooltip("Exact Quest Title of another mission that must be completed before this one can start or progress.")]
    public string prerequisiteQuestTitle = "";

    [Header("Objectives (Add 1 or Multiple Requests)")]
    public List<QuestObjective> objectives = new List<QuestObjective>();

    [Header("Time Limit (Optional)")]
    public bool hasTimeLimit = false;
    public float timeLimitSeconds = 120f;
    [HideInInspector] public float remainingTime = 0f;
    [HideInInspector] public bool isFailed = false;

    [Header("Rewards")]
    public float reputationReward = 50f;
    public int rockReward = 10;
    public int woodReward = 10;
    public int wheatReward = 0;

    [Header("Side Mission Despawn")]
    public bool despawnNPCWithTransition = false;

    [HideInInspector] public bool isCompleted = false;
    [HideInInspector] public bool isClaimed = false;
    [HideInInspector] public bool isViewed = false;
    [HideInInspector] public QuestNPC ownerNPC;

    public bool AreAllObjectivesComplete()
    {
        if (objectives == null || objectives.Count == 0) return false;

        foreach (QuestObjective obj in objectives)
        {
            if (!obj.IsObjectiveComplete()) return false;
        }
        return true;
    }

    public bool HasDeliveryObjective()
    {
        if (objectives == null) return false;

        foreach (QuestObjective obj in objectives)
        {
            if (obj.objectiveType == QuestType.DeliverToNPC) return true;
        }
        return false;
    }
}

public class QuestManager : MonoBehaviour
{
    public static QuestManager Instance;

    [Header("HUD Active Quest Tracker")]
    public GameObject hudTrackerPanel;
    public TextMeshProUGUI hudTrackerTitleText;
    public TextMeshProUGUI hudTrackerObjectivesText;

    [Header("All Quests")]
    public List<Quest> quests = new List<Quest>();
    private Quest selectedQuest;

    [Header("Completion / Game Over")]
    public bool triggerGameOverOnAllQuestsDone = true;
    [Tooltip("Set to total quests in the game (including NPC missions) so Game Over doesn't trigger early before talking to NPCs.")]
    public int minimumQuestsBeforeGameOver = 1;

    [Header("HUD Notification Badge")]
    public GameObject missionNotificationBadge;
    public GameObject missionPanelObject;

    [Header("Left Sidebar Dropdowns")]
    public RectTransform sidebarContentRect;
    public Transform mainQuestListContainer;
    public Transform sideQuestListContainer;
    public GameObject questButtonPrefab;

    [Header("Dropdown Animation")]
    public float dropdownSlideSpeed = 12f;
    public bool startDropdownsOpen = true;

    [Header("Right Detail Panel")]
    public TextMeshProUGUI questTitleText;
    public TextMeshProUGUI questDescriptionText;
    public TextMeshProUGUI questRewardText;
    public TextMeshProUGUI questStatusText;
    public TextMeshProUGUI questProgressText;
    public TextMeshProUGUI questTimerText;
    public Button actionButton;
    public TextMeshProUGUI actionButtonText;

    private bool isMainDropdownOpen;
    private bool isSideDropdownOpen;
    private float mainCurrentHeight;
    private float sideCurrentHeight;

    private RectTransform mainListRect;
    private RectTransform sideListRect;
    private RectTransform mainParentRect;
    private RectTransform sideParentRect;
    private LayoutElement mainListLayout;
    private LayoutElement sideListLayout;
    private Color defaultStatusColor = Color.white;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        if (questStatusText != null) defaultStatusColor = questStatusText.color;
    }

    void Start()
    {
        if (mainQuestListContainer != null)
        {
            mainListRect = mainQuestListContainer.GetComponent<RectTransform>();
            mainParentRect = mainQuestListContainer.parent as RectTransform;
            mainListLayout = mainQuestListContainer.GetComponent<LayoutElement>();
            if (mainListLayout == null) mainListLayout = mainQuestListContainer.gameObject.AddComponent<LayoutElement>();
        }

        if (sideQuestListContainer != null)
        {
            sideListRect = sideQuestListContainer.GetComponent<RectTransform>();
            sideParentRect = sideQuestListContainer.parent as RectTransform;
            sideListLayout = sideQuestListContainer.GetComponent<LayoutElement>();
            if (sideListLayout == null) sideListLayout = sideQuestListContainer.gameObject.AddComponent<LayoutElement>();
        }

        isMainDropdownOpen = startDropdownsOpen;
        isSideDropdownOpen = startDropdownsOpen;

        RefreshQuestLists();

        mainCurrentHeight = isMainDropdownOpen ? GetUnconstrainedHeight(mainListRect, mainListLayout) : 0f;
        sideCurrentHeight = isSideDropdownOpen ? GetUnconstrainedHeight(sideListRect, sideListLayout) : 0f;

        if (mainListLayout != null) mainListLayout.preferredHeight = mainCurrentHeight;
        if (sideListLayout != null) sideListLayout.preferredHeight = sideCurrentHeight;
        RebuildSidebarLayout();

        if (quests.Count > 0) SelectQuest(quests[0]);
        UpdateNotificationBadge();
        UpdateHUDTracker();
    }

    void Update()
    {
        UpdateQuestTimers();
        UpdateDropdownAnimations();
    }

    private void UpdateQuestTimers()
    {
        bool anyQuestFailedThisFrame = false;

        foreach (Quest q in quests)
        {
            if (q.hasTimeLimit && !q.isCompleted && !q.isClaimed && !q.isFailed)
            {
                if (!IsPrerequisiteMet(q)) continue;

                q.remainingTime -= Time.deltaTime;

                if (q.remainingTime <= 0f)
                {
                    q.remainingTime = 0f;
                    q.isFailed = true;
                    anyQuestFailedThisFrame = true;
                }
            }
        }

        if (anyQuestFailedThisFrame)
        {
            RefreshQuestLists();
            UpdateDetailUI();
            UpdateNotificationBadge();
            UpdateHUDTracker();
        }
        else if (selectedQuest != null && selectedQuest.hasTimeLimit && !selectedQuest.isCompleted && !selectedQuest.isFailed)
        {
            UpdateDetailUI();
            UpdateHUDTracker();
        }
    }

    private void UpdateDropdownAnimations()
    {
        bool needsLayoutRebuild = false;

        if (mainListRect != null && mainListLayout != null)
        {
            if (isMainDropdownOpen && !mainListRect.gameObject.activeSelf)
            {
                mainListRect.gameObject.SetActive(true);
                needsLayoutRebuild = true;
            }

            float targetMain = isMainDropdownOpen ? GetUnconstrainedHeight(mainListRect, mainListLayout) : 0f;
            if (Mathf.Abs(mainCurrentHeight - targetMain) > 0.1f)
            {
                mainCurrentHeight = Mathf.Lerp(mainCurrentHeight, targetMain, Time.unscaledDeltaTime * dropdownSlideSpeed);
                if (Mathf.Abs(mainCurrentHeight - targetMain) <= 0.5f) mainCurrentHeight = targetMain;

                mainListLayout.preferredHeight = mainCurrentHeight;
                needsLayoutRebuild = true;
            }

            if (!isMainDropdownOpen && mainCurrentHeight <= 0.01f && mainListRect.gameObject.activeSelf)
            {
                mainListRect.gameObject.SetActive(false);
                needsLayoutRebuild = true;
            }
        }

        if (sideListRect != null && sideListLayout != null)
        {
            if (isSideDropdownOpen && !sideListRect.gameObject.activeSelf)
            {
                sideListRect.gameObject.SetActive(true);
                needsLayoutRebuild = true;
            }

            float targetSide = isSideDropdownOpen ? GetUnconstrainedHeight(sideListRect, sideListLayout) : 0f;
            if (Mathf.Abs(sideCurrentHeight - targetSide) > 0.1f)
            {
                sideCurrentHeight = Mathf.Lerp(sideCurrentHeight, targetSide, Time.unscaledDeltaTime * dropdownSlideSpeed);
                if (Mathf.Abs(sideCurrentHeight - targetSide) <= 0.5f) sideCurrentHeight = targetSide;

                sideListLayout.preferredHeight = sideCurrentHeight;
                needsLayoutRebuild = true;
            }

            if (!isSideDropdownOpen && sideCurrentHeight <= 0.01f && sideListRect.gameObject.activeSelf)
            {
                sideListRect.gameObject.SetActive(false);
                needsLayoutRebuild = true;
            }
        }

        if (needsLayoutRebuild)
        {
            RebuildSidebarLayout();
        }
    }

    // --- MAIN MISSION LOCK & PREREQUISITE CHECKS ---
    public bool HasActiveMainQuest(out Quest activeMain, Quest questToIgnore = null)
    {
        foreach (Quest q in quests)
        {
            if (q == null || q == questToIgnore) continue;

            if (questToIgnore != null &&
                string.Equals(q.questTitle.Trim(), questToIgnore.questTitle.Trim(), System.StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (q.category == QuestCategory.MisiUtama && !q.isClaimed && !q.isFailed)
            {
                activeMain = q;
                return true;
            }
        }

        activeMain = null;
        return false;
    }

    public bool CanAcceptQuest(Quest quest)
    {
        if (quest == null) return false;
        if (!IsPrerequisiteMet(quest)) return false;
        if (quests.Contains(quest) && !quest.isFailed) return false;

        if (quest.category == QuestCategory.MisiUtama && HasActiveMainQuest(out _, quest))
        {
            return false;
        }

        return true;
    }

    public bool IsPrerequisiteMet(Quest quest)
    {
        if (quest == null || string.IsNullOrWhiteSpace(quest.prerequisiteQuestTitle))
            return true;

        string targetTitle = quest.prerequisiteQuestTitle.Trim();
        bool foundMatchingTitle = false;

        foreach (Quest q in quests)
        {
            if (q == null) continue;

            if (string.Equals(q.questTitle.Trim(), targetTitle, System.StringComparison.OrdinalIgnoreCase))
            {
                foundMatchingTitle = true;
                if (q.isCompleted || q.isClaimed)
                {
                    return true;
                }
            }
        }

        if (!foundMatchingTitle)
        {
            Debug.LogWarning($"[QuestManager] Prerequisite '{targetTitle}' for '{quest.questTitle}' was not found in QuestManager.quests. Check for spelling differences.");
        }
        else
        {
            Debug.LogWarning($"[QuestManager] Prerequisite '{targetTitle}' for '{quest.questTitle}' exists, but isCompleted and isClaimed are both false.");
        }

        return false;
    }

    // --- RESPAWN DISAPPEARED NPCs WHEN THEIR NEXT QUEST'S PREREQUISITE COMPLETES ---
    public void CheckNPCRespawns()
    {
        QuestNPC[] allNPCs = FindObjectsByType<QuestNPC>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (QuestNPC npc in allNPCs)
        {
            if (npc == null || npc.gameObject.activeSelf || !npc.respawnWhenNextPrerequisiteMet)
                continue;

            if (npc.HasReadyNextMission())
            {
                QuestNPC npcToSpawn = npc;
                if (npcToSpawn.respawnWithTransition && SceneTransitionManager.Instance != null)
                {
                    SceneTransitionManager.Instance.PlayTransition(() =>
                    {
                        if (npcToSpawn != null) npcToSpawn.gameObject.SetActive(true);
                    });
                }
                else
                {
                    npcToSpawn.gameObject.SetActive(true);
                }
            }
        }
    }

    // --- NOTIFICATION BADGE ("!") ---
    public void UpdateNotificationBadge()
    {
        if (missionNotificationBadge == null) return;

        bool hasAlert = false;
        foreach (Quest q in quests)
        {
            if (q.isFailed) continue;

            if (!q.isViewed || (q.isCompleted && !q.isClaimed))
            {
                hasAlert = true;
                break;
            }
        }

        missionNotificationBadge.SetActive(hasAlert);
    }

    public void UpdateHUDTracker()
    {
        if (hudTrackerPanel == null) return;

        Quest tracked = null;
        if (selectedQuest != null && !selectedQuest.isClaimed && !selectedQuest.isFailed && IsPrerequisiteMet(selectedQuest))
        {
            tracked = selectedQuest;
        }
        else
        {
            foreach (Quest q in quests)
            {
                if (q != null && !q.isClaimed && !q.isFailed && IsPrerequisiteMet(q))
                {
                    tracked = q;
                    if (q.category == QuestCategory.MisiUtama) break;
                }
            }
        }

        if (tracked == null)
        {
            hudTrackerPanel.SetActive(false);
            return;
        }

        hudTrackerPanel.SetActive(true);

        if (hudTrackerTitleText != null)
        {
            string statusSuffix = tracked.isCompleted ? " (Siap Diklaim)" : "";
            hudTrackerTitleText.text = tracked.questTitle + statusSuffix;
        }

        if (hudTrackerObjectivesText != null)
        {
            if (tracked.objectives == null || tracked.objectives.Count == 0)
            {
                hudTrackerObjectivesText.text = "";
            }
            else
            {
                List<string> lines = new List<string>();
                foreach (QuestObjective obj in tracked.objectives)
                {
                    lines.Add("• " + obj.GetProgressLine(tracked.isCompleted));
                }

                if (tracked.hasTimeLimit && !tracked.isCompleted)
                {
                    lines.Add($"• Waktu: {FormatTime(tracked.remainingTime)}");
                }

                hudTrackerObjectivesText.text = string.Join("\n", lines);
            }
        }
    }

    public void OnMissionPanelOpened()
    {
        foreach (Quest q in quests)
        {
            q.isViewed = true;
        }

        if (mainListRect != null) mainListRect.gameObject.SetActive(true);
        if (sideListRect != null) sideListRect.gameObject.SetActive(true);

        RefreshQuestLists();

        if (mainListRect != null && mainListLayout != null)
        {
            mainCurrentHeight = isMainDropdownOpen ? GetUnconstrainedHeight(mainListRect, mainListLayout) : 0f;
            mainListLayout.preferredHeight = mainCurrentHeight;
            mainListRect.gameObject.SetActive(isMainDropdownOpen);
        }

        if (sideListRect != null && sideListLayout != null)
        {
            sideCurrentHeight = isSideDropdownOpen ? GetUnconstrainedHeight(sideListRect, sideListLayout) : 0f;
            sideListLayout.preferredHeight = sideCurrentHeight;
            sideListRect.gameObject.SetActive(isSideDropdownOpen);
        }

        RebuildSidebarLayout();
        UpdateNotificationBadge();
        UpdateDetailUI();

        if (TutorialManager.Instance != null) TutorialManager.Instance.OnMissionPanelOpened();
    }

    // --- QUEST ACCEPTANCE ---
    public bool HasQuest(Quest quest)
    {
        return quests.Contains(quest);
    }

    public void AcceptQuest(Quest newQuest)
    {
        if (!CanAcceptQuest(newQuest)) return;

        if (newQuest.objectives != null)
        {
            foreach (QuestObjective obj in newQuest.objectives)
            {
                obj.currentAmount = 0;
            }
        }

        newQuest.isCompleted = false;
        newQuest.isClaimed = false;
        newQuest.isFailed = false;
        newQuest.isViewed = false;
        newQuest.remainingTime = newQuest.hasTimeLimit ? newQuest.timeLimitSeconds : 0f;

        if (!quests.Contains(newQuest))
        {
            quests.Add(newQuest);
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayQuestAcceptedSFX();
        }

        if (newQuest.category == QuestCategory.MisiUtama) isMainDropdownOpen = true;
        else isSideDropdownOpen = true;

        RefreshQuestLists();
        SelectQuest(newQuest, markAsViewed: false);
        UpdateNotificationBadge();
        UpdateHUDTracker();
    }

    // --- DROPDOWN TOGGLES ---
    public void ToggleMainQuestDropdown()
    {
        isMainDropdownOpen = !isMainDropdownOpen;
    }

    public void ToggleSideQuestDropdown()
    {
        isSideDropdownOpen = !isSideDropdownOpen;
    }

    private float GetUnconstrainedHeight(RectTransform listRect, LayoutElement layoutElem)
    {
        if (listRect == null || layoutElem == null) return 0f;

        float previousHeight = layoutElem.preferredHeight;
        layoutElem.preferredHeight = -1f;
        LayoutRebuilder.ForceRebuildLayoutImmediate(listRect);
        float naturalHeight = LayoutUtility.GetPreferredHeight(listRect);
        layoutElem.preferredHeight = previousHeight;

        return naturalHeight;
    }

    private void RebuildSidebarLayout()
    {
        if (mainParentRect != null && mainParentRect != sidebarContentRect)
            LayoutRebuilder.ForceRebuildLayoutImmediate(mainParentRect);

        if (sideParentRect != null && sideParentRect != sidebarContentRect)
            LayoutRebuilder.ForceRebuildLayoutImmediate(sideParentRect);

        if (sidebarContentRect != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(sidebarContentRect);
    }

    // --- POPULATE BUTTON LISTS ---
    public void RefreshQuestLists()
    {
        ClearContainer(mainQuestListContainer);
        ClearContainer(sideQuestListContainer);

        foreach (Quest q in quests)
        {
            Transform targetParent = (q.category == QuestCategory.MisiUtama)
                ? mainQuestListContainer
                : sideQuestListContainer;

            if (targetParent != null && questButtonPrefab != null)
            {
                GameObject btnObj = Instantiate(questButtonPrefab, targetParent);
                QuestListButton listBtn = btnObj.GetComponent<QuestListButton>();
                if (listBtn != null) listBtn.Setup(q);
            }
        }

        RebuildSidebarLayout();
    }

    private void ClearContainer(Transform container)
    {
        if (container == null) return;

        for (int i = container.childCount - 1; i >= 0; i--)
        {
            Transform child = container.GetChild(i);
            child.SetParent(null);
            Destroy(child.gameObject);
        }
    }

    // --- SELECT & DISPLAY QUEST DETAILS ---
    public void SelectQuest(Quest quest, bool markAsViewed = true)
    {
        selectedQuest = quest;
        if (markAsViewed && selectedQuest != null)
        {
            selectedQuest.isViewed = true;
            UpdateNotificationBadge();
        }
        UpdateDetailUI();
        UpdateHUDTracker();
    }

    public void UpdateDetailUI()
    {
        if (selectedQuest == null) return;

        bool prereqMet = IsPrerequisiteMet(selectedQuest);
        bool isLockedState = selectedQuest.isCompleted || selectedQuest.isFailed;

        if (questTitleText != null) questTitleText.text = selectedQuest.questTitle;
        if (questDescriptionText != null) questDescriptionText.text = selectedQuest.description;

        if (questProgressText != null)
        {
            if (selectedQuest.objectives == null || selectedQuest.objectives.Count == 0)
            {
                questProgressText.text = "0/0";
            }
            else if (selectedQuest.objectives.Count == 1)
            {
                QuestObjective single = selectedQuest.objectives[0];
                int display = single.GetDisplayAmount(isLockedState);
                questProgressText.text = $"{display}/{single.targetAmount}";
            }
            else
            {
                List<string> lines = new List<string>();
                foreach (QuestObjective obj in selectedQuest.objectives)
                {
                    lines.Add(obj.GetProgressLine(isLockedState));
                }
                questProgressText.text = string.Join("\n", lines);
            }
        }

        if (questRewardText != null)
        {
            List<string> rewardLines = new List<string> { "Hadiah:" };
            if (selectedQuest.reputationReward > 0) rewardLines.Add($"+{selectedQuest.reputationReward} Rep");
            if (selectedQuest.rockReward > 0) rewardLines.Add($"+{selectedQuest.rockReward} Batu");
            if (selectedQuest.woodReward > 0) rewardLines.Add($"+{selectedQuest.woodReward} Kayu");
            if (selectedQuest.wheatReward > 0) rewardLines.Add($"+{selectedQuest.wheatReward} Gandum");
            questRewardText.text = string.Join("\n", rewardLines);
        }

        string timerTag = "";
        if (selectedQuest.hasTimeLimit)
        {
            string formatted = FormatTime(selectedQuest.remainingTime);
            if (questTimerText != null)
            {
                questTimerText.gameObject.SetActive(true);
                questTimerText.text = selectedQuest.isFailed ? "00:00" : formatted;
            }
            else if (!selectedQuest.isCompleted && !selectedQuest.isFailed)
            {
                timerTag = $"  |  Waktu: {formatted}";
            }
        }
        else if (questTimerText != null)
        {
            questTimerText.gameObject.SetActive(false);
        }

        if (questStatusText != null) questStatusText.color = defaultStatusColor;

        if (!prereqMet)
        {
            if (questStatusText != null)
            {
                questStatusText.text = $"Dibutuhkan: {selectedQuest.prerequisiteQuestTitle}";
                questStatusText.color = Color.red;
            }
            if (actionButton != null) actionButton.interactable = false;
            if (actionButtonText != null) actionButtonText.text = "Terkunci";
        }
        else if (selectedQuest.isFailed)
        {
            if (questStatusText != null)
            {
                questStatusText.text = "Gagal (Waktu Habis)";
                questStatusText.color = Color.red;
            }
            if (actionButton != null) actionButton.interactable = false;
            if (actionButtonText != null) actionButtonText.text = "Gagal";
        }
        else if (selectedQuest.isClaimed)
        {
            if (questStatusText != null) questStatusText.text = "Selesai";
            if (actionButton != null) actionButton.interactable = false;
            if (actionButtonText != null) actionButtonText.text = "Done";
        }
        else if (selectedQuest.isCompleted)
        {
            if (questStatusText != null) questStatusText.text = "Siap Diklaim";
            if (actionButton != null) actionButton.interactable = true;
            if (actionButtonText != null) actionButtonText.text = "Oke";
        }
        else if (selectedQuest.HasDeliveryObjective())
        {
            bool canDeliver = CanDeliverAllObjectives(selectedQuest);
            if (questStatusText != null)
                questStatusText.text = (canDeliver ? "Siap Dikirim" : "Kumpulkan semua bahan") + timerTag;
            if (actionButton != null) actionButton.interactable = canDeliver;
            if (actionButtonText != null) actionButtonText.text = "Give";
        }
        else
        {
            if (questStatusText != null) questStatusText.text = "Dikerjakan" + timerTag;
            if (actionButton != null) actionButton.interactable = false;
            if (actionButtonText != null) actionButtonText.text = "Oke";
        }
    }

    public static string FormatTime(float seconds)
    {
        int totalSeconds = Mathf.CeilToInt(Mathf.Max(0f, seconds));
        int mins = totalSeconds / 60;
        int secs = totalSeconds % 60;
        return $"{mins:00}:{secs:00}";
    }

    // --- BUTTON ACTION ("Oke" / "Give" / "Done") ---
    public void OnActionButtonClicked()
    {
        if (selectedQuest == null || selectedQuest.isClaimed || selectedQuest.isFailed || !IsPrerequisiteMet(selectedQuest)) return;

        if (selectedQuest.HasDeliveryObjective() && !selectedQuest.isCompleted)
        {
            if (!TryDeliverQuestResources(selectedQuest)) return;
        }

        if (selectedQuest.isCompleted && !selectedQuest.isClaimed)
        {
            ClaimQuestRewards(selectedQuest);
        }
    }

    public void ClaimQuestRewards(Quest quest)
    {
        if (quest == null || quest.isClaimed) return;

        if (ReputationManager.Instance != null)
            ReputationManager.Instance.AddReputation(quest.reputationReward);

        if (ResourceManager.Instance != null)
        {
            if (quest.rockReward > 0) ResourceManager.Instance.AddRock(quest.rockReward);
            if (quest.woodReward > 0) ResourceManager.Instance.AddWood(quest.woodReward);
            if (quest.wheatReward > 0) ResourceManager.Instance.AddWheat(quest.wheatReward);
        }

        quest.isClaimed = true;
        if (TutorialManager.Instance != null) TutorialManager.Instance.OnFirstMissionCleared();
        RefreshQuestLists();
        UpdateDetailUI();
        UpdateNotificationBadge();
        UpdateHUDTracker();

        bool playedDespawnTransition = false;

        if (quest.despawnNPCWithTransition && quest.ownerNPC != null && quest.ownerNPC.gameObject.activeInHierarchy)
        {
            if (!quest.ownerNPC.HasReadyNextMission())
            {
                QuestNPC npcToDespawn = quest.ownerNPC;

                if (QuestUIManager.Instance != null && QuestUIManager.Instance.questPanel != null && QuestUIManager.Instance.questPanel.activeSelf)
                {
                    QuestUIManager.Instance.HidePanel();
                }

                if (missionPanelObject != null && missionPanelObject.activeSelf)
                {
                    missionPanelObject.SetActive(false);
                }

                Time.timeScale = 1f;

                if (SceneTransitionManager.Instance != null)
                {
                    playedDespawnTransition = true;
                    SceneTransitionManager.Instance.PlayTransition(() =>
                    {
                        if (npcToDespawn != null)
                        {
                            npcToDespawn.gameObject.SetActive(false);
                        }
                        CheckNPCRespawns();
                        CheckAllQuestsCompleted();
                    });
                }
                else
                {
                    npcToDespawn.gameObject.SetActive(false);
                }
            }
        }

        if (!playedDespawnTransition)
        {
            CheckNPCRespawns();
            CheckAllQuestsCompleted();
        }
    }

    // --- CHECK IF ALL QUESTS ARE COMPLETED TO TRIGGER GAME OVER ---
    public void CheckAllQuestsCompleted()
    {
        if (!triggerGameOverOnAllQuestsDone || GameOverManager.Instance == null) return;
        if (quests == null || quests.Count < Mathf.Max(1, minimumQuestsBeforeGameOver)) return;

        foreach (Quest q in quests)
        {
            if (q == null || !q.isClaimed || q.isFailed)
            {
                return;
            }
        }

        // Ensure no NPC in the scene still has an unlocked mission waiting to be accepted
        QuestNPC[] allNPCs = FindObjectsByType<QuestNPC>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (QuestNPC npc in allNPCs)
        {
            if (npc != null && npc.HasReadyNextMission())
            {
                return;
            }
        }

        if (missionPanelObject != null && missionPanelObject.activeSelf)
        {
            missionPanelObject.SetActive(false);
        }

        GameOverManager.Instance.TriggerGameOver();
    }

    public bool CanDeliverAllObjectives(Quest quest)
    {
        if (quest == null || quest.objectives == null || ResourceManager.Instance == null) return false;

        foreach (QuestObjective obj in quest.objectives)
        {
            if (!obj.IsObjectiveComplete()) return false;
        }
        return true;
    }

    public bool TryDeliverQuestResources(Quest quest)
    {
        if (quest == null || quest.isFailed || !IsPrerequisiteMet(quest) || !CanDeliverAllObjectives(quest))
            return false;

        foreach (QuestObjective obj in quest.objectives)
        {
            if (obj.objectiveType == QuestType.DeliverToNPC)
            {
                ResourceManager.Instance.SpendSingleResource(obj.targetResource, obj.targetAmount);
                obj.currentAmount = obj.targetAmount;
            }
        }

        if (quest.AreAllObjectivesComplete())
        {
            quest.isCompleted = true;
            CheckNPCRespawns();
        }

        RefreshQuestLists();
        UpdateDetailUI();
        UpdateNotificationBadge();
        UpdateHUDTracker();
        return true;
    }

    // --- PROGRESS HOOKS FOR GAMEPLAY EVENTS ---
    public void AddResourceCollected(ResourceCategory resource, int amount)
    {
        bool anyChanged = false;

        foreach (Quest q in quests)
        {
            if (q.isCompleted || q.isFailed || !IsPrerequisiteMet(q) || q.objectives == null) continue;

            bool questChanged = false;
            foreach (QuestObjective obj in q.objectives)
            {
                if (obj.objectiveType == QuestType.CollectResource &&
                    obj.targetResource == resource &&
                    obj.currentAmount < obj.targetAmount)
                {
                    obj.currentAmount = Mathf.Min(obj.currentAmount + amount, obj.targetAmount);
                    questChanged = true;
                    anyChanged = true;
                }
            }

            if (questChanged && q.AreAllObjectivesComplete())
            {
                q.isCompleted = true;
                CheckNPCRespawns();
            }
        }

        if (anyChanged)
        {
            RefreshQuestLists();
            UpdateDetailUI();
            UpdateNotificationBadge();
            UpdateHUDTracker();
        }
    }

    public void OnBuildingConstructed(string buildingName)
    {
        if (TutorialManager.Instance != null) TutorialManager.Instance.OnBuildingConstructed();
        bool anyChanged = false;

        foreach (Quest q in quests)
        {
            if (q.isCompleted || q.isFailed || !IsPrerequisiteMet(q) || q.objectives == null) continue;

            bool questChanged = false;
            foreach (QuestObjective obj in q.objectives)
            {
                if (obj.objectiveType == QuestType.BuildBuilding &&
                    string.Equals(obj.targetBuildingName, buildingName, System.StringComparison.OrdinalIgnoreCase) &&
                    obj.currentAmount < obj.targetAmount)
                {
                    obj.currentAmount = Mathf.Min(obj.currentAmount + 1, obj.targetAmount);
                    questChanged = true;
                    anyChanged = true;
                }
            }

            if (questChanged && q.AreAllObjectivesComplete())
            {
                q.isCompleted = true;
                CheckNPCRespawns();
            }
        }

        if (anyChanged)
        {
            RefreshQuestLists();
            UpdateDetailUI();
            UpdateNotificationBadge();
            UpdateHUDTracker();
        }
    }

    public void OnWorkerAssigned(string buildingName, int workerCount = 1)
    {
        if (TutorialManager.Instance != null) TutorialManager.Instance.OnWorkerAssigned();
        if (string.IsNullOrWhiteSpace(buildingName) || workerCount <= 0) return;

        bool anyChanged = false;
        string cleanName = buildingName.Trim();

        foreach (Quest q in quests)
        {
            if (q.isCompleted || q.isFailed || !IsPrerequisiteMet(q) || q.objectives == null) continue;

            bool questChanged = false;
            foreach (QuestObjective obj in q.objectives)
            {
                if (obj.objectiveType == QuestType.AssignWorker &&
                    string.Equals(obj.targetBuildingName.Trim(), cleanName, System.StringComparison.OrdinalIgnoreCase) &&
                    obj.currentAmount < obj.targetAmount)
                {
                    obj.currentAmount = Mathf.Min(obj.currentAmount + workerCount, obj.targetAmount);
                    questChanged = true;
                    anyChanged = true;
                }
            }

            if (questChanged && q.AreAllObjectivesComplete())
            {
                q.isCompleted = true;
                CheckNPCRespawns();
            }
        }

        if (anyChanged)
        {
            RefreshQuestLists();
            UpdateDetailUI();
            UpdateNotificationBadge();
            UpdateHUDTracker();
        }
    }
}
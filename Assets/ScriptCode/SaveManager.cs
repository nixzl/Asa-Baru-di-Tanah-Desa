using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.AI;

[Serializable]
public class VillageSaveData
{
    public string saveTimestamp;

    // Player Transform
    public Vector3 playerPosition;
    public float playerRotationY;

    // Resources & Workers
    public int rock;
    public int wood;
    public int wheat;
    public int totalWorkers;
    public int availableWorkers;

    // Reputation
    public int reputationLevel;
    public float currentReputation;

    // Tutorial
    public int tutorialStage;

    // Quests & Buildings
    public List<SavedQuestData> quests = new List<SavedQuestData>();
    public List<SavedBuildingData> placedBuildings = new List<SavedBuildingData>();
}

[Serializable]
public class SavedQuestData
{
    public string questTitle;
    public bool isCompleted;
    public bool isClaimed;
    public bool isFailed;
    public bool isViewed;
    public float remainingTime;
    public List<int> objectiveAmounts = new List<int>();
}

[Serializable]
public class SavedBuildingData
{
    public string buildingName;
    public Vector3 position;
    public float rotationY;

    // Active production state (if ResourceGenerator is attached)
    public bool isWorking;
    public int assignedWorkers;
    public float remainingSeconds;
}

public class SaveManager : MonoBehaviour
{
    public static SaveManager Instance;

    // Set to true from Main Menu "Lanjutkan" button before loading the Game scene
    public static bool LoadSaveOnSceneStart = false;

    [Header("References")]
    public Transform playerTransform;

    [Header("Autosave Settings")]
    public bool autoSaveOnQuit = true;
    [Tooltip("Also autosaves if the game window is minimized or loses focus on standalone/mobile builds.")]
    public bool autoSaveOnFocusLost = false;

    private int lastSaveFrame = -1;
    private string SaveFilePath => Path.Combine(Application.persistentDataPath, "village_save.json");

    void Awake()
    {
        if (Instance == null) Instance = this;
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    void OnEnable()
    {
        Application.quitting += HandleApplicationQuitting;
    }

    void OnDisable()
    {
        Application.quitting -= HandleApplicationQuitting;
    }

    void Start()
    {
        if (playerTransform == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) playerTransform = playerObj.transform;
        }

        if (LoadSaveOnSceneStart)
        {
            LoadSaveOnSceneStart = false;
            LoadGame();
        }
    }

    private void HandleApplicationQuitting()
    {
        if (autoSaveOnQuit)
        {
            SaveGame();
        }
    }

    void OnApplicationQuit()
    {
        if (autoSaveOnQuit)
        {
            SaveGame();
        }
    }

    void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus && autoSaveOnFocusLost)
        {
            SaveGame();
        }
    }

    public bool HasSaveFile()
    {
        return File.Exists(SaveFilePath);
    }

    public void DeleteSaveFile()
    {
        if (File.Exists(SaveFilePath))
        {
            File.Delete(SaveFilePath);
            Debug.Log("[SaveManager] Save file deleted.");
        }
        PlayerPrefs.DeleteKey("HasStartedNewGame");
        PlayerPrefs.Save();
    }

    // --- SAVE TO JSON ---
    [ContextMenu("Save Game (JSON)")]
    public void SaveGame()
    {
        // Prevent duplicate writes if both Application.quitting and OnApplicationQuit fire in the same frame
        if (lastSaveFrame == Time.frameCount) return;
        lastSaveFrame = Time.frameCount;

        VillageSaveData data = new VillageSaveData
        {
            saveTimestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            tutorialStage = PlayerPrefs.GetInt("VillageProgressiveTutorialStage", 0)
        };

        // 1. Player Position
        if (playerTransform != null)
        {
            data.playerPosition = playerTransform.position;
            data.playerRotationY = playerTransform.eulerAngles.y;
        }

        // 2. Resources & Workers
        if (ResourceManager.Instance != null)
        {
            data.rock = ResourceManager.Instance.currentRock;
            data.wood = ResourceManager.Instance.currentWood;
            data.wheat = ResourceManager.Instance.currentWheat;
            data.totalWorkers = ResourceManager.Instance.totalWorkers;
            data.availableWorkers = ResourceManager.Instance.availableWorkers;
        }

        // 3. Reputation
        if (ReputationManager.Instance != null)
        {
            data.reputationLevel = ReputationManager.Instance.currentLevel;
            data.currentReputation = ReputationManager.Instance.currentReputation;
        }

        // 4. Quests
        if (QuestManager.Instance != null)
        {
            foreach (Quest q in QuestManager.Instance.quests)
            {
                if (q == null) continue;

                SavedQuestData sq = new SavedQuestData
                {
                    questTitle = q.questTitle,
                    isCompleted = q.isCompleted,
                    isClaimed = q.isClaimed,
                    isFailed = q.isFailed,
                    isViewed = q.isViewed,
                    remainingTime = q.remainingTime
                };

                if (q.objectives != null)
                {
                    foreach (QuestObjective obj in q.objectives)
                    {
                        sq.objectiveAmounts.Add(obj.currentAmount);
                    }
                }

                data.quests.Add(sq);
            }
        }

        // 5. Constructed Buildings
        SavedBuildingIdentifier[] buildings = FindObjectsByType<SavedBuildingIdentifier>(FindObjectsSortMode.None);
        foreach (SavedBuildingIdentifier b in buildings)
        {
            if (b == null) continue;

            SavedBuildingData sb = new SavedBuildingData
            {
                buildingName = b.buildingName,
                position = b.transform.position,
                rotationY = b.transform.eulerAngles.y
            };

            ResourceGenerator gen = b.GetComponent<ResourceGenerator>();
            if (gen != null)
            {
                sb.isWorking = gen.isWorking;
                sb.assignedWorkers = gen.assignedWorkers;
                sb.remainingSeconds = gen.remainingSeconds;
            }

            data.placedBuildings.Add(sb);
        }

        string json = JsonUtility.ToJson(data, prettyPrint: true);
        File.WriteAllText(SaveFilePath, json);
        PlayerPrefs.SetInt("HasStartedNewGame", 1);
        PlayerPrefs.Save();
        Debug.Log($"[SaveManager] Autosaved game to: {SaveFilePath}");
    }

    // --- LOAD FROM JSON ---
    [ContextMenu("Load Game (JSON)")]
    public void LoadGame()
    {
        if (!HasSaveFile())
        {
            Debug.LogWarning("[SaveManager] No JSON save file found.");
            return;
        }

        string json = File.ReadAllText(SaveFilePath);
        VillageSaveData data = JsonUtility.FromJson<VillageSaveData>(json);
        if (data == null) return;

        // 1. Restore Player Position
        if (playerTransform != null)
        {
            NavMeshAgent agent = playerTransform.GetComponent<NavMeshAgent>();
            if (agent != null)
            {
                agent.Warp(data.playerPosition);
            }
            else
            {
                playerTransform.position = data.playerPosition;
            }
            playerTransform.rotation = Quaternion.Euler(0f, data.playerRotationY, 0f);
        }

        // 2. Restore Resources & Workers
        if (ResourceManager.Instance != null)
        {
            ResourceManager.Instance.currentRock = data.rock;
            ResourceManager.Instance.currentWood = data.wood;
            ResourceManager.Instance.currentWheat = data.wheat;
            ResourceManager.Instance.totalWorkers = data.totalWorkers;
            ResourceManager.Instance.availableWorkers = data.availableWorkers;
            ResourceManager.Instance.SendMessage("UpdateUI", SendMessageOptions.DontRequireReceiver);
        }

        // 3. Restore Reputation
        if (ReputationManager.Instance != null)
        {
            ReputationManager.Instance.currentLevel = data.reputationLevel;
            ReputationManager.Instance.currentReputation = data.currentReputation;
            ReputationManager.Instance.SendMessage("UpdateUI", SendMessageOptions.DontRequireReceiver);
        }

        // 4. Restore Constructed Buildings
        RestoreBuildings(data.placedBuildings);

        // 5. Restore Quests
        if (QuestManager.Instance != null)
        {
            foreach (SavedQuestData sq in data.quests)
            {
                Quest target = QuestManager.Instance.quests.Find(q =>
                    string.Equals(q.questTitle.Trim(), sq.questTitle.Trim(), StringComparison.OrdinalIgnoreCase));

                if (target != null)
                {
                    target.isCompleted = sq.isCompleted;
                    target.isClaimed = sq.isClaimed;
                    target.isFailed = sq.isFailed;
                    target.isViewed = sq.isViewed;
                    target.remainingTime = sq.remainingTime;

                    if (target.objectives != null)
                    {
                        for (int i = 0; i < target.objectives.Count && i < sq.objectiveAmounts.Count; i++)
                        {
                            target.objectives[i].currentAmount = sq.objectiveAmounts[i];
                        }
                    }
                }
            }

            QuestManager.Instance.RefreshQuestLists();
            QuestManager.Instance.UpdateDetailUI();
            QuestManager.Instance.UpdateNotificationBadge();
            QuestManager.Instance.UpdateHUDTracker();
            QuestManager.Instance.CheckNPCRespawns();
        }

        // 6. Restore Tutorial Stage
        PlayerPrefs.SetInt("VillageProgressiveTutorialStage", data.tutorialStage);
        PlayerPrefs.Save();

        Debug.Log($"[SaveManager] Loaded save from {data.saveTimestamp}");
    }

    private void RestoreBuildings(List<SavedBuildingData> savedBuildings)
    {
        if (BuildMenuManager.Instance == null) return;

        SavedBuildingIdentifier[] existing = FindObjectsByType<SavedBuildingIdentifier>(FindObjectsSortMode.None);
        foreach (SavedBuildingIdentifier old in existing)
        {
            if (old != null) Destroy(old.gameObject);
        }

        foreach (SavedBuildingData sb in savedBuildings)
        {
            BuildingData match = BuildMenuManager.Instance.buildingList.Find(b =>
                b != null && string.Equals(b.buildingName.Trim(), sb.buildingName.Trim(), StringComparison.OrdinalIgnoreCase));

            if (match == null || match.buildingPrefab == null) continue;

            GameObject spawned = Instantiate(match.buildingPrefab, sb.position, Quaternion.Euler(0f, sb.rotationY, 0f));

            SavedBuildingIdentifier id = spawned.GetComponent<SavedBuildingIdentifier>();
            if (id == null) id = spawned.AddComponent<SavedBuildingIdentifier>();
            id.buildingName = match.buildingName;

            foreach (Collider col in spawned.GetComponentsInChildren<Collider>())
            {
                col.isTrigger = false;
                if (col is BoxCollider box && box.gameObject.GetComponent<NavMeshObstacle>() == null)
                {
                    NavMeshObstacle obs = box.gameObject.AddComponent<NavMeshObstacle>();
                    obs.shape = NavMeshObstacleShape.Box;
                    obs.center = box.center;
                    obs.size = box.size;
                    obs.carving = true;
                }
            }

            ResourceGenerator gen = spawned.GetComponent<ResourceGenerator>();
            if (gen != null && sb.isWorking && sb.remainingSeconds > 0f)
            {
                gen.isWorking = true;
                gen.assignedWorkers = sb.assignedWorkers;
                gen.remainingSeconds = sb.remainingSeconds;
                if (BuildingUIManager.Instance != null)
                {
                    BuildingUIManager.Instance.RegisterActiveBuilding(gen);
                }
            }
        }
    }
}
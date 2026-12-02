using UnityEngine;
using TMPro;

// Moved OUTSIDE ResourceManager so QuestManager and other scripts can access it directly
public enum ResourceCategory { Stone, Wood, Wheat }

public class ResourceManager : MonoBehaviour
{
    public static ResourceManager Instance;
    public int totalWorkers = 3;
    public int availableWorkers = 3;

    [Header("Resource Caps")]
    public int maxResourceCapacity = 1000;

    [Header("Current Resources")]
    public int currentRock = 50;
    public int currentWood = 50;
    public int currentWheat = 50;

    [Header("UI Text Elements")]
    public TextMeshProUGUI rockAmountText;
    public TextMeshProUGUI wheatAmountText;
    public TextMeshProUGUI woodAmountText;
    public TextMeshProUGUI popualtionAmountText;

    [Header("Canvas Warning Feedback")]
    public TextMeshProUGUI warningText;
    public float warningDisplayDuration = 2f;
    private float warningTimer = 0f;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        if (warningText != null) warningText.gameObject.SetActive(false);
        UpdateUI();
    }

    void Update()
    {
        if (warningTimer > 0f && warningText != null)
        {
            warningTimer -= Time.unscaledDeltaTime;
            if (warningTimer <= 0f)
            {
                warningText.gameObject.SetActive(false);
            }
        }
    }

    public void ShowInsufficientResourceWarning(string message = "Bahan tidak cukup")
    {
        if (warningText == null) return;

        warningText.text = message;
        warningText.raycastTarget = false;
        warningText.gameObject.SetActive(true);
        warningTimer = warningDisplayDuration;
    }

    public void AddWheat(int amount)
    {
        currentWheat = Mathf.Min(currentWheat + amount, maxResourceCapacity);
        UpdateUI();
    }

    public bool HasResource(ResourceCategory type, int amount)
    {
        switch (type)
        {
            case ResourceCategory.Stone: return currentRock >= amount;
            case ResourceCategory.Wood:  return currentWood >= amount;
            case ResourceCategory.Wheat: return currentWheat >= amount;
            default: return false;
        }
    }

    public bool SpendSingleResource(ResourceCategory type, int amount)
    {
        if (!HasResource(type, amount))
        {
            ShowInsufficientResourceWarning("Bahan tidak cukup");
            return false;
        }

        switch (type)
        {
            case ResourceCategory.Stone: currentRock -= amount; break;
            case ResourceCategory.Wood:  currentWood -= amount; break;
            case ResourceCategory.Wheat: currentWheat -= amount; break;
        }

        UpdateUI();
        return true;
    }

    public void AddPopulation(int amount)
    {
        if (amount <= 0) return;

        totalWorkers += amount;
        availableWorkers += amount;
        UpdateUI();
    }

    public bool AssignWorker()
    {
        if (availableWorkers > 0)
        {
            availableWorkers--;
            UpdateUI();
            return true;
        }
        return false;
    }

    public void UnassignWorker()
    {
        if (availableWorkers < totalWorkers)
        {
            availableWorkers++;
            UpdateUI();
        }
    }

    public void AddRock(int amount)
    {
        currentRock += amount;
        currentRock = Mathf.Min(currentRock, maxResourceCapacity);
        UpdateUI();
    }

    public void AddWood(int amount)
    {
        currentWood += amount;
        currentWood = Mathf.Min(currentWood, maxResourceCapacity);
        UpdateUI();
    }

    public bool CanAfford(int rockCost, int woodCost)
    {
        if (currentRock >= rockCost && currentWood >= woodCost)
        {
            return true;
        }

        ShowInsufficientResourceWarning("Bahan tidak cukup");
        return false;
    }

    public void SpendResources(int rockCost, int woodCost)
    {
        currentRock -= rockCost;
        currentWood -= woodCost;
        UpdateUI();
    }

    private void UpdateUI()
    {
        if (rockAmountText != null) rockAmountText.text = currentRock.ToString() + "/" + maxResourceCapacity.ToString();
        if (woodAmountText != null) woodAmountText.text = currentWood.ToString() + "/" + maxResourceCapacity.ToString();
        if (wheatAmountText != null) wheatAmountText.text = currentWheat.ToString() + "/" + maxResourceCapacity.ToString();
        if (popualtionAmountText != null) popualtionAmountText.text = availableWorkers.ToString() + "/" + totalWorkers.ToString();
    }
}
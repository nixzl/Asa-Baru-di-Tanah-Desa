using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

[Serializable]
public class ReputationLevelReward
{
    [Tooltip("Reputation level that unlocks this reward (e.g. 2, 3, 4).")]
    public int targetLevel = 2;
    public string rewardTitle = "Level 2";
    [TextArea(2, 4)]
    public string rewardDescription = "Membuka bangunan baru di desa!";
    [Tooltip("Optional reward icon/banner sprite to display in the popup.")]
    public Sprite rewardSprite;
}

public class ReputationRewardPopup : MonoBehaviour, IPointerClickHandler
{
    [Header("Popup Panel UI")]
    public GameObject popupPanel;
    public Image rewardPreviewImage;
    public TextMeshProUGUI headerLevelText;
    public TextMeshProUGUI rewardTitleText;
    public TextMeshProUGUI rewardDescriptionText;
    public Button closeButton;

    [Header("Configured Level Rewards")]
    public List<ReputationLevelReward> levelRewards = new List<ReputationLevelReward>();

    [Header("Auto-Detect Building Unlocks")]
    [Tooltip("Also lists buildings from BuildMenuManager whose requiredTotalReputation matches the next level.")]
    public bool includeBuildingUnlocks = true;
    public Sprite defaultRewardSprite;

    [Header("Popup Animation")]
    public float popSpeed = 16f;
    public bool closeWhenClickingOutside = true;

    private RectTransform popupRect;
    private bool isOpen = false;

    void Awake()
    {
        if (popupPanel != null)
        {
            popupRect = popupPanel.GetComponent<RectTransform>();
            popupPanel.SetActive(false);
        }
    }

    void Start()
    {
        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(ClosePopup);
            closeButton.onClick.AddListener(ClosePopup);
        }
    }

    void Update()
    {
        if (!isOpen) return;

        if (popupRect != null)
        {
            popupRect.localScale = Vector3.Lerp(
                popupRect.localScale,
                Vector3.one,
                Time.unscaledDeltaTime * popSpeed
            );
        }

        if (closeWhenClickingOutside && Input.GetMouseButtonDown(0))
        {
            if (!IsPointerOverReputationOrPopup())
            {
                ClosePopup();
            }
        }
    }

    // Triggered automatically when the player clicks the Reputation UI badge/bar
    public void OnPointerClick(PointerEventData eventData)
    {
        TogglePopup();
    }

    public void TogglePopup()
    {
        if (isOpen) ClosePopup();
        else OpenPopup();
    }

    public void OpenPopup()
    {
        if (popupPanel == null) return;

        RefreshNextLevelRewardUI();

        isOpen = true;
        popupPanel.SetActive(true);

        if (popupRect != null)
        {
            popupRect.localScale = new Vector3(0.85f, 0.85f, 1f);
        }

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayClickSFX();
    }

    public void ClosePopup()
    {
        isOpen = false;
        if (popupPanel != null)
            popupPanel.SetActive(false);
    }

    public void RefreshNextLevelRewardUI()
    {
        int currentLevel = ReputationManager.Instance != null
            ? ReputationManager.Instance.currentLevel
            : 1;
        int nextLevel = currentLevel + 1;

        if (headerLevelText != null)
            headerLevelText.text = $"Hadiah Level {nextLevel}";

        ReputationLevelReward configured = levelRewards.Find(r => r != null && r.targetLevel == nextLevel);

        List<string> unlockedBuildings = new List<string>();
        if (includeBuildingUnlocks && BuildMenuManager.Instance != null && BuildMenuManager.Instance.buildingList != null)
        {
            foreach (BuildingData b in BuildMenuManager.Instance.buildingList)
            {
                if (b != null && b.requiredTotalReputation == nextLevel)
                {
                    unlockedBuildings.Add($"• {b.buildingName}");
                }
            }
        }

        if (configured != null)
        {
            if (rewardTitleText != null)
                rewardTitleText.text = configured.rewardTitle;

            string desc = configured.rewardDescription;
            if (unlockedBuildings.Count > 0)
            {
                string buildingBlock = "Bangunan Terbuka:\n" + string.Join("\n", unlockedBuildings);
                desc = string.IsNullOrWhiteSpace(desc) ? buildingBlock : $"{desc}\n\n{buildingBlock}";
            }

            if (rewardDescriptionText != null)
                rewardDescriptionText.text = desc;

            SetPreviewSprite(configured.rewardSprite != null ? configured.rewardSprite : defaultRewardSprite);
        }
        else if (unlockedBuildings.Count > 0)
        {
            if (rewardTitleText != null)
                rewardTitleText.text = $"Buka Bangunan Baru (Lv. {nextLevel})";

            if (rewardDescriptionText != null)
                rewardDescriptionText.text = string.Join("\n", unlockedBuildings);

            SetPreviewSprite(defaultRewardSprite);
        }
        else
        {
            if (rewardTitleText != null)
                rewardTitleText.text = $"Reputasi Level {nextLevel}";

            if (rewardDescriptionText != null)
                rewardDescriptionText.text = "Tingkatkan reputasi desa untuk membuka fasilitas dan misi baru!";

            SetPreviewSprite(defaultRewardSprite);
        }
    }

    private void SetPreviewSprite(Sprite sprite)
    {
        if (rewardPreviewImage == null) return;

        if (sprite != null)
        {
            rewardPreviewImage.sprite = sprite;
            rewardPreviewImage.gameObject.SetActive(true);
        }
        else
        {
            rewardPreviewImage.gameObject.SetActive(false);
        }
    }

    private bool IsPointerOverReputationOrPopup()
    {
        Vector2 mousePos = Input.mousePosition;

        RectTransform selfRect = transform as RectTransform;
        if (selfRect != null && RectTransformUtility.RectangleContainsScreenPoint(selfRect, mousePos, null))
            return true;

        if (popupRect != null && RectTransformUtility.RectangleContainsScreenPoint(popupRect, mousePos, null))
            return true;

        return false;
    }
}
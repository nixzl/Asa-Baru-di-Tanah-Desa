using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class QuestTrackerDrawer : MonoBehaviour
{
    [Header("Tracker Drawer References")]
    [Tooltip("Assign the Tracker RectTransform.")]
    public RectTransform trackerPanel;
    [Tooltip("Assign the '>' toggle button attached to the right edge of Tracker.")]
    public Button toggleButton;
    public TextMeshProUGUI toggleButtonText;

    [Header("Scrollable Objectives")]
    public ScrollRect objectivesScrollRect;
    public RectTransform objectivesContentRect;
    public TextMeshProUGUI objectivesText;

    [Header("Slide Animation")]
    public float slideSpeed = 14f;
    public bool autoCalculateHiddenX = true;
    public float manualHiddenX = -176f;
    public float shownPosX = 0f;
    public bool startExpanded = false;

    private bool isExpanded;
    private float hiddenPosX;
    private string lastObservedText = "";

    void Start()
    {
        if (trackerPanel == null)
            trackerPanel = GetComponent<RectTransform>();

        hiddenPosX = (autoCalculateHiddenX && trackerPanel != null)
            ? -trackerPanel.rect.width
            : manualHiddenX;

        isExpanded = startExpanded;
        ApplyPosition(instant: true);
        UpdateArrowVisual();

        if (toggleButton != null)
        {
            toggleButton.onClick.RemoveListener(ToggleDrawer);
            toggleButton.onClick.AddListener(ToggleDrawer);
        }
    }

    void Update()
    {
        ApplyPosition(instant: false);
        RefreshScrollContentIfChanged();
    }

    public void ToggleDrawer()
    {
        isExpanded = !isExpanded;
        UpdateArrowVisual();

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayClickSFX();

        if (isExpanded && objectivesScrollRect != null)
        {
            RebuildObjectivesLayout();
            objectivesScrollRect.verticalNormalizedPosition = 1f;
        }
    }

    public void SetExpanded(bool expanded)
    {
        if (isExpanded == expanded) return;
        isExpanded = expanded;
        UpdateArrowVisual();
    }

    private void ApplyPosition(bool instant)
    {
        if (trackerPanel == null) return;

        float targetX = isExpanded ? shownPosX : hiddenPosX;
        Vector2 pos = trackerPanel.anchoredPosition;

        pos.x = instant
            ? targetX
            : Mathf.Lerp(pos.x, targetX, Time.unscaledDeltaTime * slideSpeed);

        trackerPanel.anchoredPosition = pos;
    }

    private void UpdateArrowVisual()
    {
        if (toggleButtonText != null)
        {
            toggleButtonText.text = isExpanded ? "<" : ">";
        }
    }

    private void RefreshScrollContentIfChanged()
    {
        if (objectivesText == null) return;

        if (objectivesText.text != lastObservedText)
        {
            lastObservedText = objectivesText.text;
            RebuildObjectivesLayout();
        }
    }

    private void RebuildObjectivesLayout()
    {
        if (objectivesContentRect != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(objectivesContentRect);
        }
    }
}
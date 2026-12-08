using UnityEngine;
using UnityEngine.UI;

public class WorkerDurationSelector : MonoBehaviour
{
    [Header("1-5 Minute Preset Buttons (Index 0 = 1m ... Index 4 = 5m)")]
    public Button[] minuteButtons = new Button[5];

    [Header("Button Visual Feedback")]
    public Color selectedColor = new Color(0.85f, 0.72f, 0.35f, 1f);
    public Color normalColor = Color.white;

    public int SelectedMinutes { get; private set; } = 1;

    void Awake()
    {
        for (int i = 0; i < minuteButtons.Length; i++)
        {
            if (minuteButtons[i] == null) continue;

            int minutesValue = i + 1;
            minuteButtons[i].onClick.RemoveAllListeners();
            minuteButtons[i].onClick.AddListener(() => SelectMinutes(minutesValue));
        }
    }

    public void SelectMinutes(int minutes)
    {
        SelectedMinutes = Mathf.Clamp(minutes, 1, 5);
        RefreshButtonVisuals(true);

        if (BuildingUIManager.Instance != null)
        {
            BuildingUIManager.Instance.SetDurationMinutes(SelectedMinutes);
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayClickSFX();
        }
    }

    // Called silently by BuildingUIManager when opening the panel
    public void SetState(int minutes, bool interactable)
    {
        SelectedMinutes = Mathf.Clamp(minutes, 1, 5);
        RefreshButtonVisuals(interactable);
    }

    private void RefreshButtonVisuals(bool interactable)
    {
        for (int i = 0; i < minuteButtons.Length; i++)
        {
            if (minuteButtons[i] == null) continue;

            minuteButtons[i].interactable = interactable;

            Image btnImage = minuteButtons[i].GetComponent<Image>();
            if (btnImage != null)
            {
                btnImage.color = (i + 1 == SelectedMinutes) ? selectedColor : normalColor;
            }
        }
    }
}
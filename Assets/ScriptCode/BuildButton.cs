using UnityEngine;

public class BuildButton : MonoBehaviour
{
    // Drag your specific BuildingData (e.g., "BarracksData") in here
    public BuildingData buildingToBuild;

    // Link this to the button's OnClick() event in the Inspector
    public void OnClickSelectBuilding()
    {
        if (BuildMenuManager.Instance != null)
        {
            BuildMenuManager.Instance.SelectBuilding(buildingToBuild);
        }
        else if (BuildingPlacer.Instance != null)
        {
            BuildingPlacer.Instance.StartPlacement(buildingToBuild);
        }
    }
}
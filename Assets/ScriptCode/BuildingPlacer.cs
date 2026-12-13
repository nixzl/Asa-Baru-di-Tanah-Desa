using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.AI;

public class BuildingPlacer : MonoBehaviour
{
    [Header("Placement Settings")]
    public GameObject instructionTextUI;
    public LayerMask groundLayer;
    public GameObject buildMarkerPrefab;

    [Header("Build Area Boundary Visual")]
    public Color outOfBoundsColor = new Color(1f, 0.25f, 0.25f, 0.85f);

    public static BuildingPlacer Instance;
    public float lastPlacementTime = 0f;
    public BuildingData pendingBuilding;

    private GameObject previewBuilding;
    private float currentRotation = 0f;
    private int lastCancelFrame = -1;
    private bool isInsideBuildCircle = true;

    public bool IsPlacing => pendingBuilding != null || previewBuilding != null;
    public bool WasCanceledThisFrame => lastCancelFrame == Time.frameCount;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        if (groundLayer == 0)
        {
            groundLayer = LayerMask.GetMask("Ground");
        }
    }

    public void StartPlacement(BuildingData buildingToPlace)
    {
        if (previewBuilding != null) Destroy(previewBuilding);

        pendingBuilding = buildingToPlace;
        currentRotation = 0f;
        isInsideBuildCircle = true;

        previewBuilding = Instantiate(buildingToPlace.buildingPrefab);
        SetLayerRecursively(previewBuilding, LayerMask.NameToLayer("Ignore Raycast"));

        foreach (Collider col in previewBuilding.GetComponentsInChildren<Collider>())
            col.isTrigger = true;

        Rigidbody rb = previewBuilding.GetComponent<Rigidbody>();
        if (rb == null) rb = previewBuilding.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        BuildingValidator validator = previewBuilding.GetComponent<BuildingValidator>();
        if (validator == null) validator = previewBuilding.AddComponent<BuildingValidator>();
        validator.BeginBuildPhase(groundLayer, buildMarkerPrefab);

        if (instructionTextUI != null) instructionTextUI.SetActive(true);
    }

    public void CancelPlacement()
    {
        if (previewBuilding != null)
        {
            Destroy(previewBuilding);
            previewBuilding = null;
        }

        pendingBuilding = null;
        lastCancelFrame = Time.frameCount;

        if (instructionTextUI != null) instructionTextUI.SetActive(false);
    }

    void Update()
    {
        if (pendingBuilding != null && previewBuilding != null)
        {
            // Rotate building with R only (Scroll Wheel is reserved for Drone Camera zoom)
            if (Input.GetKeyDown(KeyCode.R)) currentRotation += 90f;

            // Cancel placement with Right-Click or Escape
            if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape))
            {
                CancelPlacement();
                return;
            }

            if (Camera.main == null) return;
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);

            if (Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, groundLayer))
            {
                previewBuilding.transform.position = hit.point;
                previewBuilding.transform.rotation = Quaternion.Euler(0, currentRotation, 0);

                // Check if cursor is inside the circular dirt build zone
                isInsideBuildCircle = BuildAreaLimiter.Instance == null ||
                                      BuildAreaLimiter.Instance.IsWithinBuildRadius(hit.point);

                if (Input.GetMouseButtonDown(0) && !EventSystem.current.IsPointerOverGameObject())
                {
                    if (!isInsideBuildCircle)
                    {
                        Debug.Log("Cannot place building here: outside the circular dirt build area!");
                        return;
                    }

                    BuildingValidator validator = previewBuilding.GetComponent<BuildingValidator>();
                    if (validator != null && !validator.IsValidPlacement)
                    {
                        Debug.Log("Cannot place building here: area is blocked!");
                        return;
                    }

                    if (ResourceManager.Instance.CanAfford(pendingBuilding.rockCost, pendingBuilding.woodCost))
                    {
                        ResourceManager.Instance.SpendResources(pendingBuilding.rockCost, pendingBuilding.woodCost);
                        ResourceManager.Instance.AddPopulation(pendingBuilding.workersProvided);

                        if (QuestManager.Instance != null)
                        {
                            QuestManager.Instance.OnBuildingConstructed(pendingBuilding.buildingName);
                            if (AudioManager.Instance != null)
                                AudioManager.Instance.PlayBuildingSFX();
                        }
                        lastPlacementTime = Time.time;

                        if (validator != null)
                        {
                            validator.RestoreAndCleanup();
                            Destroy(validator);
                        }

                        if (instructionTextUI != null) instructionTextUI.SetActive(false);

                        // Finalize placement: Restore default layers and solid colliders
                        SetLayerRecursively(previewBuilding, LayerMask.NameToLayer("Default"));
                        SavedBuildingIdentifier saveId = previewBuilding.GetComponent<SavedBuildingIdentifier>();
                        if (saveId == null) saveId = previewBuilding.AddComponent<SavedBuildingIdentifier>();
                        saveId.buildingName = pendingBuilding.buildingName;

                        Collider[] colliders = previewBuilding.GetComponentsInChildren<Collider>();
                        foreach (Collider col in colliders)
                        {
                            col.isTrigger = false;

                            // Carve a hole in the NavMesh for every BoxCollider (shed + fences)
                            if (col is BoxCollider box)
                            {
                                AddCarvingObstacle(box);
                            }
                        }

                        Destroy(previewBuilding.GetComponent<Rigidbody>());

                        previewBuilding = null;
                        pendingBuilding = null;
                    }
                }
            }
        }
    }

    void LateUpdate()
    {
        // Tint preview red whenever the cursor moves outside the circular dirt boundary
        if (previewBuilding != null && !isInsideBuildCircle)
        {
            foreach (Renderer rend in previewBuilding.GetComponentsInChildren<Renderer>())
            {
                foreach (Material mat in rend.materials)
                {
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", outOfBoundsColor);
                    if (mat.HasProperty("_Color")) mat.color = outOfBoundsColor;
                }
            }
        }
    }

    private void AddCarvingObstacle(BoxCollider box)
    {
        GameObject targetObj = box.gameObject;

        // Unity allows only one NavMeshObstacle per GameObject; create a child if one already exists
        if (targetObj.GetComponent<NavMeshObstacle>() != null)
        {
            GameObject subObstacle = new GameObject("NavMeshFenceObstacle");
            subObstacle.transform.SetParent(targetObj.transform, false);
            subObstacle.transform.localPosition = Vector3.zero;
            subObstacle.transform.localRotation = Quaternion.identity;
            subObstacle.transform.localScale = Vector3.one;
            targetObj = subObstacle;
        }

        NavMeshObstacle obstacle = targetObj.AddComponent<NavMeshObstacle>();
        obstacle.shape = NavMeshObstacleShape.Box;
        obstacle.center = box.center;
        obstacle.size = box.size;
        obstacle.carving = true;
    }

    private void SetLayerRecursively(GameObject obj, int newLayer)
    {
        obj.layer = newLayer;
        foreach (Transform child in obj.transform)
        {
            SetLayerRecursively(child.gameObject, newLayer);
        }
    }
}
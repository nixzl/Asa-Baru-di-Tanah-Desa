using UnityEngine;

public class BuildDroneCamera : MonoBehaviour
{
    public static BuildDroneCamera Instance;

    [Header("Cinemachine Cameras")]
    [Tooltip("Assign DroneCam (Priority 20).")]
    public GameObject droneCamObject;
    [Tooltip("Assign CinemachineCamera (player follow camera).")]
    public GameObject playerCamObject;

    [Header("Focus & Bounds (Circular Dirt Center)")]
    public Transform mapCenter;
    public float maxPanRadius = 30f;

    [Header("Movement (X & Z Plane)")]
    public float moveSpeed = 20f;
    public float dragPanSpeed = 0.045f;
    public float smoothTime = 10f;

    [Header("Rotation (Pitch X-Axis & Orbit)")]
    public float keyRotateSpeed = 80f;
    public float mouseRotateSpeed = 3.5f;
    public float defaultDronePitch = 65f;
    public float defaultDroneDistance = 26f;
    public float minPitchAngle = 25f;
    public float maxPitchAngle = 85f;

    [Header("Zoom (Distance)")]
    public float zoomSpeed = 14f;
    public float minZoomDistance = 10f;
    public float maxZoomDistance = 45f;

    private Vector3 targetFocus;
    private Vector3 currentFocus;
    private float targetYaw = 0f;
    private float currentYaw = 0f;
    private float targetPitch = 65f;
    private float currentPitch = 65f;
    private float targetDistance = 26f;
    private float currentDistance = 26f;

    private Vector3 lastMousePos;
    private bool isBuildModeActive = false;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        isBuildModeActive = false;
        if (droneCamObject != null) droneCamObject.SetActive(false);
        if (playerCamObject != null) playerCamObject.SetActive(true);
    }

    public void SetBuildMode(bool active)
    {
        if (isBuildModeActive == active) return;
        isBuildModeActive = active;

        if (active)
        {
            Vector3 startCenter = mapCenter != null ? mapCenter.position : Vector3.zero;
            targetFocus = startCenter;
            currentFocus = targetFocus;

            if (Camera.main != null)
            {
                targetYaw = Camera.main.transform.eulerAngles.y;
                currentYaw = targetYaw;
            }

            targetPitch = defaultDronePitch;
            currentPitch = defaultDronePitch;
            targetDistance = defaultDroneDistance;
            currentDistance = defaultDroneDistance;

            UpdateCameraTransform(instant: true);
        }

        if (droneCamObject != null) droneCamObject.SetActive(active);
        if (playerCamObject != null) playerCamObject.SetActive(!active);

        if (BuildAreaLimiter.Instance != null)
        {
            BuildAreaLimiter.Instance.SetCircleVisible(active);
        }
    }

    void Update()
    {
        if (!isBuildModeActive || droneCamObject == null) return;

        HandlePanInput();
        HandleRotationInput();
        HandleZoomInput();
        UpdateCameraTransform(instant: false);
    }

    private void HandlePanInput()
    {
        float h = 0f;
        float v = 0f;

        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) h -= 1f;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) h += 1f;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) v -= 1f;
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) v += 1f;

        Quaternion yawRot = Quaternion.Euler(0f, currentYaw, 0f);
        Vector3 forwardXZ = yawRot * Vector3.forward;
        Vector3 rightXZ = yawRot * Vector3.right;

        Vector3 moveDir = (forwardXZ * v + rightXZ * h).normalized;
        targetFocus += moveDir * moveSpeed * Time.unscaledDeltaTime;

        // Right-Mouse Drag pans across X and Z
        if (Input.GetMouseButtonDown(1))
        {
            lastMousePos = Input.mousePosition;
        }
        else if (Input.GetMouseButton(1) && !Input.GetKey(KeyCode.LeftShift))
        {
            Vector3 delta = Input.mousePosition - lastMousePos;
            lastMousePos = Input.mousePosition;

            targetFocus -= (rightXZ * delta.x + forwardXZ * delta.y) * dragPanSpeed;
        }

        // Clamp drone focus inside the circular dirt radius
        Vector3 center = mapCenter != null ? mapCenter.position : Vector3.zero;
        Vector3 offset = new Vector3(targetFocus.x - center.x, 0f, targetFocus.z - center.z);
        if (offset.magnitude > maxPanRadius)
        {
            offset = offset.normalized * maxPanRadius;
            targetFocus.x = center.x + offset.x;
            targetFocus.z = center.z + offset.z;
        }
        targetFocus.y = center.y;
    }

    private void HandleRotationInput()
    {
        // Q / E rotates around the village (Y-axis orbit)
        if (Input.GetKey(KeyCode.Q)) targetYaw -= keyRotateSpeed * Time.unscaledDeltaTime;
        if (Input.GetKey(KeyCode.E)) targetYaw += keyRotateSpeed * Time.unscaledDeltaTime;

        // T / F tilts camera pitch (X-axis rotation) — frees R for building rotation
        if (Input.GetKey(KeyCode.T)) targetPitch += keyRotateSpeed * 0.6f * Time.unscaledDeltaTime;
        if (Input.GetKey(KeyCode.F)) targetPitch -= keyRotateSpeed * 0.6f * Time.unscaledDeltaTime;

        // Middle-Mouse Drag (or Shift + Right-Mouse Drag) freely rotates Yaw & Pitch
        bool isOrbitDragging = Input.GetMouseButton(2) || (Input.GetMouseButton(1) && Input.GetKey(KeyCode.LeftShift));
        if (Input.GetMouseButtonDown(2) || (Input.GetMouseButtonDown(1) && Input.GetKey(KeyCode.LeftShift)))
        {
            lastMousePos = Input.mousePosition;
        }
        else if (isOrbitDragging)
        {
            Vector3 delta = Input.mousePosition - lastMousePos;
            lastMousePos = Input.mousePosition;

            targetYaw += delta.x * mouseRotateSpeed * 0.12f;
            targetPitch -= delta.y * mouseRotateSpeed * 0.12f;
        }

        targetPitch = Mathf.Clamp(targetPitch, minPitchAngle, maxPitchAngle);
    }

    private void HandleZoomInput()
    {
        float scroll = Input.mouseScrollDelta.y;
        if (Mathf.Abs(scroll) > 0.01f)
        {
            targetDistance = Mathf.Clamp(targetDistance - scroll * zoomSpeed * 0.25f, minZoomDistance, maxZoomDistance);
        }
    }

    private void UpdateCameraTransform(bool instant)
    {
        float t = instant ? 1f : Time.unscaledDeltaTime * smoothTime;

        currentFocus = Vector3.Lerp(currentFocus, targetFocus, t);
        currentYaw = Mathf.LerpAngle(currentYaw, targetYaw, t);
        currentPitch = Mathf.Lerp(currentPitch, targetPitch, t);
        currentDistance = Mathf.Lerp(currentDistance, targetDistance, t);

        Quaternion rotation = Quaternion.Euler(currentPitch, currentYaw, 0f);
        Vector3 camPos = currentFocus - (rotation * Vector3.forward * currentDistance);

        droneCamObject.transform.SetPositionAndRotation(camPos, rotation);
    }
}
using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class BuildAreaLimiter : MonoBehaviour
{
    public static BuildAreaLimiter Instance;

    [Header("Circular Dirt Build Area")]
    [Tooltip("Radius matching the circular dirt patch on the terrain.")]
    public float buildRadius = 24f;
    public float ringHeightOffset = 0.15f;
    public int ringSegments = 64;

    private LineRenderer lineRenderer;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        lineRenderer = GetComponent<LineRenderer>();
        ConfigureLineRenderer();
        SetCircleVisible(false);
    }

    public bool IsWithinBuildRadius(Vector3 worldPos)
    {
        float dx = worldPos.x - transform.position.x;
        float dz = worldPos.z - transform.position.z;
        return (dx * dx + dz * dz) <= (buildRadius * buildRadius);
    }

    public void SetCircleVisible(bool visible)
    {
        if (lineRenderer == null) return;

        if (visible) DrawRing();
        lineRenderer.enabled = visible;
    }

    private void ConfigureLineRenderer()
    {
        lineRenderer.useWorldSpace = true;
        lineRenderer.loop = true;
        lineRenderer.startWidth = 0.25f;
        lineRenderer.endWidth = 0.25f;
        lineRenderer.positionCount = ringSegments;

        if (lineRenderer.sharedMaterial == null)
        {
            lineRenderer.material = new Material(Shader.Find("Sprites/Default"));
            lineRenderer.startColor = new Color(1f, 0.85f, 0.25f, 0.85f);
            lineRenderer.endColor = new Color(1f, 0.85f, 0.25f, 0.85f);
        }
    }

    private void DrawRing()
    {
        lineRenderer.positionCount = ringSegments;
        float step = 360f / ringSegments;

        for (int i = 0; i < ringSegments; i++)
        {
            float rad = Mathf.Deg2Rad * (i * step);
            Vector3 pos = new Vector3(
                transform.position.x + Mathf.Cos(rad) * buildRadius,
                transform.position.y + ringHeightOffset,
                transform.position.z + Mathf.Sin(rad) * buildRadius
            );
            lineRenderer.SetPosition(i, pos);
        }
    }

    // Draws the circular dirt boundary in the Scene View for easy sizing
    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.8f, 0.1f, 0.9f);
        int steps = 48;
        Vector3 prev = transform.position + new Vector3(buildRadius, 0.2f, 0f);

        for (int i = 1; i <= steps; i++)
        {
            float rad = (i / (float)steps) * Mathf.PI * 2f;
            Vector3 next = transform.position + new Vector3(Mathf.Cos(rad) * buildRadius, 0.2f, Mathf.Sin(rad) * buildRadius);
            Gizmos.DrawLine(prev, next);
            prev = next;
        }
    }
}
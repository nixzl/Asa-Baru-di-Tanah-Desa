using UnityEngine;
using TMPro;

public class Floattext : MonoBehaviour
{
    public TMP_Text textMesh;
    public float floatSpeed = 1.2f;
    public float lifetime = 1.0f;
    public Vector3 worldScale = new Vector3(0.1f, 0.1f, 0.1f);

    private Camera mainCam;

    void Awake()
    {
        mainCam = Camera.main;
        if (textMesh == null) textMesh = GetComponentInChildren<TMP_Text>();

        transform.SetParent(null);
        transform.localScale = worldScale;
    }

    public void Setup(string message, Color color)
    {
        if (textMesh != null)
        {
            textMesh.text = message;
            textMesh.color = color;

            if (textMesh is TextMeshProUGUI uiText)
            {
                uiText.raycastTarget = false;
            }
        }
        Destroy(gameObject, lifetime);
    }

    void LateUpdate()
    {
        transform.position += Vector3.up * floatSpeed * Time.deltaTime;

        if (mainCam == null) mainCam = Camera.main;
        if (mainCam != null)
        {
            transform.rotation = mainCam.transform.rotation;
        }
    }
}
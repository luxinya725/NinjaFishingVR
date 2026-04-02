using UnityEngine;

[DisallowMultipleComponent]
public class BaitResultIndicatorUI : MonoBehaviour
{
    [Header("Screen Hook Result UI")]
    [Tooltip("Show a compact on-screen success/failure indicator after hook minigame ends.")]
    [SerializeField] private bool showResultIndicator = true;
    [Tooltip("If true, draw the screen indicator centered near the top so it is harder to miss.")]
    [SerializeField] private bool centerScreenIndicator = true;
    [SerializeField] private Vector2 indicatorPosition = new Vector2(20f, 20f);
    [SerializeField] private Vector2 indicatorSize = new Vector2(300f, 52f);

    [Header("World Hook Result UI")]
    [Tooltip("Show a world-space pulse ring around the bait so hook outcomes are visible in VR.")]
    [SerializeField] private bool showWorldSpacePulse = true;
    [SerializeField] private float worldPulseBaseRadius = 0.45f;
    [SerializeField] private float worldPulseRadiusExpand = 0.25f;
    [SerializeField] private float worldPulseHeight = 0.15f;
    [SerializeField] private float worldPulseRise = 0.2f;
    [SerializeField] private int worldPulseSegments = 48;
    [SerializeField] private float worldPulseWidth = 0.04f;
    [SerializeField] private float worldPulseSpeed = 3f;

    private Bait bait;
    private GUIStyle boxStyle;
    private Transform worldPulseTransform;
    private LineRenderer worldPulseRenderer;
    private Material worldPulseMaterial;

    private void Awake()
    {
        bait = GetComponent<Bait>();
    }

    private void LateUpdate()
    {
        UpdateWorldSpacePulse();
    }

    private void OnGUI()
    {
        if (!showResultIndicator)
        {
            return;
        }

        if (bait == null)
        {
            bait = GetComponent<Bait>();
            if (bait == null)
            {
                return;
            }
        }

        if (!bait.HasRecentHookResult)
        {
            return;
        }

        if (boxStyle == null)
        {
            boxStyle = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 18,
                fontStyle = FontStyle.Bold
            };
            boxStyle.normal.textColor = Color.white;
        }

        bool success = bait.LastHookResultWasCatch;
        string text = success ? "CATCH SUCCESS" : "FISH ESCAPED";

        Color previous = GUI.color;
        GUI.color = success
            ? new Color(0.15f, 0.7f, 0.2f, 0.95f)
            : new Color(0.82f, 0.2f, 0.2f, 0.95f);

        float width = Mathf.Max(80f, indicatorSize.x);
        float height = Mathf.Max(24f, indicatorSize.y);

        Rect rect;
        if (centerScreenIndicator)
        {
            float centeredX = (Screen.width - width) * 0.5f;
            float centeredY = Screen.height * 0.12f;
            rect = new Rect(centeredX, centeredY, width, height);
        }
        else
        {
            rect = new Rect(indicatorPosition.x, indicatorPosition.y, width, height);
        }

        GUI.Box(rect, text, boxStyle);

        GUI.color = previous;
    }

    private void UpdateWorldSpacePulse()
    {
        if (!showWorldSpacePulse)
        {
            SetWorldPulseActive(false);
            return;
        }

        if (bait == null)
        {
            bait = GetComponent<Bait>();
            if (bait == null)
            {
                SetWorldPulseActive(false);
                return;
            }
        }

        if (!bait.HasRecentHookResult)
        {
            SetWorldPulseActive(false);
            return;
        }

        EnsureWorldPulseExists();
        if (worldPulseRenderer == null)
        {
            return;
        }

        bool success = bait.LastHookResultWasCatch;
        float pulse = (Mathf.Sin(Time.time * Mathf.Max(0.1f, worldPulseSpeed)) + 1f) * 0.5f;
        float radius = Mathf.Max(0.05f, worldPulseBaseRadius + worldPulseRadiusExpand * pulse);
        float height = worldPulseHeight + worldPulseRise * pulse;
        float width = Mathf.Max(0.005f, worldPulseWidth * (1f - pulse * 0.35f));

        Color pulseColor = success
            ? new Color(0.2f, 0.95f, 0.35f, 0.95f)
            : new Color(0.95f, 0.25f, 0.25f, 0.95f);

        UpdateWorldPulseGeometry(transform.position + Vector3.up * height, radius, width, pulseColor);
        SetWorldPulseActive(true);
    }

    private void EnsureWorldPulseExists()
    {
        if (worldPulseRenderer != null)
        {
            return;
        }

        GameObject pulseObject = new GameObject("HookResultPulseRing");
        pulseObject.layer = gameObject.layer;
        pulseObject.transform.SetParent(transform, worldPositionStays: false);
        pulseObject.transform.localPosition = Vector3.zero;
        pulseObject.transform.localRotation = Quaternion.identity;
        pulseObject.transform.localScale = Vector3.one;

        worldPulseTransform = pulseObject.transform;
        worldPulseRenderer = pulseObject.AddComponent<LineRenderer>();
        worldPulseRenderer.useWorldSpace = true;
        worldPulseRenderer.loop = true;
        worldPulseRenderer.alignment = LineAlignment.View;
        worldPulseRenderer.textureMode = LineTextureMode.Stretch;
        worldPulseRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        worldPulseRenderer.receiveShadows = false;
        worldPulseRenderer.widthMultiplier = Mathf.Max(0.005f, worldPulseWidth);
        worldPulseRenderer.positionCount = Mathf.Max(12, worldPulseSegments);

        Shader lineShader = Shader.Find("Sprites/Default");
        if (lineShader == null)
        {
            lineShader = Shader.Find("Unlit/Color");
        }

        if (lineShader != null)
        {
            worldPulseMaterial = new Material(lineShader)
            {
                name = "HookResultPulseMaterial"
            };
            worldPulseRenderer.sharedMaterial = worldPulseMaterial;
        }

        pulseObject.SetActive(false);
    }

    private void UpdateWorldPulseGeometry(Vector3 center, float radius, float width, Color color)
    {
        if (worldPulseRenderer == null)
        {
            return;
        }

        int segments = Mathf.Max(12, worldPulseSegments);
        worldPulseRenderer.positionCount = segments;
        worldPulseRenderer.widthMultiplier = width;
        worldPulseRenderer.startColor = color;
        worldPulseRenderer.endColor = color;

        if (worldPulseMaterial != null)
        {
            worldPulseMaterial.color = color;
        }

        for (int i = 0; i < segments; i++)
        {
            float t = (float)i / segments;
            float angle = t * Mathf.PI * 2f;
            float x = Mathf.Cos(angle) * radius;
            float z = Mathf.Sin(angle) * radius;
            worldPulseRenderer.SetPosition(i, center + new Vector3(x, 0f, z));
        }
    }

    private void SetWorldPulseActive(bool active)
    {
        if (worldPulseTransform == null)
        {
            return;
        }

        if (worldPulseTransform.gameObject.activeSelf != active)
        {
            worldPulseTransform.gameObject.SetActive(active);
        }
    }

    private void OnDestroy()
    {
        if (worldPulseMaterial != null)
        {
            Destroy(worldPulseMaterial);
        }

        if (worldPulseTransform != null)
        {
            Destroy(worldPulseTransform.gameObject);
        }
    }
}

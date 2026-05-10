using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class HologramProjector : MonoBehaviour
{
    public enum FishType
    {
        None,
        Angelfish,
        Bass,
        Goldfish,
        Mermaid,
        NeonTetra,
        Pufferfish,
        Shark,
        Whale
    }

    [Header("Fish")]
    [SerializeField] public FishType activeFish;
    [SerializeField] private Transform fishHolder;

    [Header("Projection")]
    [SerializeField] private float projectionDistance = 3f;
    [SerializeField] private float maxRayDistance = 5f;
    [SerializeField] private LayerMask obstructionMask = ~0;
    [SerializeField] private float obstructionPadding = 0.05f;

    [Header("Motion")]
    [SerializeField] private float easeSpeed = 8f;

    private Rigidbody currentFishRb;
    private GameObject currentFishObject;

    private Collider[] projectorColliders;
    private Collider[] currentFishColliders;

    private FishType lastFish;

    private void Awake()
    {
        projectorColliders = GetComponentsInChildren<Collider>();

        InitializeChildFish();

        SetFish(activeFish);
        lastFish = activeFish;
    }

    private void Update()
    {
        if (activeFish != lastFish)
        {
            SetFish(activeFish);
            lastFish = activeFish;
        }
    }

    private void FixedUpdate()
    {
        if (currentFishRb == null)
            return;

        Vector3 origin = transform.position;
        Vector3 direction = transform.up;

        bool blocked = RaycastIgnoringProjectorAndFish(
            origin,
            direction,
            maxRayDistance,
            out RaycastHit hit
        );

        float targetDistance = projectionDistance;

        if (blocked && hit.distance < projectionDistance)
        {
            if (hit.distance < 0.25f)
            {
                currentFishObject.SetActive(false);
                return;
            }

            targetDistance = hit.distance - obstructionPadding;
        }
        else
        {
            currentFishObject.SetActive(true);
        }

        Vector3 targetPosition = origin + direction * targetDistance;

        float t = 1f - Mathf.Exp(-easeSpeed * Time.fixedDeltaTime);

        Vector3 newPosition = Vector3.Lerp(
            currentFishRb.position,
            targetPosition,
            t
        );

        currentFishRb.MovePosition(newPosition);
    }

    private void InitializeChildFish()
    {
        foreach (Transform child in fishHolder)
        {
            GameObject fishObject = child.gameObject;

            FishCompetitor fish = fishObject.GetComponent<FishCompetitor>();
            if (fish != null)
            {
                fish.InitializePreview();
            }

            Rigidbody rb = fishObject.GetComponent<Rigidbody>();
            if (rb == null)
            {
                rb = fishObject.AddComponent<Rigidbody>();
            }

            rb.isKinematic = true;
            rb.useGravity = false;

            fishObject.SetActive(false);
        }
    }

    public void SetFish(FishType type)
    {
        if (currentFishObject != null)
        {
            currentFishObject.SetActive(false);
        }

        if (type == FishType.None) return;

        Transform selected = fishHolder.Find(type.ToString());

        if (selected == null)
        {
            Debug.LogWarning($"{name}: No child fish named '{type}'.");
            currentFishObject = null;
            currentFishRb = null;
            currentFishColliders = null;
            return;
        }

        currentFishObject = selected.gameObject;
        currentFishObject.SetActive(true);

        currentFishRb = currentFishObject.GetComponent<Rigidbody>();
        currentFishColliders = currentFishObject.GetComponentsInChildren<Collider>();

        Vector3 startPosition = transform.position + transform.up * projectionDistance;
        currentFishRb.position = startPosition;
    }

    private bool RaycastIgnoringProjectorAndFish(
        Vector3 origin,
        Vector3 direction,
        float distance,
        out RaycastHit validHit
    )
    {
        RaycastHit[] hits = Physics.RaycastAll(
            origin,
            direction,
            distance,
            obstructionMask,
            QueryTriggerInteraction.Ignore
        );

        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            if (IsProjectorCollider(hit.collider))
                continue;

            if (IsCurrentFishCollider(hit.collider))
                continue;

            validHit = hit;
            return true;
        }

        validHit = default;
        return false;
    }

    private bool IsProjectorCollider(Collider col)
    {
        foreach (Collider ownCol in projectorColliders)
        {
            if (col == ownCol)
                return true;
        }

        return false;
    }

    private bool IsCurrentFishCollider(Collider col)
    {
        if (currentFishColliders == null)
            return false;

        foreach (Collider fishCol in currentFishColliders)
        {
            if (col == fishCol)
                return true;
        }

        return false;
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 origin = transform.position;
        Vector3 direction = transform.up;

        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(origin, origin + direction * maxRayDistance);

        Gizmos.color = Color.magenta;
        Gizmos.DrawSphere(origin + direction * projectionDistance, 0.1f);
    }
}
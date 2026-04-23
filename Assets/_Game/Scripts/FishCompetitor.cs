using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class FishCompetitor : MonoBehaviour
{
    [Header("Fish Data")]
    [SerializeField] private string fishName = "Standard Fish";
    [Tooltip("Higher number = more likely to spawn")]
    [SerializeField] private float spawnWeight = 50f; 
    [SerializeField] private float swimSpeed = 3f;
    [SerializeField] private float despawnProbability = 10f;
    [Tooltip("Chance of biting (0-1)")]
    [SerializeField] private float biteProbability = 0.2f;
    [Tooltip("Hook minigame difficulty: 0 = easy, 1 = hard. If <= 0, Bait can infer difficulty from fish stats.")]
    [Range(0f, 1f)]
    [SerializeField] private float minigameDifficulty = 0f;

    private Bait targetBait;
    
    public enum FishState { Idle, Attracted, Biting, BiteFail, Caught }
    [Header("Fish Competitor")]
    public FishState currentState = FishState.Idle;

    private FishRaceManager fishRaceManager;
    private Vector3 wanderTarget;
    private Rigidbody fishRigidbody;
    
    // How fast fish will rush to the bait
    private float biteSpeed = 6f;
    [SerializeField] private float idleSurfaceClearance = 0.25f;
    [SerializeField] private float biteSurfaceClearance = 0.15f;
    [SerializeField] private float bodyTopExtraClearance = 0.05f;
    [SerializeField] private bool ignoreWaterColliders = true;
    [SerializeField] private string waterTag = "Water";
    [Header("Bite Tuning")]
    [SerializeField] private float biteHorizontalRange = 0.45f;
    [SerializeField] private float biteVerticalTolerance = 1.0f;
    [SerializeField] private int maxFailedBiteAttemptsBeforeAutoHook = 4;
    [SerializeField] private float maxBiteTimeBeforeAutoHook = 6f;
    [SerializeField] private float biteAttemptInterval = 0.35f;
    private Vector3 initialBitePosition;
    private float surfaceTopOffset;
    [SerializeField] private float maxAttractedTimeBeforeBite = 3.5f;
    private float attractedStateElapsed;
    private int failedBiteAttempts;
    private float biteStateElapsed;
    private float biteAttemptTimer;

    public string FishName => fishName;
    public float BiteProbability => biteProbability;
    public float MinigameDifficulty => minigameDifficulty;
    public float DespawnProbability => despawnProbability;
    public float SwimSpeed => swimSpeed;
    public float SpawnWeight => spawnWeight;

    public void InitializeIdle(FishRaceManager fishRaceManager)
    {
        this.fishRaceManager = fishRaceManager;
        currentState = FishState.Idle;

        // Setup Rigidbody for swimming (no gravity, kinematic movement)
        fishRigidbody = GetComponent<Rigidbody>();
        if (fishRigidbody == null)
        {
            fishRigidbody = gameObject.AddComponent<Rigidbody>();
        }

        fishRigidbody.useGravity = false;
        fishRigidbody.isKinematic = true;
        if (!fishRigidbody.isKinematic)
        {
            fishRigidbody.linearVelocity = Vector3.zero;
            fishRigidbody.angularVelocity = Vector3.zero;
        }

        if (ignoreWaterColliders)
        {
            IgnoreTaggedColliders(waterTag);
        }

        RefreshSurfaceTopOffset();

        PickNewWanderTarget();
    }

    public void StartRace(Bait bait)
    {
        if (bait == null || currentState == FishState.Caught)
        {
            return;
        }

        targetBait = bait;
        currentState = FishState.Attracted;
        attractedStateElapsed = 0f;
        failedBiteAttempts = 0;
        biteStateElapsed = 0f;
        biteAttemptTimer = 0f;
    }

    void Update()
    {
        if (currentState != FishState.Idle && currentState != FishState.Caught && !HasTargetBait())
        {
            OnLoseRace();
            return;
        }

        // Fish idles -> is attracted -> bites -> back off if fail -> (restart biting) -> Caught
        if (currentState == FishState.Idle)
        {
            WanderAroundLake();
        }
        else if (currentState == FishState.Attracted && HasTargetBait())
        {
            SwimToBait();
        }
        else if (currentState == FishState.Biting && HasTargetBait())
        {
            BiteBait();
        }
        else if (currentState == FishState.BiteFail && HasTargetBait())
        {
            BiteBackOff();
        }
        // If state is Caught, do absolutely nothing. Let the bait carry the fish!
    }

    private void WanderAroundLake()
    {
        Vector3 nextPos = Vector3.MoveTowards(transform.position, wanderTarget, (swimSpeed * 0.5f) * Time.deltaTime);
        nextPos = ClampBelowWaterSurface(nextPos, idleSurfaceClearance);
        MoveToPosition(nextPos);
        transform.LookAt(wanderTarget);

        if (Vector3.Distance(transform.position, wanderTarget) < 1f)
        {
            PickNewWanderTarget();
        }
    }

    private void PickNewWanderTarget()
    {
        // Ask the manager for a safe, raycasted spot
        if (fishRaceManager != null)
        {
            wanderTarget = fishRaceManager.GetRandomUnderwaterPosition();
            return;
        }

        wanderTarget = transform.position;
    }

    private void SwimToBait()
    {
        attractedStateElapsed += Time.deltaTime;
        transform.LookAt(targetBait.transform.position);

        // Check if fish is close enough to start biting
        bool shouldStartBiting = IsWithinBiteRange();
        if (!shouldStartBiting && maxAttractedTimeBeforeBite > 0f && attractedStateElapsed >= maxAttractedTimeBeforeBite)
        {
            shouldStartBiting = IsCloseEnoughForForcedBiteStart();
        }

        if (shouldStartBiting)
        {
            initialBitePosition = transform.position;
            currentState = FishState.Biting;
            biteStateElapsed = 0f;
            failedBiteAttempts = 0;
            biteAttemptTimer = 0f;
            attractedStateElapsed = 0f;
        }
        Vector3 nextPos = Vector3.MoveTowards(transform.position, targetBait.transform.position, swimSpeed * Time.deltaTime);
        nextPos = ClampBelowWaterSurface(nextPos, biteSurfaceClearance);
        MoveToPosition(nextPos);
    }
    
    private void BiteBait()
    {
        transform.LookAt(targetBait.transform.position);
        biteStateElapsed += Time.deltaTime;
        biteAttemptTimer += Time.deltaTime;

        bool inRange = IsWithinBiteRange();
        bool canAttemptBite = inRange && biteAttemptTimer >= Mathf.Max(0.05f, biteAttemptInterval);

        if (!inRange)
        {
            // Keep pursuing while in bite state so fast or moving bobbers are still catchable.
            Vector3 chasePos = Vector3.MoveTowards(transform.position, targetBait.transform.position, biteSpeed * Time.deltaTime);
            chasePos = ClampBelowWaterSurface(chasePos, biteSurfaceClearance);
            MoveToPosition(chasePos);
        }

        if (canAttemptBite)
        {
            biteAttemptTimer = 0f;
            bool forceHook = (maxFailedBiteAttemptsBeforeAutoHook > 0 && failedBiteAttempts >= maxFailedBiteAttemptsBeforeAutoHook)
                || (maxBiteTimeBeforeAutoHook > 0f && biteStateElapsed >= maxBiteTimeBeforeAutoHook);

            float biteChance = biteProbability;
            if (forceHook || Random.value < biteChance)
            {
                currentState = FishState.Caught;
                targetBait.DeclareWinner(this);
                // Debug.Log("Fish hooked. Starting hook minigame.");
                return;
            }
            else
            {
                failedBiteAttempts++;
                // Debug.Log("failed bite, backing off");
                currentState = FishState.BiteFail;
            }
        }

        // Safety fallback: if fish stays engaged too long, force a hook to avoid deadlock.
        if (maxBiteTimeBeforeAutoHook > 0f && biteStateElapsed >= maxBiteTimeBeforeAutoHook * 1.25f)
        {
            currentState = FishState.Caught;
            targetBait.DeclareWinner(this);
            return;
        }

        Vector3 nextPos = Vector3.MoveTowards(transform.position, targetBait.transform.position, biteSpeed * Time.deltaTime);
        nextPos = ClampBelowWaterSurface(nextPos, biteSurfaceClearance);
        MoveToPosition(nextPos);
    }

    private Vector3 ClampBelowWaterSurface(Vector3 position, float clearance)
    {
        if (fishRaceManager == null)
        {
            return position;
        }

        if (surfaceTopOffset <= 0f)
        {
            RefreshSurfaceTopOffset();
        }

        float maxY = fishRaceManager.WaterSurfaceY - Mathf.Abs(clearance) - surfaceTopOffset;
        if (position.y > maxY)
        {
            position.y = maxY;
        }

        return position;
    }

    private void RefreshSurfaceTopOffset()
    {
        float maxTopOffset = 0f;

        Collider[] colliders = GetComponentsInChildren<Collider>();
        for (int i = 0; i < colliders.Length; i++)
        {
            Collider col = colliders[i];
            if (col == null || !col.enabled)
            {
                continue;
            }

            float offset = col.bounds.max.y - transform.position.y;
            if (offset > maxTopOffset)
            {
                maxTopOffset = offset;
            }
        }

        if (maxTopOffset <= 0f)
        {
            Renderer[] renderers = GetComponentsInChildren<Renderer>();
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer rendererComp = renderers[i];
                if (rendererComp == null || !rendererComp.enabled)
                {
                    continue;
                }

                float offset = rendererComp.bounds.max.y - transform.position.y;
                if (offset > maxTopOffset)
                {
                    maxTopOffset = offset;
                }
            }
        }

        surfaceTopOffset = Mathf.Max(0f, maxTopOffset + Mathf.Abs(bodyTopExtraClearance));
    }

    private void MoveToPosition(Vector3 nextPos)
    {
        if (fishRigidbody != null)
        {
            fishRigidbody.MovePosition(nextPos);
            return;
        }

        transform.position = nextPos;
    }

    private bool HasTargetBait()
    {
        return targetBait != null && targetBait.transform != null;
    }

    private bool IsWithinBiteRange()
    {
        if (!HasTargetBait())
        {
            return false;
        }

        Vector3 toBait = targetBait.transform.position - transform.position;
        float horizontalDistance = new Vector2(toBait.x, toBait.z).magnitude;
        float verticalDistance = Mathf.Abs(toBait.y);
        float dynamicHorizontalRange = Mathf.Max(biteHorizontalRange, (targetBait.biteRadius > 0f ? targetBait.biteRadius * 0.85f : 0.45f));
        float verticalCompensation = Mathf.Max(0f, surfaceTopOffset + Mathf.Abs(biteSurfaceClearance));
        float dynamicVerticalTolerance = Mathf.Max(biteVerticalTolerance, targetBait.biteRadius + verticalCompensation);
        return horizontalDistance <= dynamicHorizontalRange && verticalDistance <= dynamicVerticalTolerance;
    }

    private bool IsCloseEnoughForForcedBiteStart()
    {
        if (!HasTargetBait())
        {
            return false;
        }

        Vector3 toBait = targetBait.transform.position - transform.position;
        float horizontalDistance = new Vector2(toBait.x, toBait.z).magnitude;
        float forcedRange = Mathf.Max(targetBait.biteRadius * 1.5f, biteHorizontalRange * 2f);
        return horizontalDistance <= forcedRange;
    }

    private void IgnoreTaggedColliders(string targetTag)
    {
        if (string.IsNullOrWhiteSpace(targetTag))
        {
            return;
        }

        Collider[] myColliders = GetComponentsInChildren<Collider>(includeInactive: false);
        if (myColliders == null || myColliders.Length == 0)
        {
            return;
        }

        Collider[] allSceneColliders = FindObjectsByType<Collider>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < allSceneColliders.Length; i++)
        {
            Collider sceneCollider = allSceneColliders[i];
            if (sceneCollider == null || !sceneCollider.enabled)
            {
                continue;
            }

            if (!sceneCollider.CompareTag(targetTag))
            {
                continue;
            }

            for (int j = 0; j < myColliders.Length; j++)
            {
                Collider myCollider = myColliders[j];
                if (myCollider == null || !myCollider.enabled)
                {
                    continue;
                }

                Physics.IgnoreCollision(myCollider, sceneCollider, true);
            }
        }
    }

    private void BiteBackOff()
    {
        // Move slowly back and prepare for another bite
        if (Vector3.Distance(transform.position, initialBitePosition) <= 0.1f)
        {
            // TODO: Maybe make this random for when it starts biting again?
            // And/or add that randomly the fish leaves and is uninterested.
            currentState = FishState.Biting;
            biteStateElapsed = 0f;
            biteAttemptTimer = 0f;
        }
        Vector3 nextPos = Vector3.MoveTowards(transform.position, initialBitePosition, 0.1f * biteSpeed * Time.deltaTime);
        nextPos = ClampBelowWaterSurface(nextPos, biteSurfaceClearance);
        MoveToPosition(nextPos);
    }

    public void OnLoseRace()
    {
        targetBait = null;
        currentState = FishState.Idle;
        attractedStateElapsed = 0f;
        failedBiteAttempts = 0;
        biteStateElapsed = 0f;
        biteAttemptTimer = 0f;
        PickNewWanderTarget();
    }

    public void OnCaught()
    {
        currentState = FishState.Caught;
    }
}
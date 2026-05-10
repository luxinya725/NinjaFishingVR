// using UnityEditor.ShortcutManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(XRGrabInteractable))]

[RequireComponent(typeof(FishCatch))]
[RequireComponent(typeof(FishHologramMode))]
public class FishCompetitor : MonoBehaviour
{
    [Header("Fish Data")]
    [SerializeField] public string fishName = "Standard Fish";
    // [Tooltip("Higher number = more likely to spawn")]
    [SerializeField] private float spawnWeight = 50f;
    [SerializeField] private float swimSpeed = 3f;
    private float biteSpeed = 1f;
    [SerializeField] private float despawnProbability = 10f;
    // [Tooltip("Chance of biting (0-1)")]
    // [Tooltip("Hook minigame difficulty: 0 = easy, 1 = hard. If <= 0, Bait can infer difficulty from fish stats.")]
    [Range(0f, 1f)]
    [SerializeField] private float minigameDifficulty = 0f;
    [Range(0f, 1f)]
    [SerializeField] private float attractionProbability = 0f;
    [Range(0f, 1f)]
    [SerializeField] private float biteProbability = 0.2f;

    public enum FishState { Idle, Attracted, Biting, BiteFail, Hooked, Caught, Preview }
    
    [Header("Bite Tuning")]
    [SerializeField] private FishState currentState = FishState.Idle;
    [SerializeField] private float biteDetectionRadius = 0.45f;
    [SerializeField] private int maxFailedBiteAttemptsBeforeAutoHook = 4; // Look into 
    [SerializeField] private float maxBiteTimeBeforeAutoHook = 6f; // look into as well
    [SerializeField] private float biteAttemptInterval = 0.35f;
    [SerializeField] private float maxAttractedTimeBeforeBite = 3.5f; // look into
    [SerializeField] private float wanderTurnSpeedDegrees = 180f;
    [SerializeField] private float chaseTurnSpeedDegrees = 360f;
    [SerializeField] private float disengageTurnSpeedDegrees = 240f;
    [SerializeField] private float biteTurnSpeedDegrees = 540f;

    private Bait targetBait;
    private FishRaceManager fishRaceManager;
    private Vector3 wanderTarget;
    private Vector3 swimDirection;
    private Rigidbody fishRigidbody;
    private XRGrabInteractable grabInteractable;
    private FishCatch fishCatch;
    private Vector3 initialBitePosition;

    private float surfaceTopOffset;
    private float attractedStateElapsed;
    private int failedBiteAttempts;
    private float biteStateElapsed;
    private float biteAttemptTimer;
    private bool canReactivateInWater;

    private readonly float idleSurfaceClearance = 0.25f;
    private readonly float biteSurfaceClearance = 0.15f;
    private readonly float bodyTopExtraClearance = 0.05f;

    // How fast fish will rush to the bait
    private readonly float biteVerticalTolerance = 0.2f;

    public string FishName => fishName;
    public float BiteProbability => biteProbability;
    public float AttractionProbability => attractionProbability;
    public float MinigameDifficulty => minigameDifficulty;
    public float DespawnProbability => despawnProbability;
    public float SwimSpeed => swimSpeed * 0.2f;
    public float SpawnWeight => spawnWeight;
    public bool IsSliceable => currentState == FishState.Caught;
    public FishState CurrentState => currentState;

    [SerializeField] private float bumpMinSpeed = 0.1f;
    [SerializeField] private float bumpMaxSpeed = 0.6f;
    [SerializeField] private SoundDefinition audioBump;


    public void Awake()
    {
        if (currentState == FishState.Preview)
        {
            InitializePreview();
        }
        else
        {
            Initialize();
        }
    }

    private void Initialize()
    {
        if (grabInteractable == null) grabInteractable = GetComponent<XRGrabInteractable>();
        if (fishCatch == null) fishCatch = GetComponent<FishCatch>();
        if (fishRigidbody == null) fishRigidbody = GetComponent<Rigidbody>();
        animators = GetComponentsInChildren<Animator>(includeInactive: true);
        CacheDefaultAnimatorControllers();
        biteSpeed = swimSpeed*1.2f;
    }

    private void SetLayerAndTagRecursive(GameObject obj, int layer, string tagName)
    {
        obj.tag = tagName;
        obj.layer = layer;

        foreach (Transform child in obj.transform)
        {
            SetLayerAndTagRecursive(child.gameObject, layer, tagName);
        }
    }

    public void InitializePreview()
    {
        Initialize();
        currentState = FishState.Preview;
        fishRigidbody.isKinematic = true;
        grabInteractable.enabled = false;

        foreach (Collider col in GetComponentsInChildren<Collider>())
        {
            col.enabled = false;
        }

        SetLayerAndTagRecursive(gameObject, LayerMask.NameToLayer("Hologram"), "Untagged");

        RandomFishVariant rand = GetComponent<RandomFishVariant>();
        rand.enabled = false;
        
        FishHologramMode holo = GetComponent<FishHologramMode>();
        holo.ApplyHologramMode();
    }

    public void InitializeIdle(FishRaceManager fishRaceManager)
    {
        grabInteractable.enabled = false;
        this.fishRaceManager = fishRaceManager;

        currentState = FishState.Idle;
        fishRigidbody.useGravity = false;
        fishRigidbody.isKinematic = true;

        biteSpeed = swimSpeed*1.2f;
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
        if (currentState == FishState.Preview) { return; }

        if (currentState != FishState.Idle && currentState != FishState.Caught && currentState != FishState.Hooked && !HasTargetBait())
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
        else if (currentState == FishState.Hooked && HasTargetBait())
        {
            FollowHookMinigameCircle();
        }
        // If state is Caught, do absolutely nothing. Let the bait carry the fish!
    }

    private void LateUpdate()
    {
        RestoreAnimatedModelScales();
    }

    private void FollowHoloTarget()
    {
        throw new System.NotImplementedException();
    }

    private void WanderAroundLake()
    {
        Vector3 flatWanderTarget = wanderTarget;
        flatWanderTarget.y = transform.position.y;

        Vector3 toTarget = flatWanderTarget - transform.position;

        if (toTarget.sqrMagnitude < 1.0f * 1.0f)
        {
            PickNewWanderTarget();
        }

        Vector3 nextPos = SteerPositionTowards(
            wanderTarget,
            swimSpeed * 0.2f,
            wanderTurnSpeedDegrees,
            idleSurfaceClearance
        );

        MoveToPosition(nextPos);
    }

    private Vector3 SteerPositionTowards(Vector3 targetPosition, float speed, float turnSpeedDegrees, float surfaceClearance)
    {
        Vector3 toTarget = targetPosition - transform.position;

        if (toTarget.sqrMagnitude < 0.001f)
            return transform.position;

        Vector3 desiredDirection = toTarget.normalized;

        if (swimDirection.sqrMagnitude < 0.001f)
            swimDirection = transform.forward;

        swimDirection = Vector3.RotateTowards(
            swimDirection,
            desiredDirection,
            turnSpeedDegrees * Mathf.Deg2Rad * Time.deltaTime,
            0f
        ).normalized;

        Vector3 nextPos = transform.position + swimDirection * speed * Time.deltaTime;
        nextPos = ClampBelowWaterSurface(nextPos, surfaceClearance);

        transform.rotation = Quaternion.LookRotation(swimDirection, Vector3.up);

        return nextPos;
    }

    private Vector3 SteerArriveTowards(Vector3 targetPosition, float maxSpeed, float turnSpeedDegrees, float surfaceClearance, float slowRadius, float stopRadius)
    {
        Vector3 toTarget = targetPosition - transform.position;
        float distance = toTarget.magnitude;

        if (distance < stopRadius)
        {
            if (swimDirection.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(swimDirection, Vector3.up);
            }

            return transform.position;
        }

        Vector3 desiredDirection = toTarget / distance;

        if (swimDirection.sqrMagnitude < 0.001f)
        {
            swimDirection = transform.forward;
        }

        swimDirection = Vector3.RotateTowards(
            swimDirection,
            desiredDirection,
            turnSpeedDegrees * Mathf.Deg2Rad * Time.deltaTime,
            0f
        ).normalized;

        float speedMultiplier = Mathf.Clamp01(distance / slowRadius);
        float speed = maxSpeed * speedMultiplier;

        Vector3 nextPos = transform.position + swimDirection * speed * Time.deltaTime;
        nextPos = ClampBelowWaterSurface(nextPos, surfaceClearance);

        transform.rotation = Quaternion.LookRotation(swimDirection, Vector3.up);

        return nextPos;
    }

    private void PickNewWanderTarget()
    {
        if (fishRaceManager != null)
        {
            wanderTarget = fishRaceManager.GetRandomUnderwaterPosition();
        }
        else
        {
            wanderTarget = transform.position;
        }

        // Only initialize once. Do NOT reset this every time,
        // or the fish will snap to the new target direction.
        if (swimDirection.sqrMagnitude < 0.001f)
        {
            Vector3 initialDirection = wanderTarget - transform.position;

            if (initialDirection.sqrMagnitude > 0.001f)
            {
                swimDirection = initialDirection.normalized;
            }
            else
            {
                swimDirection = transform.forward;
            }
        }
    }

    private void SwimToBait()
    {
        attractedStateElapsed += Time.deltaTime;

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
            return;
        }

        Vector3 nextPos = SteerPositionTowards(
            targetBait.transform.position,
            swimSpeed * 0.2f,
            chaseTurnSpeedDegrees,
            biteSurfaceClearance
        );

        MoveToPosition(nextPos);
    }
    
    private void BiteBait()
    {
        biteStateElapsed += Time.deltaTime;
        biteAttemptTimer += Time.deltaTime;

        bool inRange = IsWithinBiteRange();
        bool canAttemptBite = inRange && biteAttemptTimer >= Mathf.Max(0.05f, biteAttemptInterval);

        if (!inRange)
        {
            // Keep pursuing while in bite state so fast or moving bobbers are still catchable.
            Vector3 chasePos = SteerPositionTowards(
                targetBait.transform.position,
                biteSpeed,
                biteTurnSpeedDegrees,
                biteSurfaceClearance
            );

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
                OnHooked();
                targetBait.DeclareWinner(this);
                // Debug.Log("Fish hooked. Starting hook minigame.");
                HapticManager.Instance.Play(HapticManager.HapticType.FishingRod_Hooked, "right"); // TODO: Get the fishing rod hand and play that
                return;
            }
            else
            {
                HapticManager.Instance.Play(HapticManager.HapticType.FishingRod_Bite, "right"); // TODO: Get the fishing rod hand and play that
                failedBiteAttempts++;
                // Debug.Log("failed bite, backing off");
                currentState = FishState.BiteFail;
            }
        }

        // Safety fallback: if fish stays engaged too long, force a hook to avoid deadlock.
        if (maxBiteTimeBeforeAutoHook > 0f && biteStateElapsed >= maxBiteTimeBeforeAutoHook * 1.25f)
        {
            OnHooked();
            targetBait.DeclareWinner(this);
            return;
        }

        Vector3 nextPos = SteerPositionTowards(
            targetBait.transform.position,
            biteSpeed,
            biteTurnSpeedDegrees,
            biteSurfaceClearance
        );

        MoveToPosition(nextPos);
    }

    private void FollowHookMinigameCircle()
    {
        if (!HasTargetBait())
        {
            // OnLoseRace();
            return;
        }

        BaitHookMinigameController hookMinigame = targetBait.GetComponent<BaitHookMinigameController>();

        if (hookMinigame == null || !hookMinigame.IsActive)
        {
            // OnLoseRace();
            return;
        }

        Vector3 hookCircleTarget = hookMinigame.HookCirclePosition;

        // Follow the circle in X/Z, but keep the fish below the surface.
        hookCircleTarget.y = Mathf.Min(
            hookCircleTarget.y - biteSurfaceClearance,
            transform.position.y
        );

        Vector3 nextPos = SteerArriveTowards(
            hookCircleTarget,
            biteSpeed,
            biteTurnSpeedDegrees,
            biteSurfaceClearance,
            slowRadius: 0.5f,
            stopRadius: 0.15f
        );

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
        transform.position = nextPos;
    }

    private bool HasTargetBait()
    {
        return targetBait != null && targetBait.transform != null;
    }

    private bool IsWithinBiteRange()
    {
        if (!HasTargetBait()) { return false; }

        Vector3 toBait = targetBait.transform.position - transform.position;
        float horizontalDistance = new Vector2(toBait.x, toBait.z).magnitude;
        float verticalDistance = Mathf.Abs(toBait.y);
        float dynamicHorizontalRange = Mathf.Max(biteDetectionRadius, targetBait.biteRadius);
        float verticalCompensation = Mathf.Max(0f, surfaceTopOffset + Mathf.Abs(biteSurfaceClearance));
        float dynamicVerticalTolerance = Mathf.Max(biteVerticalTolerance, targetBait.biteRadius + verticalCompensation);
        return horizontalDistance <= dynamicHorizontalRange && verticalDistance <= dynamicVerticalTolerance;
    }

    private bool IsCloseEnoughForForcedBiteStart()
    {
        if (!HasTargetBait()) { return false; }

        Vector3 toBait = targetBait.transform.position - transform.position;
        float horizontalDistance = new Vector2(toBait.x, toBait.z).magnitude;
        float forcedRange = Mathf.Max(targetBait.biteRadius * 1.5f, biteDetectionRadius * 2f);
        return horizontalDistance <= forcedRange;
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
        Vector3 nextPos = SteerPositionTowards(
            initialBitePosition,
            0.1f * biteSpeed,
            disengageTurnSpeedDegrees,
            biteSurfaceClearance
        );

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

    public void OnHooked()
    {
        currentState = FishState.Hooked;
    }

    public void OnCaught()
    {
        targetBait = null;
        currentState = FishState.Caught;
        fishRigidbody.useGravity = true;
        fishRigidbody.isKinematic = false;
    }

    public void OnReleased()
    {
        targetBait = null;
        currentState = FishState.Caught;
    }

    public void OnEnterWater()
    {
        targetBait = null;
        currentState = FishState.Idle;
        fishRigidbody.useGravity = false;
        fishRigidbody.isKinematic = true;
        PickNewWanderTarget();
    }

    public void MarkReleased() { canReactivateInWater = true; }

    public void ReactivateInWater()
    {
        if (!canReactivateInWater) { return; }
        canReactivateInWater = false;
        
        BaitRaceController baitRaceController = FindAnyObjectByType<BaitRaceController>();
        baitRaceController?.ReturnFishToActivePopulation(this);
        
        grabInteractable.enabled = false;
        OnEnterWater();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Water")) { return; }
        ReactivateInWater();
    }

    void OnCollisionEnter(Collision collision)
    {
        // if (collision.gameObject.layer != 3) return; // 3 = Ground layer
        // Debug.Log($"[FishCatch] Collision check. Current rigid body speed is: {fishRigidbody.linearVelocity.magnitude}");
        float volumeFactor = Mathf.InverseLerp(bumpMinSpeed, bumpMaxSpeed, fishRigidbody.linearVelocity.magnitude);
        OneShotAudioManager.instance.PlayClip(audioBump, transform.position, volumeFactor);
        // Consider adding a cool down to this audio with an OnCollisionExit...
    }

    public void Slice()
    {
        fishRaceManager?.TryRemoveFish(this);
        FishCatch fishCatch = GetComponent<FishCatch>();
        if (fishCatch.HasOwnerBait)
        {
            Debug.Log("hasOwnerBait!");
            fishCatch.OwnerBait.ReleaseCaughtFish();
        }
        Destroy(gameObject);
    }

    public bool CanDetect()
    {
        if (currentState != FishState.Caught && currentState != FishState.Hooked) return false;
        return true;
    }

    public bool CanCollect()
    {
        if (currentState != FishState.Caught && currentState != FishState.Hooked) return false;
        if (fishCatch.HasOwnerBait) { fishCatch.OwnerBait.ReleaseCaughtFish(); }
        // if (grabInteractable.isSelected) return false;
        return true;
    }
}
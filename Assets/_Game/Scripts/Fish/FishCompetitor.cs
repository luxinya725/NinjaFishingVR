// using UnityEditor.ShortcutManagement;
using System.Collections.Generic;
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

    [Header("Animation")]
    [SerializeField] private float animationCrossFadeSeconds = 0.12f;
    [SerializeField] private float maxAnimatorScaleMultiplier = 3f;
    [SerializeField] private RuntimeAnimatorController swimAnimatorController;
    [SerializeField] private RuntimeAnimatorController hookedAnimatorController;
    [SerializeField] private RuntimeAnimatorController caughtAnimatorController;

    private Bait targetBait;
    private FishRaceManager fishRaceManager;
    private Vector3 wanderTarget;
    private Vector3 swimDirection;
    private Rigidbody fishRigidbody;
    private XRGrabInteractable grabInteractable;
    private FishCatch fishCatch;
    private Animator[] animators;
    private RuntimeAnimatorController[] defaultAnimatorControllers;
    private AnimatedTransformScale[] defaultAnimatedTransformScales;
    private Vector3 initialBitePosition;

    private float surfaceTopOffset;
    private float attractedStateElapsed;
    private int failedBiteAttempts;
    private float biteStateElapsed;
    private float biteAttemptTimer;
    private bool canReactivateInWater;
    private FishState lastAnimatedState = (FishState)(-1);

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

    private const int BaseAnimationLayer = 0;
    private const string BaseLayerName = "Base Layer";
    private static readonly string[] SwimAnimationStates = { "Swim", "Swimming", "Alive", "Idle" };
    private static readonly string[] BiteAnimationStates = { "Bite", "Biting", "Attack", "Hooked", "Swim", "Swimming", "Alive", "Idle" };
    private static readonly string[] HookedAnimationStates = { "Hooked", "Caught", "Bite", "Biting", "Flop", "Wobble", "Swim", "Swimming", "Alive" };
    private static readonly string[] CaughtAnimationStates = { "Caught", "Flop", "Wobble", "Hooked", "Dead", "Swim", "Swimming", "Alive" };

    private struct AnimatedTransformScale
    {
        public Transform Transform;
        public Vector3 LocalScale;

        public AnimatedTransformScale(Transform transform, Vector3 localScale)
        {
            Transform = transform;
            LocalScale = localScale;
        }
    }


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
        UpdateFishAnimationState(force: true);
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

        SetState(FishState.Idle);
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
        SetState(FishState.Attracted);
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
            SetState(FishState.Biting);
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
                SetState(FishState.BiteFail);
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

    private void SetState(FishState nextState)
    {
        if (currentState == nextState)
        {
            UpdateFishAnimationState();
            return;
        }

        currentState = nextState;
        UpdateFishAnimationState(force: true);
    }

    private void UpdateFishAnimationState(bool force = false)
    {
        if (!force && lastAnimatedState == currentState)
        {
            return;
        }

        lastAnimatedState = currentState;

        if (animators == null || animators.Length == 0)
        {
            return;
        }

        string[] stateNames = GetAnimationStateNames(currentState);
        for (int i = 0; i < animators.Length; i++)
        {
            Animator animator = animators[i];
            ApplyAnimatorControllerForState(animator, i);
            TryCrossFadeToAnyState(animator, stateNames);
        }
    }

    private void CacheDefaultAnimatorControllers()
    {
        if (animators == null)
        {
            defaultAnimatorControllers = null;
            defaultAnimatedTransformScales = null;
            return;
        }

        defaultAnimatorControllers = new RuntimeAnimatorController[animators.Length];
        List<AnimatedTransformScale> transformScales = new List<AnimatedTransformScale>();
        HashSet<Transform> seenTransforms = new HashSet<Transform>();
        for (int i = 0; i < animators.Length; i++)
        {
            defaultAnimatorControllers[i] = animators[i] != null ? animators[i].runtimeAnimatorController : null;
            if (animators[i] == null)
            {
                continue;
            }

            Transform[] animatedTransforms = animators[i].GetComponentsInChildren<Transform>(includeInactive: true);
            for (int j = 0; j < animatedTransforms.Length; j++)
            {
                Transform animatedTransform = animatedTransforms[j];
                if (animatedTransform == null || animatedTransform == transform || !seenTransforms.Add(animatedTransform))
                {
                    continue;
                }

                transformScales.Add(new AnimatedTransformScale(animatedTransform, animatedTransform.localScale));
            }
        }

        defaultAnimatedTransformScales = transformScales.ToArray();
    }

    private void RestoreAnimatedModelScales()
    {
        if (defaultAnimatedTransformScales == null)
        {
            return;
        }

        for (int i = 0; i < defaultAnimatedTransformScales.Length; i++)
        {
            AnimatedTransformScale scaleSnapshot = defaultAnimatedTransformScales[i];
            if (scaleSnapshot.Transform == null)
            {
                continue;
            }

            Vector3 currentScale = scaleSnapshot.Transform.localScale;
            if (IsAnimatedScaleOutOfRange(currentScale, scaleSnapshot.LocalScale))
            {
                scaleSnapshot.Transform.localScale = scaleSnapshot.LocalScale;
            }
        }
    }

    private bool IsAnimatedScaleOutOfRange(Vector3 currentScale, Vector3 defaultScale)
    {
        float scaleLimit = Mathf.Max(1f, maxAnimatorScaleMultiplier);
        return IsScaleAxisOutOfRange(currentScale.x, defaultScale.x, scaleLimit)
            || IsScaleAxisOutOfRange(currentScale.y, defaultScale.y, scaleLimit)
            || IsScaleAxisOutOfRange(currentScale.z, defaultScale.z, scaleLimit);
    }

    private static bool IsScaleAxisOutOfRange(float currentValue, float defaultValue, float scaleLimit)
    {
        if (float.IsNaN(currentValue) || float.IsInfinity(currentValue))
        {
            return true;
        }

        float defaultMagnitude = Mathf.Abs(defaultValue);
        if (defaultMagnitude < 0.0001f)
        {
            return Mathf.Abs(currentValue) > 0.0001f * scaleLimit;
        }

        float scaleRatio = Mathf.Abs(currentValue) / defaultMagnitude;
        return scaleRatio > scaleLimit || scaleRatio < 1f / scaleLimit;
    }

    private static string[] GetAnimationStateNames(FishState state)
    {
        switch (state)
        {
            case FishState.Biting:
                return BiteAnimationStates;
            case FishState.Hooked:
                return HookedAnimationStates;
            case FishState.Caught:
                return CaughtAnimationStates;
            case FishState.Idle:
            case FishState.Attracted:
            case FishState.BiteFail:
            default:
                return SwimAnimationStates;
        }
    }

    private void TryCrossFadeToAnyState(Animator animator, string[] stateNames)
    {
        if (animator == null || !animator.isActiveAndEnabled || animator.runtimeAnimatorController == null || animator.layerCount <= BaseAnimationLayer)
        {
            return;
        }

        for (int i = 0; i < stateNames.Length; i++)
        {
            if (!TryGetStateHash(animator, stateNames[i], out int stateHash, out int shortNameHash, out int fullPathHash))
            {
                continue;
            }

            AnimatorStateInfo currentStateInfo = animator.GetCurrentAnimatorStateInfo(BaseAnimationLayer);
            if (currentStateInfo.shortNameHash == shortNameHash || currentStateInfo.fullPathHash == fullPathHash)
            {
                return;
            }

            if (animationCrossFadeSeconds > 0f && animator.isInitialized)
            {
                animator.CrossFadeInFixedTime(stateHash, animationCrossFadeSeconds, BaseAnimationLayer, 0f);
            }
            else
            {
                animator.Play(stateHash, BaseAnimationLayer, 0f);
            }

            return;
        }
    }

    private void ApplyAnimatorControllerForState(Animator animator, int animatorIndex)
    {
        if (animator == null)
        {
            return;
        }

        RuntimeAnimatorController stateController = GetAnimatorControllerForState(animatorIndex);
        if (stateController != null && animator.runtimeAnimatorController != stateController)
        {
            animator.runtimeAnimatorController = stateController;
        }
    }

    private RuntimeAnimatorController GetAnimatorControllerForState(int animatorIndex)
    {
        switch (currentState)
        {
            case FishState.Hooked:
                return hookedAnimatorController != null ? hookedAnimatorController : caughtAnimatorController;
            case FishState.Caught:
                return caughtAnimatorController != null ? caughtAnimatorController : hookedAnimatorController;
            case FishState.Idle:
            case FishState.Attracted:
            case FishState.Biting:
            case FishState.BiteFail:
            default:
                return swimAnimatorController != null ? swimAnimatorController : GetDefaultAnimatorController(animatorIndex);
        }
    }

    private RuntimeAnimatorController GetDefaultAnimatorController(int animatorIndex)
    {
        if (defaultAnimatorControllers == null || animatorIndex < 0 || animatorIndex >= defaultAnimatorControllers.Length)
        {
            return null;
        }

        return defaultAnimatorControllers[animatorIndex];
    }

    private static bool TryGetStateHash(Animator animator, string stateName, out int stateHash, out int shortNameHash, out int fullPathHash)
    {
        shortNameHash = Animator.StringToHash(stateName);
        fullPathHash = Animator.StringToHash($"{BaseLayerName}.{stateName}");

        if (animator.HasState(BaseAnimationLayer, fullPathHash))
        {
            stateHash = fullPathHash;
            return true;
        }

        if (animator.HasState(BaseAnimationLayer, shortNameHash))
        {
            stateHash = shortNameHash;
            return true;
        }

        stateHash = 0;
        return false;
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
            SetState(FishState.Biting);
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
        SetState(FishState.Idle);
        attractedStateElapsed = 0f;
        failedBiteAttempts = 0;
        biteStateElapsed = 0f;
        biteAttemptTimer = 0f;
        PickNewWanderTarget();
    }

    public void OnHooked()
    {
        SetState(FishState.Hooked);
    }

    public void OnCaught()
    {
        targetBait = null;
        SetState(FishState.Caught);
        fishRigidbody.useGravity = true;
        fishRigidbody.isKinematic = false;
    }

    public void OnReleased()
    {
        targetBait = null;
        SetState(FishState.Caught);
    }

    public void OnEnterWater()
    {
        targetBait = null;
        SetState(FishState.Idle);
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

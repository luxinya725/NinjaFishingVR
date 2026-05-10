using System;
using UnityEngine;
using System.Collections;

[DisallowMultipleComponent]
public class BaitHookMinigameController : MonoBehaviour
{
    private Bait owner;
    private BaitRaceController raceController;

    [Header("Hook Minigame")]
    [Tooltip("Visual target the player tries to keep the bobber inside (Dimitra's glowing circle model).")]
    [SerializeField] private Transform hookTargetCircle;
    [SerializeField] private HologramProjector hologramProjector;

    [Tooltip("If the assigned hook target circle is a prefab/asset, spawn a runtime instance so it can be shown in scene.")]
    [SerializeField] private bool instantiateHookCircleIfAssetReference = true;
    [Tooltip("Radius around the moving circle that counts as inside.")]
    // [SerializeField] private float hookTargetRadius = 0.4f;
    [SerializeField] private float circleStartRadiusEasy = 0.8f;
    [SerializeField] private float circleEndRadiusEasy = 0.3f;
    [SerializeField] private float circleStartRadiusHard = 0.6f;
    [SerializeField] private float circleEndRadiusHard = 0.15f;

    // [Tooltip("How far the moving circle can drift from the hook start point.")]
    // [SerializeField] private float hookTargetMaxOffset = 1.2f;
    [Tooltip("How quickly the progress fills while the bobber is inside the circle.")]
    [SerializeField] private float progressFillPerSecondEasy = 0.5f;
    [SerializeField] private float progressFillPerSecondHard = 0.25f;
    [Tooltip("How quickly the progress drains while the bobber is outside the circle.")]
    [SerializeField] private float progressDrainPerSecondEasy = 0.3f;
    [SerializeField] private float progressDrainPerSecondHard = 0.65f;
    [Tooltip("How quickly the red escape ring fills after green progress is fully depleted.")]
    [SerializeField] private float progressFailFillPerSecondEasy = 0.9f;
    [SerializeField] private float progressFailFillPerSecondHard = 1.5f;
    [Tooltip("How fast the circle moves for easy fish.")]
    [SerializeField] private float circleSpeedEasy = 0.3f;
    [Tooltip("How fast the circle moves for hard fish.")]
    [SerializeField] private float circleSpeedHard = 0.95f;
    [Tooltip("Direction change interval for easy fish.")]
    [SerializeField] private float directionChangeIntervalEasy = 1.6f;
    [Tooltip("Direction change interval for hard fish.")]
    [SerializeField] private float directionChangeIntervalHard = 0.6f;


    [Header("Hook Ring Visual")]
    // [Tooltip("Neutral color shown when progress is at zero.")]
    // [SerializeField] private Color progressNeutralColor = Color.white;
    // [Tooltip("Color shown while progressing toward a catch.")]
    // [SerializeField] private Color progressCatchColor = Color.green;
    // [Tooltip("Color shown while progressing toward an escape.")]
    // [SerializeField] private Color progressEscapeColor = Color.red;
    [SerializeField] private Gradient hookProgressGradient;
    [Tooltip("Tint the world-space hook circle model based on progress.")]
    [SerializeField] private bool tintHookCircleRenderer = true;
    [Tooltip("Also tint emission on supported hook circle materials.")]
    [SerializeField] private bool tintHookCircleEmission = true;
    [Tooltip("Emission intensity used when tintHookCircleEmission is enabled.")]
    [SerializeField] private float hookCircleEmissionIntensity = 1.5f;
    [Tooltip("If no hook ring renderer is available, draw a fallback world-space line ring so the minigame target is always visible.")]
    [SerializeField] private bool useFallbackLineRingIfMissing = true;
    [Tooltip("Keep a world-space fallback ring visible alongside the mesh ring for reliable readability.")]
    [SerializeField] private bool drawFallbackLineRingAlongsideModel = true;
    [SerializeField] private int fallbackLineSegments = 48;
    [SerializeField] private float fallbackLineWidth = 0.03f;
    [Tooltip("Auto-scale runtime-instantiated ring mesh to approximately match hookTargetRadius.")]
    [SerializeField] private bool autoScaleRuntimeHookCircle = true;
    // [Tooltip("Used to normalize swim speed into difficulty. Set close to your fastest fish speed.")]
    // [SerializeField] private float maxFishSwimSpeedForDifficulty = 8f;

    private Vector3 targetCircleDirection = Vector3.forward;
    [Tooltip("How quickly the circle turns toward a new direction, in degrees per second.")]
    [SerializeField] private float circleTurnSpeedDegrees = 180f;

    [SerializeField] private SoundDefinition audioBeginMinigame;
    [SerializeField] private SoundDefinition audioFishCaught;

    private bool hookMinigameActive = false;
    private bool fishWasCaught = false;
    // Signed progress in range [-1, 1].
    // > 0 = green catch ring, < 0 = red escape ring.
    private float hookProgress = 0f;
    private bool bobberInsideCircle = false;
    private float activeFillPerSecond = 0f;
    private float activeDrainPerSecond = 0f;
    private float activeFailFillPerSecond = 0f;
    private float activeCircleSpeed = 0f;
    private float activeDirectionChangeInterval = 0f;
    private float directionTimer = 0f;
    private Coroutine hapticRoutine;
    private Vector3 hookCenterPosition;
    private Vector3 hookCirclePosition;
    private Vector3 circleDirection = Vector3.forward;
    private bool lastBobberInsideCircle = false;
    private float lastFishDifficulty = 0f;
    private Transform activeHookTargetCircle;
    private Renderer[] hookCircleRenderers;
    private MaterialPropertyBlock hookCirclePropertyBlock;
    private bool hasLoggedMissingHookCircleRenderer = false;
    private Transform fallbackLineRingTransform;
    private LineRenderer fallbackLineRenderer;
    private bool fallbackLineRingActive = false;
    private bool activeHookCircleIsRuntimeInstance = false;
    
    private float activeCircleStartRadius;
    private float activeCircleEndRadius;

    private static readonly int colorPropertyId = Shader.PropertyToID("_Color");
    private static readonly int baseColorPropertyId = Shader.PropertyToID("_BaseColor");
    private static readonly int emissionColorPropertyId = Shader.PropertyToID("_EmissionColor");

    public bool IsActive => hookMinigameActive;
    public bool FishWasCaught => fishWasCaught;
    public float HookProgress => hookProgress;
    public bool LastBobberInsideCircle => lastBobberInsideCircle;
    public float LastFishDifficulty => lastFishDifficulty;
    public float HookTargetRadius => GetCircleRadius();
    public Vector3 HookCirclePosition => hookCirclePosition;

    private FishCompetitor fish;

    private IEnumerator HapticLoop()
    {
        while (true)
        {
            if (!bobberInsideCircle)
            {
                HapticManager.Instance.Play(HapticManager.HapticType.FishingRod_Minigame_Failing, "right"); // TODO: fix hand
            }
            yield return new WaitForSeconds(0.1f);
        }
    }

    public void Initialize(Bait baitOwner, BaitRaceController baitRaceController)
    {
        owner = baitOwner;
        raceController = baitRaceController;

        EnsureHookTargetCircleReference();
        activeHookTargetCircle = ResolveHookTargetCircle();

        if (activeHookTargetCircle != null)
        {
            activeHookTargetCircle.gameObject.SetActive(false);
        }

        SetProgressVisual(0f);
    }

    private void Update()
    {
        if (!hookMinigameActive)
        {
            return;
        }

        UpdateHookTargetCircle();
        UpdateHookProgress();
    }

    public void Begin(FishCompetitor hookedWinner)
    {
        if (hookedWinner == null) { return; }
        fish = hookedWinner;

        // Play audio to signal that minigame has started
        OneShotAudioManager.instance.PlayClip(audioBeginMinigame, transform.position);

        hapticRoutine = StartCoroutine(HapticLoop());

        EnsureHookTargetCircleReference();

        hookMinigameActive = true;
        fishWasCaught = false;
        hookProgress = 0f;
        hookCenterPosition = transform.position;
        hookCirclePosition = hookCenterPosition;
        circleDirection = RandomDirectionOnHorizontalPlane();
        targetCircleDirection = circleDirection;
        directionTimer = 0f;

        float fishDifficulty = GetFishDifficulty(hookedWinner);
        lastFishDifficulty = fishDifficulty;
        activeFillPerSecond = Mathf.Lerp(progressFillPerSecondEasy, progressFillPerSecondHard, fishDifficulty);
        activeDrainPerSecond = Mathf.Lerp(progressDrainPerSecondEasy, progressDrainPerSecondHard, fishDifficulty);
        activeFailFillPerSecond = Mathf.Lerp(progressFailFillPerSecondEasy, progressFailFillPerSecondHard, fishDifficulty);
        activeCircleSpeed = Mathf.Lerp(circleSpeedEasy, circleSpeedHard, fishDifficulty);
        activeDirectionChangeInterval = Mathf.Lerp(directionChangeIntervalEasy, directionChangeIntervalHard, fishDifficulty);
        activeCircleStartRadius = Mathf.Lerp(circleStartRadiusEasy, circleStartRadiusHard, fishDifficulty);
        activeCircleEndRadius = Mathf.Lerp(circleEndRadiusEasy, circleEndRadiusHard, fishDifficulty);

        if (raceController != null)
        {
            raceController.SetEnvironmentSuspended(true);
            // raceController.DespawnAllNonHookedFish(owner.CurrentCaughtFish);
        }

        if (activeHookTargetCircle == null)
        {
            activeHookTargetCircle = ResolveHookTargetCircle();
        }

        if (activeHookTargetCircle != null)
        {
            activeHookTargetCircle.gameObject.SetActive(true);
            activeHookTargetCircle.position = hookCirclePosition;
            CacheHookCircleRenderers();
            EnsureRuntimeHookCircleVisibleSize();

            bool hasVisibleRenderer = HasVisibleHookCircleRenderer();
            bool enableFallbackRing = drawFallbackLineRingAlongsideModel || !hasVisibleRenderer;
            ActivateFallbackLineRing(enable: enableFallbackRing);

            if (!hasVisibleRenderer)
            {
                // Debug.LogWarning("Hook target circle is assigned but has no visible Renderer at runtime. Showing fallback line ring.");
            }
        }
        else
        {
            // Debug.LogWarning("Hook minigame started without a visible ring model. Assign hookTargetCircle or place a ring renderer as a child of Bait.");
            ActivateFallbackLineRing(enable: useFallbackLineRingIfMissing);
        }

        SetProgressVisual(hookProgress);
    }

    public void Cancel()
    {
        if (!hookMinigameActive)
        {
            return;
        }

        EndHookMinigame();
    }

    private void EndHookMinigame()
    {
        hookMinigameActive = false;
        StopCoroutine(hapticRoutine);
        hapticRoutine = null;
        HapticManager.Instance.Play(HapticManager.HapticType.FishingRod_Minigame_Won, "both");

        if (activeHookTargetCircle != null)
        {
            activeHookTargetCircle.gameObject.SetActive(false);
        }

        ActivateFallbackLineRing(enable: false);

        if (raceController != null)
        {
            raceController.SetEnvironmentSuspended(false);
        }

        SetProgressVisual(0f);
    }

    private void UpdateHookTargetCircle()
    {
        if (owner == null || !owner.IsInWater)
        {
            return;
        }

        directionTimer -= Time.deltaTime;
        if (directionTimer <= 0f)
        {
            targetCircleDirection = RandomDirectionOnHorizontalPlane();
            directionTimer = activeDirectionChangeInterval;
        }

        circleDirection = Vector3.RotateTowards(
            circleDirection,
            targetCircleDirection,
            circleTurnSpeedDegrees * Mathf.Deg2Rad * Time.deltaTime,
            0f
        ).normalized;

        hookCirclePosition += activeCircleSpeed * Time.deltaTime * circleDirection;

        // Vector3 offset = hookCirclePosition - hookCenterPosition;
        // if (offset.magnitude > hookTargetMaxOffset)
        // {
        //     Vector3 edgeNormal = offset.normalized;
        //     hookCirclePosition = hookCenterPosition + edgeNormal * hookTargetMaxOffset;
        //     circleDirection = Vector3.Reflect(circleDirection, edgeNormal);
        // }

        hookCirclePosition.y = hookCenterPosition.y; // stable plane, not transform.position.y

        if (activeHookTargetCircle != null)
        {
            activeHookTargetCircle.position = hookCirclePosition;
        }

        UpdateFallbackLineRingPosition();
    }

    private void UpdateHookProgress()
    {
        float horizontalDistance = Vector2.Distance(
            new Vector2(transform.position.x, transform.position.z),
            new Vector2(hookCirclePosition.x, hookCirclePosition.z));

        bobberInsideCircle = horizontalDistance <= GetCircleRadius();
        lastBobberInsideCircle = bobberInsideCircle;
        if (bobberInsideCircle)
        {
            float recoverRate = hookProgress < 0f ? activeFailFillPerSecond : activeFillPerSecond;
            hookProgress += recoverRate * Time.deltaTime;
        }
        else
        {
            float decayRate = hookProgress > 0f ? activeDrainPerSecond : activeFailFillPerSecond;
            hookProgress -= decayRate * Time.deltaTime;
        }

        hookProgress = Mathf.Clamp(hookProgress, -1f, 1f);
        SetProgressVisual(hookProgress);

        if (hookProgress >= 1f)
        {
            fishWasCaught = true;
            OneShotAudioManager.instance.PlayClip(audioFishCaught, transform.position);
            RandomFishVariant fishVariant = fish.GetComponentInChildren<RandomFishVariant>();
            float lengthMultiplier = fishVariant != null ? fishVariant.LengthFactor : 1f;
            CollectionBook.book.UpdateEntry(fish.fishName, lengthMultiplier);

            // Last Caught Fish set:
            if (hologramProjector != null)
            {
                HologramProjector.FishType parsed_fish = (HologramProjector.FishType)Enum.Parse(typeof(HologramProjector.FishType), fish.fishName);
                hologramProjector.activeFish = parsed_fish;
            }

            // Debug.Log($"{fish.fishName} caught!!!");
            // Debug.Log($"{CollectionBook.book.GetEntry(fish.fishName)}");
            // Debug.Log("Fish caught! Hook minigame complete.");
            EndHookMinigame();
            owner.HandleHookMinigameFinished(fishCaught: true);
        }
        else if (hookProgress <= -1f)
        {
            fishWasCaught = false;
            // Debug.Log("Fish escaped! Hook minigame failed.");
            EndHookMinigame();
            owner.HandleHookMinigameFinished(fishCaught: false);
        }
    }

    private Transform ResolveHookTargetCircle()
    {
        if (hookTargetCircle == null)
        {
            return null;
        }

        GameObject sourceObject = hookTargetCircle.gameObject;
        if (sourceObject.scene.IsValid())
        {
            activeHookCircleIsRuntimeInstance = false;
            return hookTargetCircle;
        }

        if (!instantiateHookCircleIfAssetReference)
        {
            activeHookCircleIsRuntimeInstance = false;
            // Debug.LogWarning("hookTargetCircle is an asset reference, but instantiateHookCircleIfAssetReference is disabled.");
            return null;
        }

        GameObject runtimeCircle = Instantiate(sourceObject, transform.position, sourceObject.transform.rotation);
        runtimeCircle.name = sourceObject.name + " (Runtime)";
        activeHookCircleIsRuntimeInstance = true;
        return runtimeCircle.transform;
    }

    private void EnsureHookTargetCircleReference()
    {
        activeHookTargetCircle = null;
        return;
    }

    private Transform FindBestChildRingTransform()
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        if (renderers == null || renderers.Length == 0)
        {
            return null;
        }

        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer renderer = renderers[i];
            if (renderer == null)
            {
                continue;
            }

            // Skip already-instantiated runtime circle to avoid reusing stale objects.
            if (renderer.transform.name.Contains("(Runtime)"))
            {
                continue;
            }

            return renderer.transform;
        }

        return renderers[0] != null ? renderers[0].transform : null;
    }

    private void OnDestroy()
    {
        if (activeHookTargetCircle != null && hookTargetCircle != null && activeHookTargetCircle != hookTargetCircle)
        {
            Destroy(activeHookTargetCircle.gameObject);
        }

        if (fallbackLineRenderer != null && fallbackLineRenderer.sharedMaterial != null)
        {
            Destroy(fallbackLineRenderer.sharedMaterial);
        }

        if (fallbackLineRingTransform != null)
        {
            Destroy(fallbackLineRingTransform.gameObject);
        }
    }

    private float GetFishDifficulty(FishCompetitor fish)
    {
        return fish.MinigameDifficulty / Inventory.storage.fishingRod.minigameEnhancer;
        // float speedT = Mathf.InverseLerp(0f, Mathf.Max(0.01f, maxFishSwimSpeedForDifficulty), fish.SwimSpeed);
        // float biteT = 1f - Mathf.Clamp01(fish.BiteProbability);
        // return Mathf.Clamp01((speedT + biteT) * 0.5f);
    }

    private Vector3 RandomDirectionOnHorizontalPlane()
    {
        Vector2 random = UnityEngine.Random.insideUnitCircle;
        if (random.sqrMagnitude < 0.0001f)
        {
            random = Vector2.right;
        }

        return new Vector3(random.x, 0f, random.y).normalized;
    }

    public float GetCircleRadius()
    {
        return Mathf.Lerp(activeCircleStartRadius, activeCircleEndRadius, hookProgress);
    }

    private void SetProgressVisual(float signedProgress)
    {
        float magnitude = Mathf.Clamp01(Mathf.Abs(signedProgress));
        Color progressColor = EvaluateProgressColor(signedProgress);
        SetHookCircleRendererTint(progressColor, magnitude);
        SetFallbackLineRingColor(progressColor);
    }

    private void ActivateFallbackLineRing(bool enable)
    {
        if (!useFallbackLineRingIfMissing)
        {
            enable = false;
        }

        if (!enable)
        {
            fallbackLineRingActive = false;
            if (fallbackLineRingTransform != null)
            {
                fallbackLineRingTransform.gameObject.SetActive(false);
            }

            return;
        }

        EnsureFallbackLineRingExists();
        fallbackLineRingActive = fallbackLineRenderer != null;

        if (fallbackLineRingTransform != null)
        {
            fallbackLineRingTransform.gameObject.SetActive(fallbackLineRingActive);
        }

        UpdateFallbackLineRingGeometry();
        UpdateFallbackLineRingPosition();
    }

    private void EnsureFallbackLineRingExists()
    {
        if (fallbackLineRenderer != null) { return; }

        GameObject ringObject = new GameObject("HookTargetRing (Fallback)");
        ringObject.layer = gameObject.layer;
        ringObject.transform.SetParent(null, worldPositionStays: false);
        fallbackLineRingTransform = ringObject.transform;
        fallbackLineRingTransform.position = Vector3.zero;
        fallbackLineRingTransform.rotation = Quaternion.identity;
        fallbackLineRingTransform.localScale = Vector3.one;

        fallbackLineRenderer = ringObject.AddComponent<LineRenderer>();
        fallbackLineRenderer.useWorldSpace = true;
        fallbackLineRenderer.loop = true;
        fallbackLineRenderer.alignment = LineAlignment.View;
        fallbackLineRenderer.textureMode = LineTextureMode.Stretch;
        fallbackLineRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        fallbackLineRenderer.receiveShadows = false;
        fallbackLineRenderer.widthMultiplier = Mathf.Max(0.005f, fallbackLineWidth);
        fallbackLineRenderer.positionCount = Mathf.Max(12, fallbackLineSegments);

        Material fallbackMaterial = new Material(Shader.Find("Sprites/Default"));
        fallbackMaterial.name = "HookTargetRingFallbackMaterial";
        fallbackLineRenderer.sharedMaterial = fallbackMaterial;

        UpdateFallbackLineRingGeometry();
        SetFallbackLineRingColor(Color.white);
        ringObject.SetActive(false);
    }

    private void UpdateFallbackLineRingPosition()
    {
        if (!fallbackLineRingActive || fallbackLineRingTransform == null)
        {
            return;
        }

        if (fallbackLineRenderer != null && fallbackLineRenderer.useWorldSpace)
        {
            UpdateFallbackLineRingGeometry();
            return;
        }

        fallbackLineRingTransform.position = hookCirclePosition;
    }

    private void UpdateFallbackLineRingGeometry()
    {
        if (fallbackLineRenderer == null)
        {
            return;
        }

        int segments = Mathf.Max(12, fallbackLineSegments);
        fallbackLineRenderer.positionCount = segments;
        fallbackLineRenderer.widthMultiplier = Mathf.Max(0.005f, fallbackLineWidth);

        float radius = Mathf.Max(0.05f, GetCircleRadius());
        bool useWorldSpace = fallbackLineRenderer.useWorldSpace;
        Vector3 center = useWorldSpace
            ? hookCirclePosition + Vector3.up * 0.01f
            : new Vector3(0f, 0.01f, 0f);

        for (int i = 0; i < segments; i++)
        {
            float t = (float)i / segments;
            float angle = t * Mathf.PI * 2f;
            float x = Mathf.Cos(angle) * radius;
            float z = Mathf.Sin(angle) * radius;
            fallbackLineRenderer.SetPosition(i, center + new Vector3(x, 0f, z));
        }
    }

    private void SetFallbackLineRingColor(Color color)
    {
        if (fallbackLineRenderer == null) { return; }
        fallbackLineRenderer.startColor = color;
        fallbackLineRenderer.endColor = color;
    }

    private Color EvaluateProgressColor(float signedProgress)
    {
        float t = Mathf.InverseLerp(-1f, 1f, signedProgress);
        Color sampled = hookProgressGradient.Evaluate(t);
        Color.RGBToHSV(sampled, out float h, out _, out _);
        return Color.HSVToRGB(h, 1f, 1f);
    }

    private void CacheHookCircleRenderers()
    {
        if (activeHookTargetCircle == null)
        {
            hookCircleRenderers = null;
            return;
        }

        hookCircleRenderers = activeHookTargetCircle.GetComponentsInChildren<Renderer>(true);

        if (hookCirclePropertyBlock == null)
        {
            hookCirclePropertyBlock = new MaterialPropertyBlock();
        }
    }

    private bool HasVisibleHookCircleRenderer()
    {
        if (activeHookTargetCircle == null)
        {
            return false;
        }

        if (hookCircleRenderers == null || hookCircleRenderers.Length == 0)
        {
            CacheHookCircleRenderers();
        }

        if (hookCircleRenderers == null)
        {
            return false;
        }

        for (int i = 0; i < hookCircleRenderers.Length; i++)
        {
            Renderer renderer = hookCircleRenderers[i];
            if (renderer == null)
            {
                continue;
            }

            if (renderer.enabled && renderer.gameObject.activeInHierarchy)
            {
                return true;
            }
        }

        return false;
    }

    private void EnsureRuntimeHookCircleVisibleSize()
    {
        if (!autoScaleRuntimeHookCircle || !activeHookCircleIsRuntimeInstance || activeHookTargetCircle == null)
        {
            return;
        }

        if (hookCircleRenderers == null || hookCircleRenderers.Length == 0)
        {
            CacheHookCircleRenderers();
        }

        if (hookCircleRenderers == null || hookCircleRenderers.Length == 0)
        {
            return;
        }

        bool hasBounds = false;
        Bounds combined = new Bounds(activeHookTargetCircle.position, Vector3.zero);
        for (int i = 0; i < hookCircleRenderers.Length; i++)
        {
            Renderer renderer = hookCircleRenderers[i];
            if (renderer == null)
            {
                continue;
            }

            if (!hasBounds)
            {
                combined = renderer.bounds;
                hasBounds = true;
            }
            else
            {
                combined.Encapsulate(renderer.bounds);
            }
        }

        if (!hasBounds)
        {
            return;
        }

        float currentRadius = Mathf.Max(combined.extents.x, combined.extents.z);
        if (currentRadius <= 0.0001f)
        {
            return;
        }

        float desiredRadius = Mathf.Max(0.05f, GetCircleRadius());
        float scaleFactor = desiredRadius / currentRadius;

        if (Mathf.Abs(scaleFactor - 1f) <= 0.01f)
        {
            return;
        }

        activeHookTargetCircle.localScale *= scaleFactor;
    }

    private void SetHookCircleRendererTint(Color tintColor, float magnitude)
    {
        if (!tintHookCircleRenderer || activeHookTargetCircle == null)
        {
            return;
        }

        if (hookCircleRenderers == null || hookCircleRenderers.Length == 0)
        {
            CacheHookCircleRenderers();
        }

        if (hookCircleRenderers == null || hookCircleRenderers.Length == 0)
        {
            if (!hasLoggedMissingHookCircleRenderer)
            {
                Debug.LogWarning("Hook target circle has no Renderer components to tint. Assign a renderable ring model.");
                hasLoggedMissingHookCircleRenderer = true;
            }

            return;
        }

        Color emissionColor = tintColor * Mathf.Lerp(0f, hookCircleEmissionIntensity, magnitude);

        for (int i = 0; i < hookCircleRenderers.Length; i++)
        {
            Renderer renderer = hookCircleRenderers[i];
            if (renderer == null)
            {
                continue;
            }

            Material[] sharedMaterials = renderer.sharedMaterials;
            if (sharedMaterials == null || sharedMaterials.Length == 0)
            {
                continue;
            }

            bool hasColor = false;
            bool hasBaseColor = false;
            bool hasEmission = false;

            for (int m = 0; m < sharedMaterials.Length; m++)
            {
                Material material = sharedMaterials[m];
                if (material == null)
                {
                    continue;
                }

                if (material.HasProperty(colorPropertyId))
                {
                    hasColor = true;
                }

                if (material.HasProperty(baseColorPropertyId))
                {
                    hasBaseColor = true;
                }

                if (tintHookCircleEmission && material.HasProperty(emissionColorPropertyId))
                {
                    hasEmission = true;
                }
            }

            hookCirclePropertyBlock.Clear();
            bool hasAnyProperty = false;

            if (hasColor)
            {
                hookCirclePropertyBlock.SetColor(colorPropertyId, tintColor);
                hasAnyProperty = true;
            }

            if (hasBaseColor)
            {
                hookCirclePropertyBlock.SetColor(baseColorPropertyId, tintColor);
                hasAnyProperty = true;
            }

            if (hasEmission)
            {
                hookCirclePropertyBlock.SetColor(emissionColorPropertyId, emissionColor);
                hasAnyProperty = true;
            }

            if (hasAnyProperty)
            {
                renderer.SetPropertyBlock(hookCirclePropertyBlock);
            }
        }
    }
}

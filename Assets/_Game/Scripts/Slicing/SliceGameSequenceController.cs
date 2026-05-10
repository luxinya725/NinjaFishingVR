using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using Unity.XR.CoreUtils;
using UnityEditor.Experimental.GraphView;

// This is a horrible script that my good friend cooked up
// I'm a terrible person for allowing this messy script

public class SwordSequenceController : MonoBehaviour
{
    [Header("Rig")]
    [SerializeField] private XROrigin xrOrigin;
    [SerializeField] private Transform teleportDestination;
    [SerializeField] private Transform coolerTransform;

    [Header("Visuals")]
    [SerializeField] private ScreenFadeOverlay fadeOverlay;
    [SerializeField] private SceneDarkener sceneDarkener;

    [Header("Player control")]
    [SerializeField] private Behaviour[] disableAtStart;
    [SerializeField] private Behaviour[] enableAtMaxDarkness;
    [SerializeField] private Behaviour[] moveAndTurnLocomotion; // keep disabled until the very end

    [Header("Tuning")]
    [SerializeField] private float blinkDuration = 0.15f;
    [SerializeField] private float darkenDuration = 3f;
    [SerializeField] private float restoreDuration = 2f;
    [SerializeField] private float slowestTimeScale = 0.2f;

    [Header("ThrowDetection")]
    [SerializeField] private HandChecker swordGrabTracker;
    public Transform LeftHand;
    public Transform RightHand;
    public FishThrowDetector fishThrowDetector;

    [Header("Spawnpoint")]
    [SerializeField] private FishSpawnerAir fishSpawnPoint;
    [SerializeField] private FishSpawner fishSpawnPoint2;
    [SerializeField] private FishSpawnerAll fishSpawnPoint3;
    public bool ThrowDetected = false;

    // other random stuff
    public bool test = false;

    private float originalFixedDeltaTime;
    private bool running;

    private void Awake()
    {
        originalFixedDeltaTime = Time.fixedDeltaTime;
        if (fadeOverlay != null)
            fadeOverlay.SetAlpha(0f);

    }
    private void Update()
    {
        if (test)
        {
            test = false;
            StartSequenceFromTrigger();
        }
    }

    // Call this from your existing trigger registration.
    public void StartSequenceFromTrigger()
    {
        if (running)
            return;

        StartCoroutine(RunSequence());
    }

    private IEnumerator RunSequence()
    {
        running = true;

        // Step 2: bail out immediately if there are no fish.
        var availableFishPrefabList = Inventory.storage != null
            ? Inventory.storage.GetAvailableRawFish()
            : null;

        if (availableFishPrefabList == null || availableFishPrefabList.Count == 0)
        {
            running = false;
            yield break;
        }

        SetBehaviours(disableAtStart, false);
        SetBehaviours(moveAndTurnLocomotion, false);

        // Blink to black.
        if (fadeOverlay != null)
            yield return fadeOverlay.Fade(0f, 1f, blinkDuration);

        // Teleport to the new location.
        if (xrOrigin != null && teleportDestination != null)
        {
            xrOrigin.MoveCameraToWorldLocation(teleportDestination.position);
            ForceLookAt(coolerTransform);
        }

        SetBehaviours(moveAndTurnLocomotion, false);

        // Decide which hand is free.
        Transform freeHand;
        string katanaHand = swordGrabTracker.GetHandName();

        if (katanaHand == "left")
        {
            freeHand = RightHand;
        }
        else if (katanaHand == "right")
        {
            freeHand = LeftHand;
        }
        else
        {
            Debug.LogError("Couldn't find free hand, skipping throw scene.");
            freeHand = null;
        }

        if (freeHand == null)
        {
            running = false;
            yield break;
        }

        // Step 1: instantiate held objects while the screen is still black.
        yield return StartCoroutine(SpawnHoldThenThrow(freeHand));

        // Fade back in.
        if (fadeOverlay != null)
            yield return fadeOverlay.Fade(1f, 0f, blinkDuration);

        // Only now start tracking the throw.
        fishThrowDetector.StartTracking(freeHand);
        yield return new WaitUntil(() => fishThrowDetector.ThrowDetected);
        Debug.Log("Throw detected!");
        fishThrowDetector.ResetDetection();

        // Release the held objects once the throw is detected.
        ReleaseHeldObjects();
        yield return new WaitForSeconds(1f);
        // Step 3: start the air-spawn point and wait until all fish are spawned and destroyed.
        // fishSpawnPoint2.StartSpawning();
        // yield return new WaitUntil(() => false);
        // if (fishSpawnPoint != null)
        // {
        //     if (!fishSpawnPoint.StartSpawning())
        //     {
        //         running = false;
        //         yield break;
        //     }

        //     yield return new WaitUntil(() => fishSpawnPoint.hasReachedHeight);
        //     // fishSpawnPoint.StopSpawning();
        // }
        if (fishSpawnPoint3 != null)
        {
            fishSpawnPoint3.StartSpawning();

            yield return new WaitUntil(() => fishSpawnPoint3.isSlowingDown);
            // fishSpawnPoint.StopSpawning();
        }

        // Darken the world and slow time together.
        float elapsed = 0f;
        while (elapsed < darkenDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / darkenDuration);

            if (sceneDarkener != null)
                sceneDarkener.SetDarkness(t);

            ApplyTimeScale(Mathf.Lerp(1f, slowestTimeScale, t));
            yield return null;
        }

        if (sceneDarkener != null)
            sceneDarkener.SetDarkness(1f);

        ApplyTimeScale(slowestTimeScale);

        // Player control comes back, but movement/turn remain locked.
        SetBehaviours(enableAtMaxDarkness, true);
        SetBehaviours(moveAndTurnLocomotion, false);

        yield return new WaitUntil(() => false);

        // Restore back to normal.
        elapsed = 0f;
        while (elapsed < restoreDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / restoreDuration);

            if (sceneDarkener != null)
                sceneDarkener.SetDarkness(1f - t);

            ApplyTimeScale(Mathf.Lerp(slowestTimeScale, 1f, t));
            yield return null;
        }

        if (sceneDarkener != null)
            sceneDarkener.SetDarkness(0f);

        ApplyTimeScale(1f);

        SetBehaviours(enableAtMaxDarkness, true);
        SetBehaviours(moveAndTurnLocomotion, true);

        running = false;
    }
    private void ReleaseHeldObjects()
    {
        for (int i = 0; i < heldObjects.Count; i++)
        {
            if (heldObjects[i] != null)
                heldObjects[i].Release();
        }

        heldObjects.Clear();
    }

    // Manages throwing the fish to the air
    private readonly List<HeldThenThrow> heldObjects = new List<HeldThenThrow>();

    private IEnumerator SpawnHoldThenThrow(Transform hand)
    {
        heldObjects.Clear();

        var availableFishPrefabList = Inventory.storage != null
            ? Inventory.storage.GetAvailableRawFish()
            : null;

        if (availableFishPrefabList == null || availableFishPrefabList.Count == 0)
            yield break;

        int count = availableFishPrefabList.Count;

        for (int i = 0; i < count; i++)
        {
            FishCompetitor fish = Instantiate(availableFishPrefabList[i]);
            GameObject obj = fish.gameObject;

            var held = obj.AddComponent<HeldThenThrow>();
            held.Init(hand);

            heldObjects.Add(held);
        }

        yield break;
    }

    // Force the player to look somwheter after blink
    public void ForceLookAt(Transform target)
    {
        Vector3 cameraPos = xrOrigin.Camera.transform.position;

        Vector3 toTarget = target.position - cameraPos;
        toTarget.y = 0;

        Vector3 forward = xrOrigin.Camera.transform.forward;
        forward.y = 0;

        float angle = Vector3.SignedAngle(forward, toTarget, Vector3.up);

        xrOrigin.RotateAroundCameraPosition(Vector3.up, angle);
    }

    private void ApplyTimeScale(float scale)
    {
        Time.timeScale = scale;
        Time.fixedDeltaTime = originalFixedDeltaTime * scale;
    }

    private static void SetBehaviours(Behaviour[] behaviours, bool enabled)
    {
        if (behaviours == null)
            return;

        foreach (var behaviour in behaviours)
        {
            if (behaviour != null)
                behaviour.enabled = enabled;
        }
    }
}


// --------------- Warning! Below is a mess I'm too lazy to clean up, proceed at your own caution ------------
public class ThrownPrefab : MonoBehaviour
{
    [SerializeField] private float upwardSpeed = 8f;
    [SerializeField] private float horizontalSpread = 0.1f;
    [SerializeField] private float maxRiseDistance = 25f;

    private Vector3 velocity;
    private float startY;
    private bool initialized;

    public void Init()
    {
        startY = transform.position.y;

        Vector3 dir = Vector3.up + new Vector3(
            Random.Range(-horizontalSpread, horizontalSpread),
            0f,
            Random.Range(-horizontalSpread, horizontalSpread));

        velocity = dir.normalized * upwardSpeed;

        DisableAllColliders();
        DisableAllBehaviours();
        DisableRigidbodies();

        initialized = true;
    }

    private void Update()
    {
        if (!initialized)
            return;

        transform.position += velocity * Time.unscaledDeltaTime;

        if (transform.position.y >= startY + maxRiseDistance)
            Destroy(gameObject);
    }

    private void DisableAllColliders()
    {
        foreach (var col in GetComponentsInChildren<Collider>(true))
            col.enabled = false;
    }

    private void DisableAllBehaviours()
    {
        foreach (var behaviour in GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (behaviour != this)
                behaviour.enabled = false;
        }
    }

    private void DisableRigidbodies()
    {
        foreach (var rb in GetComponentsInChildren<Rigidbody>(true))
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.useGravity = false;
            rb.isKinematic = true;
        }
    }
}


// Messsyyyy could also just have created the fish as children but I'm in a rush sooooo
public class HeldThenThrow : MonoBehaviour
{
    private Transform hand;
    private bool isHeld = true;
    private Vector3 localOffset;

    private ThrownPrefab thrownPrefab;

    public void Init(Transform handTransform)
    {
        hand = handTransform;

        // random offset so they don't overlap perfectly
        localOffset = Random.insideUnitSphere * 0.15f;

        // prepare thrown behaviour but don't activate yet
        thrownPrefab = gameObject.AddComponent<ThrownPrefab>();
        thrownPrefab.enabled = false;

        DisableAllColliders();
        DisableAllBehavioursExceptSelf();
        DisableRigidbodies();
    }

    private void Update()
    {
        if (!isHeld || hand == null)
            return;

        // follow hand
        transform.position = hand.position + hand.TransformDirection(localOffset);
        transform.rotation = hand.rotation;
    }

    public void Release()
    {
        isHeld = false;

        transform.parent = null;

        thrownPrefab.enabled = true;
        thrownPrefab.Init();
    }

    private void DisableAllColliders()
    {
        foreach (var col in GetComponentsInChildren<Collider>())
            col.enabled = false;
    }

    private void DisableAllBehavioursExceptSelf()
    {
        foreach (var b in GetComponentsInChildren<MonoBehaviour>())
        {
            if (b != this && !(b is ThrownPrefab))
                b.enabled = false;
        }
    }

    private void DisableRigidbodies()
    {
        foreach (var rb in GetComponentsInChildren<Rigidbody>())
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }
    }
}
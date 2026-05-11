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
    [SerializeField] private CoolerAnimation cooler;
    private Transform coolerTransform;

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

    [Header("Spawnpoint")]
    [SerializeField] private FishSpawnerAir fishSpawnPoint;
    [SerializeField] private FishSpawner fishSpawnPoint2;
    [SerializeField] private FishSpawnerAll fishSpawnPoint3;

    [Header("Summarizer")]
    [SerializeField] private SliceSummaryUI summaryUI;

    [Header("Audio")]
    [SerializeField] private SoundDefinition audioThrow;
    [SerializeField] private SoundDefinition audioSplat;
    [SerializeField] private SoundDefinition audioBeginSlicing;
    [SerializeField] private SoundDefinition audioBuildUp;
    [SerializeField] private SoundDefinition audioBreath;


    public bool ThrowDetected = false;

    // other random stuff
    public bool test = false;

    private float originalFixedDeltaTime;
    private bool running;

    private void Awake()
    {
        coolerTransform = cooler.transform;
        originalFixedDeltaTime = Time.fixedDeltaTime;
        if (fadeOverlay != null)
            fadeOverlay.SetAlpha(0f);

        // Override the durations so audio will match
        fishSpawnPoint3.stopDuration = audioBreath.clip.length;
        darkenDuration = audioBreath.clip.length;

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

        // Fade back in.
        if (fadeOverlay != null)
            yield return fadeOverlay.Fade(1f, 0f, blinkDuration);


        // Spit out the fish
        int count = availableFishPrefabList.Count;
        cooler.Hide();
        for (int i = 0; i < count; i++)
        {
            FishCompetitor fish = Instantiate(availableFishPrefabList[i], coolerTransform.position, Quaternion.identity);
            GameObject obj = fish.gameObject;

            var thrown = obj.AddComponent<ThrownPrefab>();
            thrown.Init();
            OneShotAudioManager.instance.PlayClip(audioThrow, coolerTransform.position);
        }
        // a little cursed, but oh well :)
        while (FindObjectsByType<ThrownPrefab>(FindObjectsSortMode.None).Length > 0)
        {
            yield return null;
        }
        cooler.Show();
        // Let the fish fall
        if (fishSpawnPoint3 != null)
        {
            fishSpawnPoint3.StartSpawning();
            SliceCounter.counter.StartCount();
            yield return new WaitUntil(() => fishSpawnPoint3.isSlowingDown);
        }
        OneShotAudioManager.instance.PlayClip(audioBreath, coolerTransform.position);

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

        OneShotAudioManager.instance.PlayClip(audioBuildUp, coolerTransform.position);
        yield return new WaitForSecondsRealtime(audioBuildUp.clip.length);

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
        OneShotAudioManager.instance.PlayClip(audioSplat, coolerTransform.position);

        // SetHullRigidbodiesKinematic(false);
        TurnOnGravityOnChildren(fishSpawnPoint3.gameObject);
        SetBehaviours(enableAtMaxDarkness, true);
        SetBehaviours(moveAndTurnLocomotion, true);

        running = false;
        SliceCounter.counter.StopCount();

        summaryUI.gameObject.SetActive(true);
        summaryUI.Refresh();
        yield return new WaitForSeconds(10f);
        summaryUI.gameObject.SetActive(false);
    }
    public static void TurnOnGravityOnChildren(GameObject root)
    {
        if (root == null)
            return;

        Rigidbody[] rigidbodies = root.GetComponentsInChildren<Rigidbody>(true);

        foreach (Rigidbody rb in rigidbodies)
        {
            if (rb.gameObject == root)
                continue;

            rb.useGravity = true;
        }
    }
    // public static void SetHullRigidbodiesKinematic(bool isKinematic)
    // {
    //     Rigidbody[] rigidbodies = Object.FindObjectsByType<Rigidbody>(
    //         FindObjectsInactive.Include,
    //         FindObjectsSortMode.None
    //     );

    //     foreach (Rigidbody rb in rigidbodies)
    //     {
    //         if (rb.gameObject.name.Contains("_Hull"))
    //         {
    //             rb.isKinematic = isKinematic;
    //         }
    //     }
    // }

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
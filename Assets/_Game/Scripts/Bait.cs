using UnityEngine;
using System.Collections.Generic;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif


[RequireComponent(typeof(Rigidbody))]
public class Bait : MonoBehaviour
{
    [Header("Attraction Settings")]
    public float attractionRadius = 8f;
    public float biteRadius = 2f;
    public int maxFishToAttract = 3;

    // TODO: Dummy exposed property that can be used to start the
    //  hook sequence.
    public bool hooked = false;

    [Header("Hook Minigame")]
    [Tooltip("Visual target the player tries to keep the bobber inside (Dimitra's glowing circle model).")]
    public Transform hookTargetCircle;
    [Tooltip("Radius around the moving circle that counts as inside.")]
    public float hookTargetRadius = 0.4f;
    [Tooltip("How far the moving circle can drift from the hook start point.")]
    public float hookTargetMaxOffset = 1.2f;
    [Tooltip("How quickly the progress fills while the bobber is inside the circle.")]
    public float progressFillPerSecondEasy = 0.5f;
    public float progressFillPerSecondHard = 0.25f;
    [Tooltip("How quickly the progress drains while the bobber is outside the circle.")]
    public float progressDrainPerSecondEasy = 0.3f;
    public float progressDrainPerSecondHard = 0.65f;
    [Tooltip("How fast the circle moves for easy fish.")]
    public float circleSpeedEasy = 0.5f;
    [Tooltip("How fast the circle moves for hard fish.")]
    public float circleSpeedHard = 1.75f;
    [Tooltip("Direction change interval for easy fish.")]
    public float directionChangeIntervalEasy = 1.2f;
    [Tooltip("Direction change interval for hard fish.")]
    public float directionChangeIntervalHard = 0.35f;
    [Range(0f, 1f)]
    [Tooltip("Minigame progress starts here so fish can both be caught and escape.")]
    public float startingMinigameProgress = 0.5f;
    [Tooltip("Optional slider to reflect current minigame progress.")]
    public Slider hookProgressSlider;
    [Tooltip("Optional fill image to reflect current minigame progress.")]
    public Image hookProgressImage;
    [Tooltip("Used to normalize swim speed into difficulty. Set close to your fastest fish speed.")]
    public float maxFishSwimSpeedForDifficulty = 8f;

    private FishRaceManager raceManager;
    private bool raceOver = false;
    private bool isInWater = false;
    private List<FishCompetitor> activeCompetitors = new List<FishCompetitor>();
    private FishCompetitor caughtFish; // Tracks the fish currently on the hook

    private bool hookMinigameActive = false;
    private bool fishWasCaught = false;
    private float hookProgress = 0f;
    private float activeFillPerSecond = 0f;
    private float activeDrainPerSecond = 0f;
    private float activeCircleSpeed = 0f;
    private float activeDirectionChangeInterval = 0f;
    private float directionTimer = 0f;
    private Vector3 hookCenterPosition;
    private Vector3 hookCirclePosition;
    private Vector3 circleDirection = Vector3.forward;

    void Start()
    {
        // Modern, faster Unity method for finding the manager
        raceManager = FindAnyObjectByType<FishRaceManager>();

        if (hookTargetCircle != null)
        {
            hookTargetCircle.gameObject.SetActive(false);
        }

        SetProgressVisual(0f);
    }

    void Update()
    {
        if (!hookMinigameActive)
        {
            return;
        }

        UpdateHookTargetCircle();
        UpdateHookProgress();
    }

    private void OnCollisionEnter(Collision other)
    {
        // Triggers only when hitting the water for the first time
        if (!isInWater && other.gameObject.CompareTag("water"))
        {
            isInWater = true;
            
            Rigidbody rb = GetComponent<Rigidbody>();
            rb.linearDamping = 5f; // Slow the bobber down so it floats

            Debug.Log("Splash! Attracting fish...");
            AttractNearbyFish();
        }
    }

    private void OnCollisionExit(Collision other)
    {
        // Triggers when the bait gets pulled out of the water
        if (other.gameObject.CompareTag("water"))
        {
            isInWater = false;
            raceOver = false;

            if (hookMinigameActive)
            {
                EndHookMinigame(keepCaughtFish: false);
            }
            
            // Reset the physics so it throws normally next time
            Rigidbody rb = GetComponent<Rigidbody>();
            rb.linearDamping = 0f; 

            Debug.Log("Bait left the water! Resetting...");

            // 1. If fish were racing but hadn't won yet, tell them to stop and go back to wandering
            foreach (FishCompetitor fish in activeCompetitors)
            {
                if (fish != null)
                {
                    fish.OnLoseRace();
                }
            }
            activeCompetitors.Clear();

            // 2. If we actually caught a fish, clear it from the hook
            if (caughtFish != null)
            {
                // Here is where you would normally add it to your inventory or score!
                // For now, we just destroy the 3D model to clear the hook.
                Destroy(caughtFish.gameObject);
                caughtFish = null;
                hooked = false;
            }
        }
    }

    public void AttractNearbyFish()
    {
        raceOver = false;
        activeCompetitors.Clear();

        if (raceManager == null) return;

        foreach (FishCompetitor fish in raceManager.allActiveFish)
        {
            if (fish.currentState == FishCompetitor.FishState.Idle) 
            {
                float distanceToBait = Vector3.Distance(transform.position, fish.transform.position);

                if (distanceToBait <= attractionRadius)
                {
                    activeCompetitors.Add(fish);
                    fish.StartRace(this);

                    if (activeCompetitors.Count >= maxFishToAttract) break; 
                }
            }
        }
    }

    public void DeclareWinner(FishCompetitor winner)
    {
        if (raceOver) return;
        raceOver = true;

        hooked = true;
        Debug.Log($"Hooked! {winner.myData.fishName} won!");

        // Tell the losers to go back to wandering
        foreach (FishCompetitor fish in activeCompetitors)
        {
            if (fish != winner && fish != null) 
            {
                fish.OnLoseRace();
            }
        }
        
        activeCompetitors.Clear();
        
        // Remove the winner from the lake's active population
        raceManager.allActiveFish.Remove(winner);

        // Officially catch the fish and snap it to the hook
        winner.OnCaught(); 
        winner.transform.SetParent(this.transform); 
        winner.transform.localPosition = Vector3.zero; 
        
        // Remember who we caught so we can destroy/collect it when exiting the water
        caughtFish = winner; 

        BeginHookMinigame(winner);
    }

    private void BeginHookMinigame(FishCompetitor hookedWinner)
    {
        if (hookedWinner == null)
        {
            return;
        }

        hookMinigameActive = true;
        fishWasCaught = false;
        hookProgress = Mathf.Clamp01(startingMinigameProgress);
        hookCenterPosition = transform.position;
        hookCirclePosition = hookCenterPosition;
        circleDirection = RandomDirectionOnHorizontalPlane();
        directionTimer = 0f;

        float fishDifficulty = GetFishDifficulty(hookedWinner.myData);
        activeFillPerSecond = Mathf.Lerp(progressFillPerSecondEasy, progressFillPerSecondHard, fishDifficulty);
        activeDrainPerSecond = Mathf.Lerp(progressDrainPerSecondEasy, progressDrainPerSecondHard, fishDifficulty);
        activeCircleSpeed = Mathf.Lerp(circleSpeedEasy, circleSpeedHard, fishDifficulty);
        activeDirectionChangeInterval = Mathf.Lerp(directionChangeIntervalEasy, directionChangeIntervalHard, fishDifficulty);

        if (raceManager != null)
        {
            raceManager.SetEnvironmentSuspended(true);
            DespawnAllNonHookedFish();
        }

        if (hookTargetCircle != null)
        {
            hookTargetCircle.gameObject.SetActive(true);
            hookTargetCircle.position = hookCirclePosition;
        }

        SetProgressVisual(hookProgress);
    }

    private void EndHookMinigame(bool keepCaughtFish)
    {
        hookMinigameActive = false;

        if (hookTargetCircle != null)
        {
            hookTargetCircle.gameObject.SetActive(false);
        }

        if (raceManager != null)
        {
            raceManager.SetEnvironmentSuspended(false);
        }

        if (!keepCaughtFish && caughtFish != null)
        {
            Destroy(caughtFish.gameObject);
            caughtFish = null;
            hooked = false;
        }

        SetProgressVisual(0f);
    }

    private void UpdateHookTargetCircle()
    {
        if (!isInWater)
        {
            return;
        }

        directionTimer -= Time.deltaTime;
        if (directionTimer <= 0f)
        {
            circleDirection = RandomDirectionOnHorizontalPlane();
            directionTimer = activeDirectionChangeInterval;
        }

        hookCirclePosition += circleDirection * activeCircleSpeed * Time.deltaTime;

        Vector3 offset = hookCirclePosition - hookCenterPosition;
        if (offset.magnitude > hookTargetMaxOffset)
        {
            Vector3 edgeNormal = offset.normalized;
            hookCirclePosition = hookCenterPosition + edgeNormal * hookTargetMaxOffset;
            circleDirection = Vector3.Reflect(circleDirection, edgeNormal);
        }

        hookCirclePosition.y = transform.position.y;

        if (hookTargetCircle != null)
        {
            hookTargetCircle.position = hookCirclePosition;
        }
    }

    private void UpdateHookProgress()
    {
        float horizontalDistance = Vector2.Distance(
            new Vector2(transform.position.x, transform.position.z),
            new Vector2(hookCirclePosition.x, hookCirclePosition.z));

        bool bobberInsideCircle = horizontalDistance <= hookTargetRadius;
        float delta = (bobberInsideCircle ? activeFillPerSecond : -activeDrainPerSecond) * Time.deltaTime;
        hookProgress = Mathf.Clamp01(hookProgress + delta);
        SetProgressVisual(hookProgress);

        if (hookProgress >= 1f)
        {
            fishWasCaught = true;
            EndHookMinigame(keepCaughtFish: true);
        }
        else if (hookProgress <= 0f)
        {
            fishWasCaught = false;
            EndHookMinigame(keepCaughtFish: false);
        }
    }

    private void DespawnAllNonHookedFish()
    {
        if (raceManager == null)
        {
            return;
        }

        for (int i = raceManager.allActiveFish.Count - 1; i >= 0; i--)
        {
            FishCompetitor fish = raceManager.allActiveFish[i];
            if (fish == null || fish == caughtFish)
            {
                continue;
            }

            raceManager.allActiveFish.RemoveAt(i);
            Destroy(fish.gameObject);
        }
    }

    private float GetFishDifficulty(FishData fish)
    {
        if (fish == null)
        {
            return 0.5f;
        }

        float speedT = Mathf.InverseLerp(0f, Mathf.Max(0.01f, maxFishSwimSpeedForDifficulty), fish.swimSpeed);
        float biteT = 1f - Mathf.Clamp01(fish.biteProbability);
        return Mathf.Clamp01((speedT + biteT) * 0.5f);
    }

    private Vector3 RandomDirectionOnHorizontalPlane()
    {
        Vector2 random = Random.insideUnitCircle;
        if (random.sqrMagnitude < 0.0001f)
        {
            random = Vector2.right;
        }

        return new Vector3(random.x, 0f, random.y).normalized;
    }

    private void SetProgressVisual(float progress01)
    {
        if (hookProgressSlider != null)
        {
            hookProgressSlider.value = progress01;
        }

        if (hookProgressImage != null)
        {
            hookProgressImage.fillAmount = progress01;
        }
    }

    // GIZMO DRAWING - only visible in scene view
#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        Vector2 origin = transform.position;

        // Draw attraction radius
        Handles.color = Color.red;
        Handles.DrawWireDisc(origin, Vector3.up, attractionRadius);

        // Draw bite radius
        Handles.color = Color.green;
        Handles.DrawWireDisc(origin, Vector3.up, biteRadius);

        // Draw hook minigame target radius
        Handles.color = Color.yellow;
        Vector3 circleCenter = Application.isPlaying ? hookCirclePosition : transform.position;
        Handles.DrawWireDisc(new Vector2(circleCenter.x, circleCenter.z), Vector3.up, hookTargetRadius);
    }
#endif
}
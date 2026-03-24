using UnityEngine;
using System.Collections.Generic;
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

    private FishRaceManager raceManager;
    private bool raceOver = false;
    private bool isInWater = false;
    private List<FishCompetitor> activeCompetitors = new List<FishCompetitor>();
    private FishCompetitor caughtFish; // Tracks the fish currently on the hook

    [SerializeField] private AudioClip splashSoundClip;

    void Start()
    {
        // Modern, faster Unity method for finding the manager
        raceManager = FindAnyObjectByType<FishRaceManager>();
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

            // Play sound effect
            SoundFXManager.instance.PlaySoundFXClip(splashSoundClip, transform, 1f);
        }
    }

    private void OnCollisionExit(Collision other)
    {
        // Triggers when the bait gets pulled out of the water
        if (other.gameObject.CompareTag("water"))
        {
            isInWater = false;
            raceOver = false;
            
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
    }
#endif
}
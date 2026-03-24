using UnityEngine;

public class FishCompetitor : MonoBehaviour
{
    [HideInInspector] public FishData myData;
    private Bait targetBait;
    
    public enum FishState { Idle, Attracted, Biting, BiteFail, Caught }
    public FishState currentState = FishState.Idle;

    private FishRaceManager manager;
    private Vector3 wanderTarget;
    
    // How fast fish will rush to the bait
    private float biteSpeed = 6f;
    private Vector3 initialBitePosition;

    public void InitializeIdle(FishData data, FishRaceManager lakeManager)
    {
        myData = data;
        manager = lakeManager;
        currentState = FishState.Idle;
        PickNewWanderTarget();
    }

    public void StartRace(Bait bait)
    {
        targetBait = bait;
        currentState = FishState.Attracted;
    }

    void Update()
    {
        // Fish idles -> is attracted -> bites -> back off if fail -> (restart biting) -> Caught
        if (currentState == FishState.Idle)
        {
            WanderAroundLake();
        }
        else if (currentState == FishState.Attracted && targetBait != null)
        {
            SwimToBait();
        }
        else if (currentState == FishState.Biting && targetBait != null)
        {
            BiteBait();
        }
        else if (currentState == FishState.BiteFail && targetBait != null)
        {
            BiteBackOff();
        }
        // If state is Caught, do absolutely nothing. Let the bait carry the fish!
    }

    private void WanderAroundLake()
    {
        transform.position = Vector3.MoveTowards(transform.position, wanderTarget, (myData.swimSpeed * 0.5f) * Time.deltaTime);
        transform.LookAt(wanderTarget);

        if (Vector3.Distance(transform.position, wanderTarget) < 1f)
        {
            PickNewWanderTarget();
        }
    }

    private void PickNewWanderTarget()
    {
        // Ask the manager for a safe, raycasted spot
        wanderTarget = manager.GetRandomUnderwaterPosition();
    }

    private void SwimToBait()
    {
        transform.LookAt(targetBait.transform.position);

        // Check if fish is close enough to start biting
        if (Vector3.Distance(transform.position, targetBait.transform.position) <= targetBait.biteRadius)
        {
            initialBitePosition = transform.position;
            currentState = FishState.Biting;
        }
        transform.position = Vector3.MoveTowards(transform.position, targetBait.transform.position, myData.swimSpeed * Time.deltaTime);
    }
    
    private void BiteBait()
    {
        transform.LookAt(targetBait.transform.position);

        // When fish is close enough, try biting.
        // TODO: Use the mouth distance instead
        if (Vector3.Distance(transform.position, targetBait.transform.position) <= 0.2f)
        {
            if (Random.value < myData.biteProbability)
            {
                targetBait.DeclareWinner(this);
                Debug.Log("Fish hooked. Starting hook minigame.");
            }
            else
            {
                Debug.Log("failed bite, backing off");
                currentState = FishState.BiteFail;
            }
        }
        transform.position = Vector3.MoveTowards(transform.position, targetBait.transform.position, biteSpeed * Time.deltaTime);
    }

    private void BiteBackOff()
    {
        // Move slowly back and prepare for another bite
        if (Vector3.Distance(transform.position, initialBitePosition) <= 0.1f)
        {
            // TODO: Maybe make this random for when it starts biting again?
            // And/or add that randomly the fish leaves and is uninterested.
            currentState = FishState.Biting;
        }
        transform.position = Vector3.MoveTowards(transform.position, initialBitePosition, 0.1f * biteSpeed * Time.deltaTime);
    }

    public void OnLoseRace()
    {
        targetBait = null;
        currentState = FishState.Idle;
        PickNewWanderTarget();
    }

    public void OnCaught()
    {
        currentState = FishState.Caught;
    }
}
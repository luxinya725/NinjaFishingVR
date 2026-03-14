using UnityEngine;

public class FishCompetitor : MonoBehaviour
{
    [HideInInspector] public FishData myData;
    private Bait targetBait;
    
    public enum FishState { Idle, Racing, Caught }
    public FishState currentState = FishState.Idle;

    private FishRaceManager manager;
    private Vector3 wanderTarget;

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
        currentState = FishState.Racing;
    }

    void Update()
    {
        if (currentState == FishState.Idle)
        {
            WanderAroundLake();
        }
        else if (currentState == FishState.Racing && targetBait != null)
        {
            SwimToBait();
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
        transform.position = Vector3.MoveTowards(transform.position, targetBait.transform.position, myData.swimSpeed * Time.deltaTime);
        transform.LookAt(targetBait.transform.position);

        // Generous bite distance so they don't get stuck on the bait's collider
        if (Vector3.Distance(transform.position, targetBait.transform.position) <= 1.0f)
        {
            targetBait.DeclareWinner(this);
        }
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
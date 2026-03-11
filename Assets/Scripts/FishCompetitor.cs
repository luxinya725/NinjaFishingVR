using UnityEngine;

public class FishCompetitor : MonoBehaviour
{
    [HideInInspector] public FishData myData;
    private Bait targetBait;
    
    // Using an enum to track what the fish is currently doing
    public enum FishState { Idle, Racing }
    public FishState currentState = FishState.Idle;

    private FishRaceManager manager;
    private Vector3 wanderTarget;

    // Called by the manager when spawned into the lake
    public void InitializeIdle(FishData data, FishRaceManager lakeManager)
    {
        myData = data;
        manager = lakeManager;
        currentState = FishState.Idle;
        PickNewWanderTarget();
    }

    // Called by the bait when it falls nearby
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
        else if (currentState == FishState.Racing)
        {
            if (targetBait == null)
            {
                OnLoseRace();
                return;
            }

            SwimToBait();
        }
    }

    private void WanderAroundLake()
    {
        // Swim slowly toward a random point
        transform.position = Vector3.MoveTowards(transform.position, wanderTarget, (myData.swimSpeed * 0.5f) * Time.deltaTime);
        transform.LookAt(wanderTarget);

        // If we reach the wander point, pick a new one
        if (Vector3.Distance(transform.position, wanderTarget) < 1f)
        {
            PickNewWanderTarget();
        }
    }

    private void PickNewWanderTarget()
    {
        // Pick a new random spot nearby to swim to
        Vector2 randomCircle = Random.insideUnitCircle * 5f;
        wanderTarget = transform.position + new Vector3(randomCircle.x, 0, randomCircle.y);
    }

    private void SwimToBait()
    {
        transform.position = Vector3.MoveTowards(transform.position, targetBait.transform.position, myData.swimSpeed * Time.deltaTime);
        transform.LookAt(targetBait.transform.position);

        if (Vector3.Distance(transform.position, targetBait.transform.position) <= 0.1f)
        {
            targetBait.DeclareWinner(this);
        }
    }

    public void OnLoseRace()
    {
        // Instead of despawning, the loser just goes back to wandering the lake!
        targetBait = null;
        currentState = FishState.Idle;
        PickNewWanderTarget();
    }

    public bool IsTargeting(Bait bait)
    {
        return targetBait == bait;
    }
}   
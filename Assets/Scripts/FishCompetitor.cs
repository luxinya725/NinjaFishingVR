using UnityEngine;

public class FishCompetitor : MonoBehaviour
{
    [HideInInspector] public FishData myData;
    private Bait targetBait;
    private bool isRacing = false;

    public void StartRace(Bait bait, FishData data)
    {
        targetBait = bait;
        myData = data;
        isRacing = true;
        
        // Point at the bait
        transform.LookAt(targetBait.transform);
    }

    void Update()
    {
        if (!isRacing || targetBait == null) return;

        // Swim towards the bait
        transform.position = Vector3.MoveTowards(
            transform.position, 
            targetBait.transform.position, 
            myData.swimSpeed * Time.deltaTime
        );

        // Check if we reached the bait
        if (Vector3.Distance(transform.position, targetBait.transform.position) <= 0.1f)
        {
            isRacing = false;
            targetBait.DeclareWinner(this);
        }
    }

    public void OnLoseRace()
    {
        isRacing = false;
        // The fish lost, so it despawns. 
        // You can add a particle effect or "swim away" animation here later!
        Destroy(gameObject);
    }
}
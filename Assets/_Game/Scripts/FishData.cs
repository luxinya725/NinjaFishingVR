using UnityEngine;

[CreateAssetMenu(fileName = "New Fish", menuName = "Fishing Game/Fish Data")]
public class FishData : ScriptableObject
{
    public string fishName = "Standard Fish";
    public GameObject fishPrefab;
    
    [Tooltip("Higher number = more likely to spawn")]
    public float spawnWeight = 50f; 
    public float swimSpeed = 3f;
    
    // For later use in your environment tick
    public float despawnProbability = 10f;

    [Tooltip("Chance of biting (0-1)")]
    public float biteProbability = 0.2f;

    [Range(0f, 1f)]
    [Tooltip("Hook minigame difficulty: 0 = easy, 1 = hard. If <= 0, Bait can infer difficulty from fish stats.")]
    public float minigameDifficulty = 0f;
}
using UnityEngine;

public class EquipmentSpawner : MonoBehaviour
{
    public static EquipmentSpawner instance;

    [SerializeField] private Transform fishingRodSpawnPoint;
    [SerializeField] private Transform katanaSpawnPoint;
    [SerializeField] private Rigidbody bobber;
    [SerializeField] private HelperManager helper;

    private GameObject currentRod;
    private GameObject currentKatana;

    private Bait bobberBait;

    private void Awake()
    {   
        if (instance != null && instance != this) {
            Destroy(gameObject);
        } 
        instance = this;

        bobberBait = bobber != null ? bobber.GetComponent<Bait>() : null;

        SpawnEquippedItems();
    }

    private void SpawnEquippedItems()
    {
        SpawnFishingRod();
        SpawnKatana();
    }

    private void SpawnFishingRod()
    {
        currentRod = Inventory.storage.fishingRod.inGameModel;
        if (currentRod == null)
            return;

        // Debug.Log("Setting bobber to correct fishing rod");
        bobberBait.UpdateFishingRod(currentRod);
        helper.SetObjectBody(0, currentRod.GetComponent<Rigidbody>());

        // Debug.Log("Setting rod to active!");
        currentRod.SetActive(true);
        currentRod.transform.position = fishingRodSpawnPoint.position;
        currentRod.transform.rotation = fishingRodSpawnPoint.rotation;
        // currentRod.transform.localScale = fishingRodSpawnPoint.localScale;
    }

    private void SpawnKatana()
    {
        currentKatana = Inventory.storage.katana.inGameModel;
        if (currentKatana == null)
            return;
        helper.SetObjectBody(1, currentKatana.GetComponent<Rigidbody>());

        // Debug.Log("Setting katana to active!");
        currentKatana.SetActive(true);
        currentKatana.transform.position = katanaSpawnPoint.position;
        currentKatana.transform.rotation = katanaSpawnPoint.rotation;
        // currentKatana.transform.localScale = katanaSpawnPoint.localScale;
    }

    public void SwapRod()
    {
        if (currentRod != null)
        {
            // Destroy(currentRod);
            currentRod.SetActive(false);
        }
        SpawnFishingRod();
    }

    public void SwapKatana()
    {
        if (currentKatana != null)
        {
            // Destroy(currentRod);
            currentKatana.SetActive(false);
        }
        SpawnKatana();
    }
}
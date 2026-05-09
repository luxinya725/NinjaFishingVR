using UnityEngine;

public class HoloTest : MonoBehaviour
{
    [SerializeField] private string resourcesFolder = "FishPrefabs";

    [SerializeField] private float targetSize = 1f;
    [SerializeField] private float spacing = 1.5f;
    [SerializeField, Range(0f, 1f)] private float normalizationStrength = 1f;

    private void Start()
    {
        SpawnAllFish();
    }

    private void SpawnAllFish()
    {
        GameObject[] prefabs = Resources.LoadAll<GameObject>(resourcesFolder);

        int spawned = 0;

        foreach (GameObject prefab in prefabs)
        {
            GameObject holder = new GameObject(prefab.name + "_Holder");
            holder.transform.SetParent(transform);
            holder.transform.localPosition = new Vector3(spawned * spacing, 0f, 0f);
            holder.transform.localRotation = Quaternion.identity;
            holder.transform.localScale = Vector3.one;

            GameObject fish = Instantiate(prefab, holder.transform);
            fish.transform.localPosition = Vector3.zero;
            fish.transform.localRotation = Quaternion.identity;

            FishCompetitor fishComp = fish.GetComponent<FishCompetitor>();
            fishComp.InitializePreview();

            spawned++;
        }
    }
}
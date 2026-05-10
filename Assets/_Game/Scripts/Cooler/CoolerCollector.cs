using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CoolerCollector : MonoBehaviour
{
    [SerializeField] private float collectDuration = 0.6f;
    [SerializeField] private float soundWaitTime = 0.2f;
    [SerializeField] private AudioVariation collectVariations;
    
    private bool hasPlayed = false;
    private readonly HashSet<GameObject> collectingFish = new HashSet<GameObject>();

    public void Collect(GameObject fish)
    {
        if (fish == null || collectingFish.Contains(fish)) { return; }
        collectingFish.Add(fish);
        StartCoroutine(SuckIn(fish));
    }

    private IEnumerator SuckIn(GameObject fish)
    {
        Rigidbody rb = fish.GetComponent<Rigidbody>();
        rb.isKinematic = true;
        
        float elapsed = 0f;
        Vector3 startPos = fish.transform.position;
        Vector3 startScale = fish.transform.localScale;
        hasPlayed = false;

        while (elapsed < collectDuration)
        {
            if (fish == null)
            {
                collectingFish.Remove(fish);
                yield break;
            }

            if (elapsed > soundWaitTime && !hasPlayed)
            {
                hasPlayed = true;
                OneShotAudioManager.instance.PlayVariation(collectVariations, transform.position);
            }

            float t = elapsed / collectDuration;
            float curve = 1f - Mathf.Exp(-6f * t);

            fish.transform.position = Vector3.Lerp(startPos, transform.position, curve);
            fish.transform.localScale = Vector3.Lerp(startScale, Vector3.zero, curve);

            elapsed += Time.deltaTime;
            yield return null;
        }

        FishCompetitor comp = fish.GetComponentInParent<FishCompetitor>();
        if (comp == null)
        {
            collectingFish.Remove(fish);
            Destroy(fish);
            yield break;
        }

        if (Inventory.storage == null)
        {
            Debug.LogWarning("[Cooler] Cannot collect fish because Inventory.storage is not available.", this);
            collectingFish.Remove(fish);
            Destroy(fish);
            yield break;
        }

        Inventory.storage.AddFishRaw(comp);
        TutorialManager.NotifyFishDroppedInCooler();
        // Debug.Log($"[Cooler] Collecting {comp.fishName}");
        // Debug.Log($"[Cooler] inventory data stored for {comp.fishName}: {Inventory.storage.GetAmountRaw(comp)}");
        collectingFish.Remove(fish);
        Destroy(fish);
    }
}

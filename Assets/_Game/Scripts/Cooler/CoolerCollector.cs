using System.Collections;
using UnityEngine;

public class CoolerCollector : MonoBehaviour
{
    [SerializeField] private float collectDuration = 0.6f;
    [SerializeField] private float soundWaitTime = 0.2f;
    [SerializeField] private AudioVariation collectVariations;
    
    private bool hasPlayed = false;

    public void Collect(GameObject fish)
    {
        StartCoroutine(SuckIn(fish));
    }

    private IEnumerator SuckIn(GameObject fish)
    {
        float elapsed = 0f;
        Vector3 startPos = fish.transform.position;
        Vector3 startScale = fish.transform.localScale;
        hasPlayed = false;

        while (elapsed < collectDuration)
        {
            if (fish == null) yield break;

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
        Inventory.storage.AddFish(comp.fishName);
        Debug.Log($"[Cooler] Collecting {comp.fishName}");
        Debug.Log($"[Cooler] inventory data stored for {comp.fishName}: {Inventory.storage.GetNumber(comp.fishName)}");
        Destroy(fish);
    }
}
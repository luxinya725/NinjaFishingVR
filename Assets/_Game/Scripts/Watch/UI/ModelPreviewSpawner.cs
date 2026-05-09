using UnityEngine;

public class ModelPreviewSpawner : MonoBehaviour
{
    [SerializeField] private Transform spawnPointRod;
    [SerializeField] private Transform spawnPointKatana;

    private GameObject currentModel;

    public void ShowModel(GameObject prefab, string type)
    {
        if (currentModel != null)
            Destroy(currentModel);
        if (prefab == null) {return;}

        if (type == "rod")
        {    
            currentModel = Instantiate(prefab, spawnPointRod);
        } else if (type == "katana")
        {
            currentModel = Instantiate(prefab, spawnPointKatana);
        } else
        {
            Debug.LogWarning("[ModelPreview] Unknown equipment type");
        }
        currentModel.SetActive(true); 

        // Apply preview-only setup
        SetLayerRecursively(currentModel, LayerMask.NameToLayer("UIPreview"));

        // Add rotation ONLY here (not in prefab!)
        currentModel.AddComponent<ModelRotator>();

        // Reset transform
        currentModel.transform.localPosition = Vector3.zero;
        currentModel.transform.localRotation = Quaternion.identity;
    }

    private void SetLayerRecursively(GameObject obj, int layer)
    {
        obj.layer = layer;
        foreach (Transform child in obj.transform)
        {
            SetLayerRecursively(child.gameObject, layer);
        }
    }
}
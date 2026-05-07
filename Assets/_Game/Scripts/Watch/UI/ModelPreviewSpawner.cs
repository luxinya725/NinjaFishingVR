using UnityEngine;

public class ModelPreviewSpawner : MonoBehaviour
{
    [SerializeField] private Transform spawnPoint;

    private GameObject currentModel;

    public void ShowModel(GameObject prefab)
    {
        if (currentModel != null)
            Destroy(currentModel);
        if (prefab == null) {return;}

        currentModel = Instantiate(prefab, spawnPoint);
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
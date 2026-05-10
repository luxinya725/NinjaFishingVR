using UnityEngine;

[RequireComponent(typeof(FishCompetitor))]
public class FishHologramMode : MonoBehaviour
{
    [SerializeField] private Material hologramMaterial;
    [SerializeField] private bool rotate = true;
    [SerializeField] private float rotationSpeed = 30f;
    [SerializeField] private float normalizationStrength = 1f;
    [SerializeField] private SkinnedMeshRenderer bodySkinnedMeshRenderer;
    [SerializeField] private float hologramSize = 0.5f;

    public void ApplyHologramMode()
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        foreach (Renderer r in renderers)
        {
            Material[] mats = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < mats.Length; i++) mats[i] = hologramMaterial;
            r.sharedMaterials = mats;
        }
        enabled = true;

        NormalizeToSize(hologramSize);
    }

    public void NormalizeToSize(float targetSize)
    {
        if (bodySkinnedMeshRenderer == null)
        {
            Debug.LogError("Body SkinnedMeshRenderer is not assigned.", this);
            return;
        }

        Bounds bounds = bodySkinnedMeshRenderer.bounds;
        Vector3 size = bounds.size;

        float largestDimension = Mathf.Max(size.x, size.y, size.z);
        float volume = size.x * size.y * size.z;

        if (largestDimension <= 0.0001f || volume <= 0.000001f)
        {
            Debug.LogError("Invalid skinned mesh bounds.", this);
            return;
        }

        float volumeSize = Mathf.Pow(volume, 1f / 3f);

        // 0 = pure volume, 1 = pure longest axis
        float lengthBias = 0.35f;

        float perceivedSize = Mathf.Lerp(volumeSize, largestDimension, lengthBias);

        float scaleFactor = targetSize / perceivedSize;
        float blendedFactor = Mathf.Lerp(1f, scaleFactor, normalizationStrength);

        transform.localScale *= blendedFactor;
    }

    private void Update()
    {
        if (rotate) transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime, Space.World);
    }
}
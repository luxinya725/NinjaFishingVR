using System.Collections.Generic;
using UnityEngine;

public class SceneDarkener : MonoBehaviour
{
    [Header("Exclusions")]
    [SerializeField] private Transform[] immuneRoots;
    [SerializeField] private List<string> immuneTags = new List<string>() { "Fish" };


    [Header("Lighting")]
    [SerializeField] private Light directionalLight;

    [Header("Darkness")]
    [SerializeField, Range(0.05f, 1f)] private float darkestLightMultiplier = 0.20f;
    [SerializeField, Range(0.05f, 1f)] private float darkestAmbientMultiplier = 0.20f;
    [SerializeField, Range(0.05f, 1f)] private float darkestSkyExposure = 0.25f;

    private float baseDirectionalIntensity;
    private float baseAmbientIntensity;
    private float baseSkyExposure;
    private Material skyboxMaterial;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    private class MaterialState
    {
        public Material material;
        public int colorPropertyId;
        public Color originalColor;
    }

    private class RendererEntry
    {
        public Renderer renderer;
        public readonly List<MaterialState> materials = new();
    }

    private readonly List<RendererEntry> entries = new();
    private readonly HashSet<int> seenRendererIds = new();

    private void Awake()
    {
        if (directionalLight != null)
            baseDirectionalIntensity = directionalLight.intensity;

        baseAmbientIntensity = RenderSettings.ambientIntensity;

        skyboxMaterial = RenderSettings.skybox;
        if (skyboxMaterial != null && skyboxMaterial.HasProperty("_Exposure"))
            baseSkyExposure = skyboxMaterial.GetFloat("_Exposure");

        CacheSceneRenderers();
        SetDarkness(0f);
    }

    public void RegisterSpawnedRoot(GameObject root)
    {
        if (root == null)
            return;

        CacheRenderersUnderRoot(root.transform);
    }

    public void SetDarkness(float t)
    {
        t = Mathf.Clamp01(t);

        if (directionalLight != null)
            directionalLight.intensity = baseDirectionalIntensity * Mathf.Lerp(1f, darkestLightMultiplier, t);

        RenderSettings.ambientIntensity = baseAmbientIntensity * Mathf.Lerp(1f, darkestAmbientMultiplier, t);

        if (skyboxMaterial != null && skyboxMaterial.HasProperty("_Exposure"))
            skyboxMaterial.SetFloat("_Exposure", Mathf.Lerp(baseSkyExposure, darkestSkyExposure, t));

        for (int i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            if (entry.renderer == null)
                continue;

            for (int m = 0; m < entry.materials.Count; m++)
            {
                var matState = entry.materials[m];
                if (matState.material == null)
                    continue;

                Color darkened = Color.Lerp(matState.originalColor, Color.black, t);
                matState.material.SetColor(matState.colorPropertyId, darkened);
            }
        }
    }
    void ResetSkybox()
    {
        if (skyboxMaterial != null && skyboxMaterial.HasProperty("_Exposure"))
        {
            skyboxMaterial.SetFloat("_Exposure", 1f); // NOTE: assumes 1 is original exposure
        }
    }
    private void CacheSceneRenderers()
    {
        entries.Clear();
        seenRendererIds.Clear();

        var renderers = FindObjectsByType<Renderer>(FindObjectsSortMode.None);
        foreach (var r in renderers)
            CacheRendererIfValid(r);
    }

    private void CacheRenderersUnderRoot(Transform root)
    {
        var renderers = root.GetComponentsInChildren<Renderer>(true);
        foreach (var r in renderers)
            CacheRendererIfValid(r);
    }

    private void CacheRendererIfValid(Renderer r)
    {
        if (r == null)
            return;

        if (seenRendererIds.Contains(r.GetInstanceID()))
            return;

        if (ShouldExclude(r.transform))
            return;

        var entry = new RendererEntry { renderer = r };

        var materials = r.materials; // creates per-renderer instances, which is fine for a cutscene
        foreach (var mat in materials)
        {
            if (mat == null)
                continue;

            int propId = -1;
            if (mat.HasProperty(BaseColorId))
                propId = BaseColorId;
            else if (mat.HasProperty(ColorId))
                propId = ColorId;

            if (propId == -1)
                continue;

            entry.materials.Add(new MaterialState
            {
                material = mat,
                colorPropertyId = propId,
                originalColor = mat.GetColor(propId)
            });
        }

        if (entry.materials.Count > 0)
        {
            entries.Add(entry);
            seenRendererIds.Add(r.GetInstanceID());
        }
    }

    private bool ShouldExclude(Transform t)
    {
        if (t == null)
            return true;
        if (immuneTags != null && immuneTags.Count > 0)
        {
            foreach (var tag in immuneTags)
            {
                if (!string.IsNullOrEmpty(tag) && HasTagInParents(t, tag))
                    return true;
            }
        }

        if (immuneRoots != null)
        {
            foreach (var root in immuneRoots)
            {
                if (root != null && (t == root || t.IsChildOf(root)))
                    return true;
            }
        }

        return false;
    }

    private static bool HasTagInParents(Transform t, string tag)
    {
        Transform current = t;
        while (current != null)
        {
            if (current.CompareTag(tag))
                return true;

            current = current.parent;
        }

        return false;
    }

    // Clean up
    void OnDisable()
    {
        ResetSkybox();
    }
}
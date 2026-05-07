using UnityEngine;

public class TutorialGlowTarget : MonoBehaviour
{
  [SerializeField] private Renderer[] targetRenderers;
  [SerializeField] private Material glowMaterial;

  [Header("Blink Settings")]
  [SerializeField] private bool blink = true;
  [SerializeField] private float blinkSpeed = 4f;
  [SerializeField] private Color dimBaseColor = new Color(0.75f, 0.75f, 0.75f, 1f);
  [SerializeField] private Color brightBaseColor = Color.white;
  [SerializeField] private Color dimGlowColor = new Color(0.75f, 0.75f, 0.75f, 1f);
  [SerializeField] private Color brightGlowColor = Color.white;
  [SerializeField] private float dimGlowStrength = 1.5f;
  [SerializeField] private float brightGlowStrength = 10f;

  private Material[][] originalMaterials;
  private Material[][] activeGlowMaterials;
  private bool initialized;
  private bool isGlowing;

  private void Awake()
  {
    CacheOriginalMaterials();
    SetGlow(false);
  }

  private void Update()
  {
    if (!isGlowing || !blink || activeGlowMaterials == null)
    {
      return;
    }

    bool flashOn = Mathf.Repeat(Time.time * blinkSpeed, 1f) > 0.5f;

    Color currentBaseColor = flashOn ? brightBaseColor : dimBaseColor;
    Color currentGlowColor = flashOn ? brightGlowColor : dimGlowColor;
    float currentGlowStrength = flashOn ? brightGlowStrength : dimGlowStrength;

    for (int i = 0; i < activeGlowMaterials.Length; i++)
    {
      Material[] materials = activeGlowMaterials[i];
      if (materials == null)
      {
        continue;
      }

      for (int j = 0; j < materials.Length; j++)
      {
        Material mat = materials[j];
        if (mat == null)
        {
          continue;
        }

        if (mat.HasProperty("_BaseColor"))
        {
          mat.SetColor("_BaseColor", currentBaseColor);
        }

        if (mat.HasProperty("_GlowColor"))
        {
          mat.SetColor("_GlowColor", currentGlowColor);
        }

        if (mat.HasProperty("_GlowStrength"))
        {
          mat.SetFloat("_GlowStrength", currentGlowStrength);
        }
      }
    }
  }

  private void CacheOriginalMaterials()
  {
    if (initialized)
    {
      return;
    }

    if (targetRenderers == null || targetRenderers.Length == 0)
    {
      targetRenderers = GetComponentsInChildren<Renderer>(true);
    }

    originalMaterials = new Material[targetRenderers.Length][];
    activeGlowMaterials = new Material[targetRenderers.Length][];

    for (int i = 0; i < targetRenderers.Length; i++)
    {
      Renderer rendererTarget = targetRenderers[i];
      if (rendererTarget != null)
      {
        originalMaterials[i] = rendererTarget.sharedMaterials;
      }
    }

    initialized = true;
  }

  public void SetGlow(bool shouldGlow)
  {
    CacheOriginalMaterials();
    isGlowing = shouldGlow;

    for (int i = 0; i < targetRenderers.Length; i++)
    {
      Renderer rendererTarget = targetRenderers[i];
      if (rendererTarget == null)
      {
        continue;
      }

      if (shouldGlow)
      {
        int materialCount = rendererTarget.sharedMaterials.Length;
        Material[] glowMaterials = new Material[materialCount];

        for (int j = 0; j < materialCount; j++)
        {
          Material runtimeGlowMaterial = new Material(glowMaterial);

          if (runtimeGlowMaterial.HasProperty("_BaseColor"))
          {
            runtimeGlowMaterial.SetColor("_BaseColor", dimBaseColor);
          }

          if (runtimeGlowMaterial.HasProperty("_GlowColor"))
          {
            runtimeGlowMaterial.SetColor("_GlowColor", dimGlowColor);
          }

          if (runtimeGlowMaterial.HasProperty("_GlowStrength"))
          {
            runtimeGlowMaterial.SetFloat("_GlowStrength", dimGlowStrength);
          }

          glowMaterials[j] = runtimeGlowMaterial;
        }

        activeGlowMaterials[i] = glowMaterials;
        rendererTarget.materials = glowMaterials;
      }
      else
      {
        rendererTarget.materials = originalMaterials[i];
        activeGlowMaterials[i] = null;
      }
    }
  }
}

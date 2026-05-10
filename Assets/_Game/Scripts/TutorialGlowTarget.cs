using UnityEngine;

public class TutorialGlowTarget : MonoBehaviour
{
  [SerializeField] private Renderer[] targetRenderers;
  [SerializeField] private Material glowMaterial;

  [Header("Blink Settings")]
  [SerializeField] private bool blink = true;

  [Tooltip("Seconds to wait between blink bursts.")]
  [SerializeField] private float blinkWaitSeconds = 1.2f;

  [Tooltip("How long the bright blink lasts.")]
  [SerializeField] private float blinkDurationSeconds = 0.4f;

  [SerializeField] private Color dimBaseTint = new Color32(0xBF, 0xBF, 0xBF, 0xFF);
  [SerializeField] private Color brightBaseTint = Color.white;

  [SerializeField] private Color dimGlowColor = Color.black;
  [SerializeField] private Color brightGlowColor = new Color32(0x00, 0x64, 0xD1, 0xFF);
  [SerializeField] private float dimGlowStrength = 1.5f;
  [SerializeField] private float brightGlowStrength = 10f;

  private Material[][] originalMaterials;
  private Material[][] activeGlowMaterials;
  private Color[][] originalBaseColors;

  private bool initialized;
  private bool isGlowing;

  private void Awake()
  {
    CacheOriginalMaterials();
    SetGlow(false);
  }

  private void Update()
  {
    if (!isGlowing || activeGlowMaterials == null)
    {
      return;
    }

    bool flashOn = true;

    if (blink)
    {
      float cycleLength = Mathf.Max(0.01f, blinkWaitSeconds + blinkDurationSeconds);
      float cycleTime = Mathf.Repeat(Time.time, cycleLength);

      flashOn = cycleTime >= blinkWaitSeconds;
    }

    Color currentBaseTint = flashOn ? brightBaseTint : dimBaseTint;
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

        Color originalColor = GetStoredOriginalBaseColor(i, j);
        Color currentBaseColor = originalColor * currentBaseTint;
        currentBaseColor.a = originalColor.a;

        SetColorIfExists(mat, "_BaseColor", currentBaseColor);
        SetColorIfExists(mat, "_Color", currentBaseColor);

        SetColorIfExists(mat, "_GlowColor", currentGlowColor);
        SetFloatIfExists(mat, "_GlowStrength", currentGlowStrength);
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
    originalBaseColors = new Color[targetRenderers.Length][];

    for (int i = 0; i < targetRenderers.Length; i++)
    {
      Renderer rendererTarget = targetRenderers[i];

      if (rendererTarget != null)
      {
        originalMaterials[i] = (Material[])rendererTarget.sharedMaterials.Clone();
      }
    }

    initialized = true;
  }

  public void SetGlow(bool shouldGlow)
  {
    CacheOriginalMaterials();

    if (glowMaterial == null)
    {
      Debug.LogWarning($"{nameof(TutorialGlowTarget)} has no glow material assigned.", this);
      return;
    }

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
        Material[] sourceMaterials = originalMaterials[i];

        if (sourceMaterials == null)
        {
          continue;
        }

        int materialCount = sourceMaterials.Length;
        Material[] glowMaterials = new Material[materialCount];
        originalBaseColors[i] = new Color[materialCount];

        for (int j = 0; j < materialCount; j++)
        {
          Material originalMat = sourceMaterials[j];
          Material runtimeGlowMaterial = new Material(glowMaterial);

          CopyTextureAndColor(originalMat, runtimeGlowMaterial);

          Color originalColor = GetSourceBaseColor(originalMat);
          originalBaseColors[i][j] = originalColor;

          SetColorIfExists(runtimeGlowMaterial, "_BaseColor", originalColor);
          SetColorIfExists(runtimeGlowMaterial, "_Color", originalColor);

          SetColorIfExists(runtimeGlowMaterial, "_GlowColor", dimGlowColor);
          SetFloatIfExists(runtimeGlowMaterial, "_GlowStrength", dimGlowStrength);

          glowMaterials[j] = runtimeGlowMaterial;
        }

        activeGlowMaterials[i] = glowMaterials;
        rendererTarget.sharedMaterials = glowMaterials;
      }
      else
      {
        if (originalMaterials != null && i < originalMaterials.Length)
        {
          rendererTarget.sharedMaterials = originalMaterials[i];
        }

        DestroyRuntimeMaterials(activeGlowMaterials[i]);
        activeGlowMaterials[i] = null;
      }
    }
  }

  private void CopyTextureAndColor(Material source, Material destination)
  {
    if (source == null || destination == null)
    {
      return;
    }

    CopyTextureProperty(source, destination, "_BaseMap");
    CopyTextureProperty(source, destination, "_MainTex");

    if (source.HasProperty("_BaseColor") && destination.HasProperty("_BaseColor"))
    {
      destination.SetColor("_BaseColor", source.GetColor("_BaseColor"));
    }

    if (source.HasProperty("_Color") && destination.HasProperty("_Color"))
    {
      destination.SetColor("_Color", source.GetColor("_Color"));
    }
  }

  private void CopyTextureProperty(Material source, Material destination, string propertyName)
  {
    if (!source.HasProperty(propertyName) || !destination.HasProperty(propertyName))
    {
      return;
    }

    Texture texture = source.GetTexture(propertyName);

    if (texture == null)
    {
      return;
    }

    destination.SetTexture(propertyName, texture);
    destination.SetTextureScale(propertyName, source.GetTextureScale(propertyName));
    destination.SetTextureOffset(propertyName, source.GetTextureOffset(propertyName));
  }

  private Color GetSourceBaseColor(Material source)
  {
    if (source == null)
    {
      return Color.white;
    }

    if (source.HasProperty("_BaseColor"))
    {
      return source.GetColor("_BaseColor");
    }

    if (source.HasProperty("_Color"))
    {
      return source.GetColor("_Color");
    }

    return Color.white;
  }

  private Color GetStoredOriginalBaseColor(int rendererIndex, int materialIndex)
  {
    if (originalBaseColors == null ||
        rendererIndex >= originalBaseColors.Length ||
        originalBaseColors[rendererIndex] == null ||
        materialIndex >= originalBaseColors[rendererIndex].Length)
    {
      return Color.white;
    }

    return originalBaseColors[rendererIndex][materialIndex];
  }

  private void SetColorIfExists(Material material, string propertyName, Color color)
  {
    if (material != null && material.HasProperty(propertyName))
    {
      material.SetColor(propertyName, color);
    }
  }

  private void SetFloatIfExists(Material material, string propertyName, float value)
  {
    if (material != null && material.HasProperty(propertyName))
    {
      material.SetFloat(propertyName, value);
    }
  }

  private void DestroyRuntimeMaterials(Material[] materials)
  {
    if (materials == null)
    {
      return;
    }

    for (int i = 0; i < materials.Length; i++)
    {
      if (materials[i] == null)
      {
        continue;
      }

      if (Application.isPlaying)
      {
        Destroy(materials[i]);
      }
      else
      {
        DestroyImmediate(materials[i]);
      }
    }
  }

  private void OnDisable()
  {
    if (isGlowing)
    {
      SetGlow(false);
    }
  }

  private void OnDestroy()
  {
    DestroyRuntimeMaterials(activeGlowMaterials == null ? null : FlattenMaterials(activeGlowMaterials));
  }

  private Material[] FlattenMaterials(Material[][] nestedMaterials)
  {
    if (nestedMaterials == null)
    {
      return null;
    }

    int count = 0;

    for (int i = 0; i < nestedMaterials.Length; i++)
    {
      if (nestedMaterials[i] != null)
      {
        count += nestedMaterials[i].Length;
      }
    }

    Material[] flattened = new Material[count];
    int index = 0;

    for (int i = 0; i < nestedMaterials.Length; i++)
    {
      if (nestedMaterials[i] == null)
      {
        continue;
      }

      for (int j = 0; j < nestedMaterials[i].Length; j++)
      {
        flattened[index] = nestedMaterials[i][j];
        index++;
      }
    }

    return flattened;
  }
}
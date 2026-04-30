using UnityEngine;

public class RandomFishVariant : MonoBehaviour
{
    [Header("Hue")]
    [SerializeField] private float hueShiftRange = 0.15f;

    [Header("Scale")]
    [SerializeField] private float baseScale = 1f;
    [SerializeField] private float scaleVariance = 0.25f;

    private static Shader HueShiftShader;

    private void Awake()
    {
        if (HueShiftShader == null)
        {
            HueShiftShader = Shader.Find("Custom/FishHueShift");
            if (HueShiftShader == null)
            {
                Debug.LogError("Custom/FishHueShift shader not found!");
                return;
            }
        }

        ApplyRandomVariant();
    }

    private void ApplyRandomVariant()
    {
        transform.localScale = Vector3.one * (baseScale + Random.Range(-scaleVariance, scaleVariance));

        float hueShift = Random.Range(-hueShiftRange, hueShiftRange);

        foreach (Renderer r in GetComponentsInChildren<Renderer>())
        {
            foreach (Material mat in r.materials)
            {
                Texture mainTex = mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") :
                                  mat.HasProperty("_BaseMap")  ? mat.GetTexture("_BaseMap") : null;

                mat.shader = HueShiftShader;

                if (mainTex != null)
                    mat.SetTexture("_MainTex", mainTex);

                mat.SetFloat("_HueShift", hueShift);
            }
        }
    }
}
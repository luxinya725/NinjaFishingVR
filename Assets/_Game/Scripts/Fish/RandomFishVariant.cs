using UnityEngine;

public class RandomFishVariant : MonoBehaviour
{
    [SerializeField] private bool applyShader = true;
    [SerializeField] private float hueShiftRange = 0.15f;
    [SerializeField] private float thickVariance = 0.2f;
    [SerializeField] private float lengthVariance = 0.2f;

    private static Shader HueShiftShader;
    public float LengthFactor { get; private set; } = 1f;

    private void Start()
    {
        if (!applyShader) return;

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
        float thickFactor = Random.Range(1f-thickVariance, 1f+thickVariance);
        float lengthFactor = Random.Range(1f-lengthVariance, 1f+lengthVariance);
        if (thickVariance == lengthVariance) { lengthFactor = thickFactor; }
        LengthFactor = lengthFactor;
        transform.localScale = Vector3.Scale(transform.localScale, new Vector3(thickFactor, thickFactor, lengthFactor));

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

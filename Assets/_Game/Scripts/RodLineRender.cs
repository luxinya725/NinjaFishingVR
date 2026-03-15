using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
[RequireComponent(typeof(Renderer))]
public class FishingLine : MonoBehaviour
{
    public Transform rodTip;
    public Transform bobber;
    public RodLogic fishingRod;
    public Gradient ropeColorMap;

    Material mat;
    LineRenderer line;

    void Start()
    {
        line = GetComponent<LineRenderer>();
        mat = GetComponent<Renderer>().material;
    }

    void LateUpdate()
    {
        float realLength = (bobber.position - rodTip.position).magnitude;
        float ratio = realLength / fishingRod.lineLength;
        mat.SetColor("_BaseColor", ropeColorMap.Evaluate(ratio));

        line.SetPosition(0, rodTip.position);
        line.SetPosition(1, bobber.position);
    }
}
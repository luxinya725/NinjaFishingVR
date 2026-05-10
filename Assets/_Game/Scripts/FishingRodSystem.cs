using UnityEngine;

public class FishingRodSystem : MonoBehaviour
{
    [SerializeField] private RodLogic rodLogic;
    [SerializeField] private RodLine rodLine;
    [SerializeField] private BobberRotation bobberRotation;

    private void FixedUpdate()
    {
        rodLine.DoFixedUpdate(Time.fixedDeltaTime);
    }

    private void LateUpdate()
    {
        rodLine.DoLateUpdate();
        bobberRotation.UpdateRotation();
    }
}
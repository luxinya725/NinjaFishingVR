using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
[RequireComponent(typeof(XRGrabInteractable))]
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(FishCompetitor))]

public class FishCatch : MonoBehaviour
{
    [SerializeField] private Transform hookPoint;
    
    private Rigidbody body;
    private XRGrabInteractable grabInteractable;
    private ConfigurableJoint hookJoint;
    private Bait ownerBait;

    public bool HasOwnerBait => ownerBait != null;
    public Bait OwnerBait => ownerBait;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        grabInteractable = GetComponent<XRGrabInteractable>();
    }

    public void AttachToBobberPhysics(Transform bobberHookPoint, Bait bait)
    {
        grabInteractable.enabled = true;
        
        ownerBait = bait;

        Rigidbody bobberRb = bobberHookPoint.GetComponentInParent<Rigidbody>();

        body.isKinematic = false;
        body.useGravity = true;

        hookJoint = gameObject.AddComponent<ConfigurableJoint>();
        hookJoint.connectedBody = bobberRb;
        hookJoint.autoConfigureConnectedAnchor = false;
        hookJoint.anchor = transform.InverseTransformPoint(hookPoint.position);
        hookJoint.connectedAnchor = bobberRb.transform.InverseTransformPoint(bobberHookPoint.position);
        hookJoint.xMotion = ConfigurableJointMotion.Locked;
        hookJoint.yMotion = ConfigurableJointMotion.Locked;
        hookJoint.zMotion = ConfigurableJointMotion.Locked;
        hookJoint.angularXMotion = ConfigurableJointMotion.Free;
        hookJoint.angularYMotion = ConfigurableJointMotion.Free;
        hookJoint.angularZMotion = ConfigurableJointMotion.Free;
        hookJoint.enableCollision = false;
        body.mass = 0f;

        grabInteractable.selectEntered.AddListener(OnGrabbed);
    }

    public void Deattach(Transform releaseParent)
    {
        grabInteractable.selectEntered.RemoveListener(OnGrabbed);
        ownerBait = null;

        if (hookJoint != null)
        {
            Destroy(hookJoint);
            hookJoint = null;
        }
        transform.SetParent(releaseParent, true);
        body.mass = 1f;
        
        FishCompetitor fish = GetComponent<FishCompetitor>();
        fish.MarkReleased();
    }

    private void OnGrabbed(SelectEnterEventArgs args) { ownerBait.ReleaseCaughtFish(); }
}
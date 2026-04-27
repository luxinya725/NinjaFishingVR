using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
[RequireComponent(typeof(XRGrabInteractable))]
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(FishCompetitor))]

[RequireComponent(typeof(FishCatch))]
public class FishCatch : MonoBehaviour
{
    private Rigidbody body;
    private XRGrabInteractable grabInteractable;
    [SerializeField] private Transform hookPoint;
    private ConfigurableJoint hookJoint;
    private Bait ownerBait;
    
    [Header("Velocity Release")]
    [SerializeField] private float releaseVelocityThreshold = 4f;
    [SerializeField] private float velocityExcessBudget = 2.0f;        // seconds worth of budget

    public bool HasOwnerBait => ownerBait != null;
    private float accumulatedVelocityExcess;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        grabInteractable = GetComponent<XRGrabInteractable>();
    }

    private void Update()
    {
        if (ownerBait == null || !ownerBait.HasCaughtFishAttached) return;

        float excess = body.linearVelocity.magnitude - releaseVelocityThreshold;
        accumulatedVelocityExcess += excess * Time.deltaTime;
        accumulatedVelocityExcess = Mathf.Max(0f, accumulatedVelocityExcess);

        if (accumulatedVelocityExcess >= velocityExcessBudget)
            ownerBait.ReleaseCaughtFish();
    }

    public void AttachToBobberPhysics(Transform bobberHookPoint, XRInteractionManager interactionManager, Bait bait)
    {
        grabInteractable.interactionManager = interactionManager;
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
        accumulatedVelocityExcess = 0f;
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

        accumulatedVelocityExcess = 0f;
    }

    private void OnGrabbed(SelectEnterEventArgs args) { ownerBait.ReleaseCaughtFish(); }
}
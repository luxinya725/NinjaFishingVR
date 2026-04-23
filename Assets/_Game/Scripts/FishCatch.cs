using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(XRGrabInteractable))]
[RequireComponent(typeof(Rigidbody))]
public class FishCatch : MonoBehaviour
{
    private Rigidbody body;
    private XRGrabInteractable grabInteractable;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        grabInteractable = GetComponent<XRGrabInteractable>();
    }

    public void AttachTo(Transform parent, XRInteractionManager interactionManager)
    {
        Transform t = transform;
        t.SetParent(parent, worldPositionStays: false);
        t.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        SetKinematicState();
        grabInteractable.interactionManager = interactionManager;
    }

    public void Deattach(Transform parent)
    {
        transform.SetParent(parent, worldPositionStays: true);
        SetDynamicState();
    }

    private void SetKinematicState()
    {
        if (body == null) { return; }
        body.isKinematic = true;
        body.useGravity = false;
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
    }

    private void SetDynamicState()
    {
        if (body == null) { return; }
        body.isKinematic = false;
        body.useGravity = true;
        body.detectCollisions = true;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.constraints &= ~(RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezePositionZ);
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        body.WakeUp();
    }
}
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public class HandChecker : MonoBehaviour
{
    public XRGrabInteractable grabInteractable;
    public IXRSelectInteractor currentInteractor = null;
    private void OnEnable()
    {
        grabInteractable.selectEntered.AddListener(OnGrab);
        grabInteractable.selectExited.AddListener(OnRelease);
    }

    private void OnDisable()
    {
        grabInteractable.selectEntered.RemoveListener(OnGrab);
        grabInteractable.selectExited.RemoveListener(OnRelease);
    }

    private void OnGrab(SelectEnterEventArgs args)
    {
        var interactor = args.interactorObject;
        currentInteractor = interactor;
    }

    private void OnRelease(SelectExitEventArgs args)
    {
        currentInteractor = null;
    }

    public string GetHandName()
    {
        if (currentInteractor == null)
        {
            return null;
        }
        var controllerTransform = currentInteractor.transform.parent;
        if (controllerTransform.name.Contains("Left"))
        {
            return "left";
        }
        else if (controllerTransform.name.Contains("Right"))
        {
            return "right";
        }
        return "error, couldn't find right hand from parent object of interactor.";
    }
}
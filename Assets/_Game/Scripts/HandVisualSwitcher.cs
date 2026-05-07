using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;

public class HandVisualSwitcher : MonoBehaviour
{
  [Header("Hand Models")]
  [Tooltip("The default hand model used in the idle state.")]
  public GameObject defaultHand;

  [Tooltip("The hand model displayed when the grab action is triggered or holding an object.")]
  public GameObject grabHand;

  [Header("Input Settings")]
  [Tooltip("The Input Action Reference for grabbing (usually Grip or Select).")]
  public InputActionReference grabAction;

  [Header("XR Interaction")]
  [Tooltip("Drag the Interactor that handles grabbing here (e.g., Near-Far Interactor or Direct Interactor).")]
  public UnityEngine.XR.Interaction.Toolkit.Interactors.XRBaseInteractor interactor;

  // State tracking
  private bool isPressing = false;
  private bool isHoldingObject = false;

  private void OnEnable()
  {
    // 1. Listen to Input System events (Button presses)
    if (grabAction != null)
    {
      grabAction.action.Enable();
      grabAction.action.started += OnGrabStarted;
      grabAction.action.canceled += OnGrabCanceled;
    }

    // 2. Listen to XR Interaction Toolkit events (Grabbing objects)
    if (interactor != null)
    {
      interactor.selectEntered.AddListener(OnSelectEntered);
      interactor.selectExited.AddListener(OnSelectExited);
    }
  }

  private void OnDisable()
  {
    if (grabAction != null)
    {
      grabAction.action.started -= OnGrabStarted;
      grabAction.action.canceled -= OnGrabCanceled;
    }

    if (interactor != null)
    {
      interactor.selectEntered.RemoveListener(OnSelectEntered);
      interactor.selectExited.RemoveListener(OnSelectExited);
    }
  }

  private void Start()
  {
    UpdateHandVisuals();
  }

  // --- Input Events ---
  private void OnGrabStarted(InputAction.CallbackContext context)
  {
    isPressing = true;
    UpdateHandVisuals();
  }

  private void OnGrabCanceled(InputAction.CallbackContext context)
  {
    isPressing = false;
    UpdateHandVisuals();
  }

  // --- XRI Interactor Events ---
  private void OnSelectEntered(SelectEnterEventArgs args)
  {
    isHoldingObject = true;
    UpdateHandVisuals();
  }

  private void OnSelectExited(SelectExitEventArgs args)
  {
    isHoldingObject = false;
    UpdateHandVisuals();
  }

  // --- Core Logic ---
  private void UpdateHandVisuals()
  {
    // Show grab hand if EITHER pressing the button OR holding an object
    bool shouldShowGrab = isPressing || isHoldingObject;

    if (defaultHand != null) defaultHand.SetActive(!shouldShowGrab);
    if (grabHand != null) grabHand.SetActive(shouldShowGrab);
  }
}
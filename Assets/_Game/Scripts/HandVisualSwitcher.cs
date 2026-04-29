using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public class HandVisualSwitcher : MonoBehaviour
{
  [SerializeField] private GameObject openHand;
  [SerializeField] private GameObject grabHand;
  [SerializeField] private XRBaseInteractor interactor;

  private bool showingGrab;

  private void Start()
  {
    UpdateHandVisual();
  }

  private void Update()
  {
    UpdateHandVisual();
  }

  private void UpdateHandVisual()
  {
    bool shouldShowGrab = interactor != null && interactor.hasSelection;

    if (shouldShowGrab == showingGrab)
      return;

    showingGrab = shouldShowGrab;

    if (showingGrab)
      ShowGrabHand();
    else
      ShowOpenHand();
  }

  private void ShowOpenHand()
  {
    if (openHand != null) openHand.SetActive(true);
    if (grabHand != null) grabHand.SetActive(false);
  }

  private void ShowGrabHand()
  {
    if (openHand != null) openHand.SetActive(false);
    if (grabHand != null) grabHand.SetActive(true);
  }
}

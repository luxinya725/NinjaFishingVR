using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class XRLoadSceneOnSelect : MonoBehaviour
{
  [Header("Fish Spawner")]
  public FishSpawner fishSpawner;

  XRBaseInteractable interactable;

  void Awake()
  {
    interactable = GetComponent<XRBaseInteractable>();
  }

  void OnEnable()
  {
    interactable.activated.AddListener(OnActivate);
  }

  void OnDisable()
  {
    interactable.activated.RemoveListener(OnActivate);
  }

  void OnActivate(ActivateEventArgs args)
  {
    if (fishSpawner == null)
    {
      Debug.LogWarning("XRLoadSceneOnSelect: fishSpawner is not assigned.", this);
      return;
    }
    fishSpawner.ToggleSpawning();
  }
}

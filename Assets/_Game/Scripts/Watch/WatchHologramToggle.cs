using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class WatchHologramToggle : MonoBehaviour
{
    [SerializeField] private GameObject uiObject;

    public void OnPoked(SelectEnterEventArgs args)
    {
        uiObject.SetActive(!uiObject.activeSelf);
    }
}
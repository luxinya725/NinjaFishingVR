using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UIElements;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.UI;

[RequireComponent(typeof(XRBaseInteractable))]
public class WatchHologramToggle : MonoBehaviour
{
    [SerializeField] private GameObject uiObject;
    [SerializeField] private bool ensureXRUIEventSystem = true;
    [SerializeField] private XRBaseInteractable triggerInteractable;
    [SerializeField] private bool allowSelectToggle;
    [SerializeField] private bool toggleOnSelectEntered = true;

    private readonly List<IXRHoverInteractor> hoveringInteractors = new();
    private int lastToggleFrame = -1;

    private void Awake()
    {
        ResolveInteractable();
        EnsureXRUIInteractionSupport();
        SyncHologramSurface();
    }

    private void OnEnable()
    {
        ResolveInteractable();

        if (triggerInteractable == null)
        {
            return;
        }

        triggerInteractable.hoverEntered.AddListener(OnHoverEntered);
        triggerInteractable.hoverExited.AddListener(OnHoverExited);
        triggerInteractable.selectEntered.AddListener(OnSelectEntered);
    }

    private void OnDisable()
    {
        if (triggerInteractable != null)
        {
            triggerInteractable.hoverEntered.RemoveListener(OnHoverEntered);
            triggerInteractable.hoverExited.RemoveListener(OnHoverExited);
            triggerInteractable.selectEntered.RemoveListener(OnSelectEntered);
        }

        hoveringInteractors.Clear();
    }

    private void Reset()
    {
        ResolveInteractable();
    }

    private void Update()
    {
        if (WasTriggerPressedByHoveringInteractor())
        {
            ToggleHologram();
        }
    }

    public void OnPoked(SelectEnterEventArgs args)
    {
        if (allowSelectToggle)
        {
            ToggleHologram();
        }
    }

    private void ToggleHologram()
    {
        if (lastToggleFrame == Time.frameCount)
        {
            return;
        }

        lastToggleFrame = Time.frameCount;

        if (uiObject == null)
        {
            return;
        }

        bool activate = !uiObject.activeSelf;
        if (activate)
        {
            EnsureXRUIInteractionSupport();
            SyncHologramSurface();
        }

        uiObject.SetActive(activate);

        if (activate)
        {
            SyncHologramSurface();
        }
    }

    private void ResolveInteractable()
    {
        if (triggerInteractable == null)
        {
            triggerInteractable = GetComponent<XRBaseInteractable>();
        }
    }

    private void OnHoverEntered(HoverEnterEventArgs args)
    {
        if (args.interactorObject != null && !hoveringInteractors.Contains(args.interactorObject))
        {
            hoveringInteractors.Add(args.interactorObject);
        }
    }

    private void OnHoverExited(HoverExitEventArgs args)
    {
        hoveringInteractors.Remove(args.interactorObject);
    }

    private void OnSelectEntered(SelectEnterEventArgs args)
    {
        if (toggleOnSelectEntered || allowSelectToggle)
        {
            ToggleHologram();
        }
    }

    private bool WasTriggerPressedByHoveringInteractor()
    {
        for (int index = hoveringInteractors.Count - 1; index >= 0; index--)
        {
            IXRHoverInteractor interactor = hoveringInteractors[index];
            if (interactor == null || interactor is Object unityObject && unityObject == null)
            {
                hoveringInteractors.RemoveAt(index);
                continue;
            }

            if (interactor is NearFarInteractor nearFarInteractor &&
                nearFarInteractor.uiPressInput.ReadWasPerformedThisFrame())
            {
                return true;
            }

            if (interactor is XRRayInteractor rayInteractor &&
                rayInteractor.uiPressInput.ReadWasPerformedThisFrame())
            {
                return true;
            }
        }

        return false;
    }

    private void SyncHologramSurface()
    {
        if (uiObject == null)
        {
            return;
        }

        WatchWorldSpaceColliderSync colliderSync = uiObject.GetComponent<WatchWorldSpaceColliderSync>();
        colliderSync?.SyncNow();
    }

    private void EnsureXRUIInteractionSupport()
    {
        if (!ensureXRUIEventSystem || !Application.isPlaying)
        {
            return;
        }

        if (FindAnyObjectByType<XRUIToolkitManager>() == null)
        {
            new GameObject("XR UI Toolkit Manager").AddComponent<XRUIToolkitManager>();
        }

        EnsurePanelInputConfiguration();

        EventSystem eventSystem = EventSystem.current != null
            ? EventSystem.current
            : FindAnyObjectByType<EventSystem>();

        if (eventSystem == null)
        {
            GameObject eventSystemObject = new("UI EventSystem");
            eventSystem = eventSystemObject.AddComponent<EventSystem>();
        }

        if (eventSystem.GetComponent<XRUIInputModule>() != null)
        {
            return;
        }

        foreach (BaseInputModule inputModule in eventSystem.GetComponents<BaseInputModule>())
        {
            if (inputModule != null)
            {
                inputModule.enabled = false;
            }
        }

        eventSystem.gameObject.AddComponent<XRUIInputModule>();
    }

    private void EnsurePanelInputConfiguration()
    {
        PanelInputConfiguration panelInputConfiguration = FindAnyObjectByType<PanelInputConfiguration>();

        if (panelInputConfiguration == null)
        {
            panelInputConfiguration = new GameObject("Panel Input Configuration").AddComponent<PanelInputConfiguration>();
        }

        panelInputConfiguration.panelInputRedirection = PanelInputConfiguration.PanelInputRedirection.Never;
    }
}

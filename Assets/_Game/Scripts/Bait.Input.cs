using System.Collections.Generic;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using XRCommonUsages = UnityEngine.XR.CommonUsages;
using XRInputDevice = UnityEngine.XR.InputDevice;
using XRInputDeviceCharacteristics = UnityEngine.XR.InputDeviceCharacteristics;
using XRInputDevices = UnityEngine.XR.InputDevices;

public partial class Bait
{
    private bool ReadReleasePressed()
    {
        if (releaseCaughtFishAction.action != null && releaseCaughtFishAction.action.WasPressedThisFrame())
        {
            return true;
        }

        if (!useRightControllerAButtonFallback)
        {
            return false;
        }

        if (TryGetRightController(out XRInputDevice rightController)
            && rightController.TryGetFeatureValue(XRCommonUsages.primaryButton, out bool aPressed))
        {
            return aPressed;
        }

        return false;
    }

    private void EnableAction(InputActionProperty actionProperty)
    {
        if (actionProperty.action != null)
        {
            actionProperty.action.Enable();
        }
    }

    private void DisableAction(InputActionProperty actionProperty)
    {
        if (actionProperty.action != null)
        {
            actionProperty.action.Disable();
        }
    }

    private bool TryGetRightController(out XRInputDevice rightController)
    {
        if (cachedRightController.isValid)
        {
            rightController = cachedRightController;
            return true;
        }

        XRInputDeviceCharacteristics desired = XRInputDeviceCharacteristics.HeldInHand
            | XRInputDeviceCharacteristics.Controller
            | XRInputDeviceCharacteristics.Right;

        var devices = new List<XRInputDevice>();
        XRInputDevices.GetDevicesWithCharacteristics(desired, devices);
        if (devices.Count > 0)
        {
            cachedRightController = devices[0];
            rightController = cachedRightController;
            return true;
        }

        rightController = default;
        return false;
    }
}

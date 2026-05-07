using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public class HapticManager : MonoBehaviour
{
    public static HapticManager Instance { get; private set; }

    [Header("Haptic Players")]
    [SerializeField] private HapticImpulsePlayer leftHand;
    [SerializeField] private HapticImpulsePlayer rightHand;

    public enum HapticType
    {
        FishingRod_Bite,
        FishingRod_Hooked,
        FishingRod_ReelTick,
        FishingRod_Minigame_Failing,
        FishingRod_Minigame_Won,
        Slice,
    }

    [System.Serializable]
    public struct HapticProfile
    {
        public float amplitude;
        public float duration;
    }

    [System.Serializable]
    public struct HapticEntry
    {
        public HapticType type;
        public HapticProfile profile;
    }

    [SerializeField] private List<HapticEntry> entries;

    private Dictionary<HapticType, HapticProfile> lookup;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        lookup = new Dictionary<HapticType, HapticProfile>();
        foreach (var e in entries)
        {
            lookup[e.type] = e.profile;
        }
    }

    // 🔹 Main entry point (string-based hand selection)
    public void Play(HapticType type, string hand = "auto", IXRInteractor interactor = null)
    {
        if (!lookup.TryGetValue(type, out var profile)) return;

        switch (hand.ToLower())
        {
            case "left":
                Pulse(leftHand, profile);
                break;

            case "right":
                Pulse(rightHand, profile);
                break;

            case "both":
                Pulse(leftHand, profile);
                Pulse(rightHand, profile);
                break;

            case "auto":
            default:
                if (interactor != null)
                {
                    var player = GetPlayerFromInteractor(interactor);
                    Pulse(player, profile);
                }
                break;
        }
    }

    private void Pulse(HapticImpulsePlayer player, HapticProfile profile)
    {
        if (player != null)
        {
            player.SendHapticImpulse(profile.amplitude, profile.duration);
        }
    }

    private HapticImpulsePlayer GetPlayerFromInteractor(IXRInteractor interactor)
    {
        var controller = interactor.transform.GetComponentInParent<XRBaseController>();

        if (controller == null)
            return null;

        // Simple left/right detection via name (works in most rigs)
        if (controller.name.ToLower().Contains("left"))
            return leftHand;

        if (controller.name.ToLower().Contains("right"))
            return rightHand;

        return null;
    }
}
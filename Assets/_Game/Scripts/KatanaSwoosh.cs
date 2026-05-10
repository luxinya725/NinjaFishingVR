using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(AudioSource))]
public class KatanaSwoosh : MonoBehaviour
{
    [Header("Speed Range")]
    public float minSpeedToPlay = 0.05f;
    public float maxExpectedSpeed = 20f;

    [Header("Motion Weighting")]
    public float rotationRadius = 0.75f;
    public float angularWeight = 1f;
    public float linearWeight = 1f;

    [Header("Audio")]
    public float minVolume = 0f;
    public float maxVolume = 1f;
    public float minPitch = 0.8f;
    public float maxPitch = 1.5f;

    [Header("Smoothing")]
    public float volumeSmooth = 8f;
    public float pitchSmooth = 8f;

    private AudioSource audioSource;
    private XRGrabInteractable grabInteractable;

    private Vector3 lastPosition;
    private Quaternion lastRotation;

    private float targetVolume;
    private float targetPitch;

    void Awake()
    {
        grabInteractable = GetComponent<XRGrabInteractable>();

        audioSource = GetComponent<AudioSource>();
        audioSource.loop = true;
        audioSource.playOnAwake = false;
        audioSource.volume = 0f;
        audioSource.pitch = 1f;

        lastPosition = transform.position;
        lastRotation = transform.rotation;
    }

    void Update()
    {
        if (!grabInteractable.isSelected) return;

        float dt = Time.deltaTime;
        if (dt <= 0f)
            return;

        Vector3 currentPosition = transform.position;
        Quaternion currentRotation = transform.rotation;

        float linearSpeed = Vector3.Distance(currentPosition, lastPosition) / dt;

        Quaternion deltaRotation = currentRotation * Quaternion.Inverse(lastRotation);
        deltaRotation.ToAngleAxis(out float angleDegrees, out Vector3 axis);

        if (angleDegrees > 180f)
            angleDegrees -= 360f;

        float angularSpeedRad = Mathf.Abs(angleDegrees) * Mathf.Deg2Rad / dt;

        float rotationalSpeed = angularSpeedRad * rotationRadius;

        float speed =
            linearSpeed * linearWeight +
            rotationalSpeed * angularWeight;

        if (speed > minSpeedToPlay)
        {
            if (!audioSource.isPlaying)
                audioSource.Play();

            float t = Mathf.InverseLerp(minSpeedToPlay, maxExpectedSpeed, speed);

            targetVolume = Mathf.Lerp(minVolume, maxVolume, t);
            targetPitch = Mathf.Lerp(minPitch, maxPitch, t);
        }
        else
        {
            targetVolume = 0f;
            targetPitch = minPitch;

            if (audioSource.isPlaying && audioSource.volume < 0.01f)
                audioSource.Stop();
        }

        audioSource.volume = Mathf.Lerp(
            audioSource.volume,
            targetVolume,
            Time.deltaTime * volumeSmooth
        );

        audioSource.pitch = Mathf.Lerp(
            audioSource.pitch,
            targetPitch,
            Time.deltaTime * pitchSmooth
        );

        lastPosition = currentPosition;
        lastRotation = currentRotation;
    }
}
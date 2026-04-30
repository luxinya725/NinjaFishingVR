using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class ReelAudio : MonoBehaviour
{
    public float currentAngularVelocity; // Set this from your reel logic

    [Header("Speed Range")]
    public float minSpeedToPlay = 0.05f;
    public float maxExpectedSpeed = 20f;

    [Header("Audio")]
    public float minVolume = 0f;
    public float maxVolume = 1f;
    public float minPitch = 0.8f;
    public float maxPitch = 1.5f;

    [Header("Smoothing")]
    public float volumeSmooth = 8f;
    public float pitchSmooth = 8f;

    private AudioSource audioSource;
    private float targetVolume;
    private float targetPitch;

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.loop = true;
        audioSource.playOnAwake = false;
        audioSource.volume = 0f;
        audioSource.pitch = 1f;
    }

    void Update()
    {
        float speed = Mathf.Abs(currentAngularVelocity);

        if (speed > minSpeedToPlay)
        {
            HapticManager.Instance.Play(HapticManager.HapticType.FishingRod_ReelTick, "right"); // TODO: Make sure correct hand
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

            // Optional: stop source when almost silent
            if (audioSource.isPlaying && audioSource.volume < 0.01f)
                audioSource.Stop();
        }

        audioSource.volume = Mathf.Lerp(audioSource.volume, targetVolume, Time.deltaTime * volumeSmooth);
        audioSource.pitch = Mathf.Lerp(audioSource.pitch, targetPitch, Time.deltaTime * pitchSmooth);
    }
}
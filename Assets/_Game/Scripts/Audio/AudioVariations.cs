using System.Linq;
using UnityEngine;

// Class to easily make a set of clips to randomly choose and vary their pitch / volume
[RequireComponent(typeof(AudioSource))]
public class AudioVariations : MonoBehaviour
{
    // [SerializeField] private AnimationCurve attenuation = AnimationCurve.EaseInOut(0, 1, 20, 0);
    // [SerializeField] private float maxDistance = 20f;
    [SerializeField] AudioClip[] audioClips;
    AudioSource source;

    [SerializeField] private Vector2 pitchRange = new(1f, 1f);
    [SerializeField] private Vector2 volumeRange = new(1f, 1f);
    [SerializeField] private float maxRelevantSpeed = 10f;

    [SerializeField] private AnimationCurve speedToVolume =
        AnimationCurve.EaseInOut(0f, 0.4f, 1f, 1f);

    public void Awake()
    {
        source = GetComponent<AudioSource>();
    }

    public void Play(float speed = 0f)
    {
        if (audioClips == null || audioClips.Length == 0)
            return;

        int index = Random.Range(0, audioClips.Length);

        float volume = Random.Range(volumeRange.x, volumeRange.y);

        if (speed > 0)
        {
            float normalizedSpeed = Mathf.Clamp01(speed / maxRelevantSpeed);
            volume *= speedToVolume.Evaluate(normalizedSpeed);
        }

        source.clip = audioClips[index];
        source.pitch = Random.Range(pitchRange.x, pitchRange.y);
        source.volume = volume;
        source.Play();
    }
}
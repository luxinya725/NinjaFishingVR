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

    public Vector2 pitchRange = new(1f, 1f);
    public Vector2 volumeRange = new(1f, 1f);

    public void Awake()
    {
        source = GetComponent<AudioSource>();
    }

    public void Play(float velocity_factor = 1f)
    {
        int rand_idx = Random.Range(0, audioClips.Count());
        source.clip = audioClips[rand_idx];
        source.pitch = Random.Range(pitchRange.x, pitchRange.y);
        source.volume = Random.Range(volumeRange.x, volumeRange.y) * velocity_factor;
        source.Play();
    }
}

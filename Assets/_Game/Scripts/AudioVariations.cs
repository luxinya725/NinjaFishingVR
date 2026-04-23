using System.Linq;
using UnityEngine;

// Class to easily make a set of clips to randomly choose and vary their pitch / volume
[RequireComponent(typeof(AudioSource))]
public class AudioVariations : MonoBehaviour
{
    // [SerializeField] private AnimationCurve attenuation = AnimationCurve.EaseInOut(0, 1, 20, 0);
    // [SerializeField] private float maxDistance = 20f;
    [SerializeField] AudioClip[] audio_clips;
    AudioSource source;

    public Vector2 pitch_range = new(1f, 1f);
    public Vector2 volume_range = new(1f, 1f);

    public void Awake()
    {
        source = GetComponent<AudioSource>();
    }

    public void Play(float velocity_factor = 1f)
    {
        int rand_idx = Random.Range(0, audio_clips.Count());
        source.clip = audio_clips[rand_idx];
        source.pitch = Random.Range(pitch_range.x, pitch_range.y);
        source.volume = Random.Range(volume_range.x, volume_range.y) * velocity_factor;
        source.Play();
    }
}

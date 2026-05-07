using UnityEngine;
using UnityEngine.Audio;

public class OneShotAudioManager : MonoBehaviour {
    public static OneShotAudioManager instance;

    [SerializeField] private AudioSource soundFXPrefab;
    [SerializeField] private AudioMixerGroup sfxGroup;
    [SerializeField] private int maxPolyphony = 2;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
    }

    public void PlayClip(SoundDefinition sound, Vector3 position, float volumeMultiplier = 1f)
    {
        if (transform.childCount >= maxPolyphony) { return; }
        // Spawn GameObject
        AudioSource source = Instantiate(soundFXPrefab, position, Quaternion.identity, transform);
        
        // Assign the AudioClip and volume
        source.clip = sound.clip;
        source.volume = sound.volume * volumeMultiplier;
        source.outputAudioMixerGroup = sfxGroup;

        // Play sound
        source.Play();

        // Destroy the clip
        Destroy(source.gameObject, sound.clip.length);
    }

    public void PlayVariation(AudioVariation variation, Vector3 position, float speed = 0f)
    {
        if (transform.childCount >= maxPolyphony) { return; }
        AudioSource source = Instantiate(soundFXPrefab, position, Quaternion.identity, transform);

        variation.Apply(source, speed);

        source.Play();
        source.outputAudioMixerGroup = sfxGroup;

        Destroy(source.gameObject, source.clip.length);
    }
}
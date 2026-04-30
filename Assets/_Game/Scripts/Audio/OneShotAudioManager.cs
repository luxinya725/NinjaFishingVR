using UnityEngine;

public class OneShotAudioManager : MonoBehaviour {
    public static OneShotAudioManager instance;

    [SerializeField] private AudioSource soundFXPrefab;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
    }

    public void PlayClip(SoundDefinition sound, Vector3 position)
    {
        // Spawn GameObject
        AudioSource source = Instantiate(soundFXPrefab, position, Quaternion.identity);
        
        // Assign the AudioClip and volume
        source.clip = sound.clip;
        source.volume = sound.volume;

        // Play sound
        source.Play();

        // Destroy the clip
        Destroy(source.gameObject, sound.clip.length);
    }

    public void PlayVariation(AudioVariation variation, Vector3 position, float speed = 0f)
    {
        AudioSource source = Instantiate(soundFXPrefab, position, Quaternion.identity);

        variation.Apply(source, speed);

        source.Play();

        Destroy(source.gameObject, source.clip.length);
    }
}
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

    public void PlayClip(AudioClip clip, Vector3 position, float volume = 1f)
    {
        // Spawn GameObject
        AudioSource source = Instantiate(soundFXPrefab, position, Quaternion.identity);
        
        // Assign the AudioClip and volume
        source.clip = clip;
        source.volume = volume;

        // Play sound
        source.Play();

        // Destroy the clip
        Destroy(source.gameObject, clip.length);
    }

    public void PlayVariation(AudioVariation variation, Vector3 position, float speed = 0f)
    {
        AudioSource source = Instantiate(soundFXPrefab, position, Quaternion.identity);

        variation.Apply(source, speed);

        source.Play();

        Destroy(source.gameObject, source.clip.length);
    }
}
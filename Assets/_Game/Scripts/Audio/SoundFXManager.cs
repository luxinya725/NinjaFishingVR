using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SoundFXManager : MonoBehaviour {
    public static SoundFXManager instance;

    [SerializeField] private AudioSource soundFXObject;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
    }

    public void PlaySoundFXClip(AudioClip audioClip, Transform spawnTransform, float volume)
    {
        // Spawn GameObject
        AudioSource audioSource = Instantiate(soundFXObject, spawnTransform.position, Quaternion.identity);
        
        // Assign the AudioClip and volume
        audioSource.clip = audioClip;
        audioSource.volume = volume;

        // Play sound
        audioSource.Play();

        // Get length of the clip
        float clipLength = audioSource.clip.length;

        // Destroy the clip
        Destroy(audioSource.gameObject, clipLength);
    }

}
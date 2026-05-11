using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

public class OneShotAudioManager : MonoBehaviour
{
    public static OneShotAudioManager instance;

    [SerializeField] private AudioSource soundFXPrefab;
    [SerializeField] private AudioMixerGroup sfxGroup;
    [SerializeField] private int maxPolyphony = 20;

    private Dictionary<string, int> polyphonyDict = new Dictionary<string, int>();

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void PlayClip(SoundDefinition sound, Vector3 position, float volumeMultiplier = 1f, string soundName = "default")
    {
        if (sound == null || sound.clip == null) return;
        if (!CanPlaySound(soundName)) return;

        AudioSource source = Instantiate(soundFXPrefab, position, Quaternion.identity, transform);

        source.clip = sound.clip;
        source.volume = sound.volume * volumeMultiplier;
        source.outputAudioMixerGroup = sfxGroup;

        source.Play();

        StartCoroutine(RemoveAfterClip(soundName, source.gameObject, sound.clip.length));
    }

    public void PlayVariation(AudioVariation variation, Vector3 position, float speed = 0f, string soundName = "default")
    {
        if (variation == null) return;
        if (!CanPlaySound(soundName)) return;

        AudioSource source = Instantiate(soundFXPrefab, position, Quaternion.identity, transform);

        variation.Apply(source, speed);

        if (source.clip == null)
        {
            DecreasePolyphony(soundName);
            Destroy(source.gameObject);
            return;
        }

        source.outputAudioMixerGroup = sfxGroup;
        source.Play();

        StartCoroutine(RemoveAfterClip(soundName, source.gameObject, source.clip.length));
    }

    private bool CanPlaySound(string soundName)
    {
        if (!polyphonyDict.ContainsKey(soundName))
        {
            polyphonyDict[soundName] = 0;
        }

        if (polyphonyDict[soundName] >= maxPolyphony)
        {
            return false;
        }

        polyphonyDict[soundName]++;
        return true;
    }

    private IEnumerator RemoveAfterClip(string soundName, GameObject sourceObject, float clipLength)
    {
        yield return new WaitForSeconds(clipLength);

        DecreasePolyphony(soundName);

        if (sourceObject != null)
        {
            Destroy(sourceObject);
        }
    }

    private void DecreasePolyphony(string soundName)
    {
        if (!polyphonyDict.ContainsKey(soundName)) return;

        polyphonyDict[soundName]--;

        if (polyphonyDict[soundName] <= 0)
        {
            polyphonyDict.Remove(soundName);
        }
    }
}
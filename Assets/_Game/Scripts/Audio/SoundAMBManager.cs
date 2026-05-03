using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

public class SoundAMBManager : MonoBehaviour
{
    [Header("Audio Clips")]
    [SerializeField] private SoundDefinition[] ambienceSounds;
    private readonly List<AudioSource> ambienceSources = new ();

    [SerializeField] private AudioMixerGroup ambientGroup;

    public float generalVolume = 1f;

    private void Start()
    {
        foreach (var sound in ambienceSounds)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();

            source.clip = sound.clip;
            source.loop = sound.loop;
            source.playOnAwake = false;
            source.volume = sound.volume * generalVolume;
            source.spatialBlend = 0f;
            source.outputAudioMixerGroup = ambientGroup;

            source.Play();

            ambienceSources.Add(source);
        }
    }

    private void OnValidate()
    {
        if (ambienceSounds == null) return;

        foreach (var sound in ambienceSounds)
        {
            // Only initialize brand-new elements
            if (!sound.initialized)
            {
                sound.volume = 0.3f;
                sound.loop = true;

                sound.initialized = true;
            }
        }

        // Live update (only affects AudioSources, not data)
        if (ambienceSources == null || ambienceSources.Count == 0)
            return;

        for (int i = 0; i < ambienceSounds.Length && i < ambienceSources.Count; i++)
        {
            ambienceSources[i].loop = ambienceSounds[i].loop;
            ambienceSources[i].volume = ambienceSounds[i].volume * generalVolume;
        }
    }
}
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SoundAMBManager : MonoBehaviour
{
    [Header("---------- Audio Clips ----------")]
    [SerializeField] AudioClip[] ambienceClips;
    private List<AudioSource> ambienceSources = new List<AudioSource>();

    public float general_volume = 1f;

    // private void Start()
    // {
    //     foreach (AudioClip clip in ambienceClips)
    //     {
    //         AudioSource source = gameObject.AddComponent<AudioSource>();

    //         source.clip = clip;
    //         source.loop = true;
    //         source.playOnAwake = false;
    //         source.volume = general_volume;
    //         source.spatialBlend = 0f;

    //         source.Play();

    //         ambienceSources.Add(source);
    //     }
    // }
}
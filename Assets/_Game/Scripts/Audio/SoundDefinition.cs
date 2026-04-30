using UnityEngine;

[System.Serializable]
public class SoundDefinition : MonoBehaviour
{
    public AudioClip clip;

    [Range(0f, 1f)]
    public float volume;
    public bool loop;

    [HideInInspector] public bool initialized;
}
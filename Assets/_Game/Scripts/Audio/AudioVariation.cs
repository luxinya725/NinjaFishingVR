using UnityEngine;

// Class to easily make a set of clips to randomly choose and vary their pitch / volume
[System.Serializable]
public class AudioVariation : MonoBehaviour
{
    public AudioClip[] audioClips;

    public Vector2 pitchRange = new(1f, 1f);
    public Vector2 volumeRange = new(1f, 1f);
    public float maxRelevantSpeed = 10f;
    public AnimationCurve speedToVolume =
        AnimationCurve.EaseInOut(0f, 0.4f, 1f, 1f);

    public void Apply(AudioSource source, float speed = 0f)
    {
        if (audioClips == null || audioClips.Length == 0)
            return;


        float volume = Random.Range(volumeRange.x, volumeRange.y);

        if (speed > 0)
        {
            float normalizedSpeed = Mathf.Clamp01(speed / maxRelevantSpeed);
            volume *= speedToVolume.Evaluate(normalizedSpeed);
        }

        int index = Random.Range(0, audioClips.Length);
        source.clip = audioClips[index];
        source.pitch = Random.Range(pitchRange.x, pitchRange.y);
        source.volume = volume;
    }
}
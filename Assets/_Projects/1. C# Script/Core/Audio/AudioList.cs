using UnityEngine;

[CreateAssetMenu(fileName = "AudioList", menuName = "Audio/AudioList")]
public class AudioList : ScriptableObject
{
    public string Id;
    public AudioClip Clip;

    [Header("Playback")]
    [Range(0f, 1f)] public float Volume = 1f;
    [Range(-3f, 3f)] public float Pitch = 1f;

    [Header("RANDOMNESS")]
    public bool RandomizePitch = true;
    public float MinPitch = 0.9f;
    public float MaxPitch = 1.1f;

    public bool RandomizeVolume = false;
    public float MinVolume = 0.8f;
    public float MaxVolume = 1f;
}
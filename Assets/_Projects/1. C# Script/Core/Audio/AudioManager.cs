using UnityEngine;
using UnityEngine.Audio;
using System.Collections;
using System.Collections.Generic;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("REFERENCES")]
    [SerializeField] private AudioMixer mixer;
    [SerializeField] private AudioLibrary library;
    [SerializeField] private MusicPlaylist playlist;

    [Header("MIXER PARAMS")]
    [SerializeField] private string masterParam = "MasterVolume";
    [SerializeField] private string bgmParam = "BGMVolume";
    [SerializeField] private string sfxParam = "SFXVolume";

    [Header("PLAYBACK")]
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioSource bgmSource;
    [SerializeField] private int sfxPoolSize = 10;

    private readonly List<AudioSource> sfxPool = new List<AudioSource>();
    private Coroutine bgmRoutine;
    private bool musicPlaying;

    void Awake(){
        if(Instance == null){
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitPool();
        }
        else Destroy(gameObject);
    }

    void InitPool(){
        if(sfxSource == null){
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.outputAudioMixerGroup = GetGroup(sfxParam);
        }
        if(bgmSource == null){
            bgmSource = gameObject.AddComponent<AudioSource>();
            bgmSource.outputAudioMixerGroup = GetGroup(bgmParam);
            bgmSource.loop = false;
        }

        for(int i = 0; i < sfxPoolSize; i++){
            AudioSource s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.outputAudioMixerGroup = GetGroup(sfxParam);
            sfxPool.Add(s);
        }
    }

    AudioMixerGroup GetGroup(string paramName){
        if(mixer == null) return null;
        AudioMixerGroup[] groups = mixer.FindMatchingGroups(paramName);
        return groups.Length > 0 ? groups[0] : null;
    }

    public void PlaySFX(string id){
        AudioList entry = library != null ? library.Get(id) : null;
        if(entry == null || entry.Clip == null) return;

        AudioSource source = GetFreeSource();
        source.clip = entry.Clip;
        source.pitch = entry.RandomizePitch
            ? Random.Range(entry.MinPitch, entry.MaxPitch)
            : entry.Pitch;
        source.volume = entry.RandomizeVolume
            ? Random.Range(entry.MinVolume, entry.MaxVolume)
            : entry.Volume;
        source.Play();
    }

    AudioSource GetFreeSource(){
        foreach(var s in sfxPool){
            if(!s.isPlaying) return s;
        }
        AudioSource fallback = gameObject.AddComponent<AudioSource>();
        fallback.playOnAwake = false;
        fallback.outputAudioMixerGroup = GetGroup(sfxParam);
        sfxPool.Add(fallback);
        return fallback;
    }

    public void PlayMusic(){
        if(musicPlaying) return;
        musicPlaying = true;
        bgmRoutine = StartCoroutine(MusicLoop());
    }

    public void StopMusic(){
        musicPlaying = false;
        if(bgmRoutine != null) StopCoroutine(bgmRoutine);
        bgmRoutine = null;
        if(bgmSource != null) bgmSource.Stop();
    }

    IEnumerator MusicLoop(){
        while(musicPlaying){
            AudioClip clip = playlist != null ? playlist.GetNext() : null;
            if(clip == null){
                yield return new WaitForSeconds(1f);
                continue;
            }

            bgmSource.clip = clip;
            bgmSource.Play();

            while(bgmSource.isPlaying && musicPlaying){
                yield return null;
            }

            if(!musicPlaying) break;
        }
    }

    public void SetMasterVolume(float value) => SetMixerVolume(masterParam, value);
    public void SetBGMVolume(float value) => SetMixerVolume(bgmParam, value);
    public void SetSFXVolume(float value) => SetMixerVolume(sfxParam, value);
    void SetMixerVolume(string param, float linear){
        if(mixer == null || string.IsNullOrEmpty(param)) return;
        linear = Mathf.Clamp(linear, 0.0001f, 1f);
        float db = Mathf.Log10(linear) * 20f;
        mixer.SetFloat(param, db);
    }
}
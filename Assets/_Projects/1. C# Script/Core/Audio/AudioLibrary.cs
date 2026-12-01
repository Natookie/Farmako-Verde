using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "AudioLibrary", menuName = "Audio/AudioLibrary")]
public class AudioLibrary : ScriptableObject
{
    [SerializeField] private List<AudioList> clips = new List<AudioList>();

    private Dictionary<string, AudioList> lookup;

    void OnEnable(){
        lookup = new Dictionary<string, AudioList>();
        foreach(var c in clips){
            if(c == null || string.IsNullOrEmpty(c.Id)) continue;
            if(!lookup.ContainsKey(c.Id)) lookup.Add(c.Id, c);
        }
    }

    public AudioList Get(string id){
        if(lookup == null) OnEnable();
        if(string.IsNullOrEmpty(id)) return null;
        lookup.TryGetValue(id, out var clip);
        return clip;
    }

    public IReadOnlyList<AudioList> Clips => clips;
}
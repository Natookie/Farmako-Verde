using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "MusicPlaylist", menuName = "Audio/MusicPlaylist")]
public class MusicPlaylist : ScriptableObject
{
    [SerializeField] private List<AudioClip> tracks = new List<AudioClip>();
    [SerializeField] private int recentHistorySize = 2;

    private readonly List<int> recentIndices = new List<int>();
    private int lastIndex = -1;

    public IReadOnlyList<AudioClip> Tracks => tracks;

    public AudioClip GetNext(){
        if(tracks == null || tracks.Count == 0) return null;
        if(tracks.Count == 1) return tracks[0];

        int attempts = 0;
        int index;
        do{
            index = Random.Range(0, tracks.Count);
            attempts++;
        } while(IsRecentlyPlayed(index) && attempts < 100);

        lastIndex = index;
        recentIndices.Add(index);
        while(recentIndices.Count > recentHistorySize) recentIndices.RemoveAt(0);

        return tracks[index];
    }

    bool IsRecentlyPlayed(int index){
        return recentIndices.Contains(index);
    }

    public void ResetHistory(){
        recentIndices.Clear();
        lastIndex = -1;
    }
}
using System.Collections.Generic;
using UnityEngine;

public class QuestManager : MonoBehaviour
{
    public static QuestManager Instance { get; private set; }

    private readonly HashSet<string> active = new HashSet<string>();
    private readonly HashSet<string> completed = new HashSet<string>();

    public System.Action<string> OnQuestStarted;
    public System.Action<string> OnQuestCompleted;

    void Awake(){
        if(Instance == null) Instance = this;
        else{
            Destroy(gameObject);
            return;
        }
    }

    public bool IsActive(string id) => !string.IsNullOrEmpty(id) && active.Contains(id);
    public bool IsCompleted(string id) => !string.IsNullOrEmpty(id) && completed.Contains(id);

    public void StartQuest(string id){
        if(string.IsNullOrEmpty(id)) return;
        if(active.Contains(id) || completed.Contains(id)) return;

        active.Add(id);
        OnQuestStarted?.Invoke(id);

        if(MarkerManager.Instance != null)
            MarkerManager.Instance.AddMarker(id);
    }

    public void CompleteQuest(string id){
        if(string.IsNullOrEmpty(id)) return;
        if(!active.Contains(id)) return;

        active.Remove(id);
        completed.Add(id);
        OnQuestCompleted?.Invoke(id);

        if(MarkerManager.Instance != null)
            MarkerManager.Instance.RemoveMarker(id);
    }

    public List<string> SnapshotActive() => new List<string>(active);
    public List<string> SnapshotCompleted() => new List<string>(completed);

    public void Restore(List<string> activeIds, List<string> completedIds){
        active.Clear();
        completed.Clear();

        if(activeIds != null)
            foreach(string id in activeIds)
                if(!string.IsNullOrEmpty(id)) active.Add(id);

        if(completedIds != null)
            foreach(string id in completedIds)
                if(!string.IsNullOrEmpty(id)) completed.Add(id);

        if(MarkerManager.Instance != null){
            foreach(string id in active)
                MarkerManager.Instance.AddMarker(id);
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics(){
        if(Instance != null) Instance = null;
    }
}
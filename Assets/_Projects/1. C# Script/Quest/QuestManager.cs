using System.Collections.Generic;
using UnityEngine;

public class QuestManager : MonoBehaviour
{
    public static QuestManager Instance { get; private set; }

    [Header("DEFINITIONS")]
    [SerializeField] private QuestDefinition[] definitions;

    private readonly Dictionary<string, QuestDefinition> definitionById = new Dictionary<string, QuestDefinition>();
    private readonly HashSet<string> active = new HashSet<string>();
    private readonly HashSet<string> completed = new HashSet<string>();
    private readonly Dictionary<string, int> progress = new Dictionary<string, int>();

    public System.Action<string> OnQuestStarted;
    public System.Action<string> OnQuestCompleted;
    public System.Action<string> OnQuestProgressChanged;

    void Awake(){
        if(Instance == null) Instance = this;
        else{
            Destroy(gameObject);
            return;
        }

        if(definitions != null){
            for(int i = 0; i < definitions.Length; i++){
                QuestDefinition def = definitions[i];
                if(def == null || string.IsNullOrEmpty(def.questId)) continue;
                definitionById[def.questId] = def;
            }
        }
    }

    public QuestDefinition GetDefinition(string questId){
        if(string.IsNullOrEmpty(questId)) return null;
        return definitionById.TryGetValue(questId, out QuestDefinition def) ? def : null;
    }

    public bool IsActive(string id) => !string.IsNullOrEmpty(id) && active.Contains(id);
    public bool IsCompleted(string id) => !string.IsNullOrEmpty(id) && completed.Contains(id);

    public int GetProgress(string id){
        if(string.IsNullOrEmpty(id)) return 0;
        return progress.TryGetValue(id, out int p) ? p : 0;
    }

    public void StartQuest(string id){
        if(string.IsNullOrEmpty(id)) return;
        if(active.Contains(id) || completed.Contains(id)) return;

        active.Add(id);
        progress[id] = 0;

        OnQuestStarted?.Invoke(id);

        QuestDefinition def = GetDefinition(id);
        if(def != null && def.displayMode == QuestDisplayMode.Marker && MarkerManager.Instance != null)
            MarkerManager.Instance.AddMarker(id);
    }

    public void CompleteQuest(string id){
        if(string.IsNullOrEmpty(id)) return;
        if(!active.Contains(id)) return;

        active.Remove(id);
        completed.Add(id);

        OnQuestCompleted?.Invoke(id);

        QuestDefinition def = GetDefinition(id);
        if(def != null && def.displayMode == QuestDisplayMode.Marker && MarkerManager.Instance != null)
            MarkerManager.Instance.RemoveMarker(id);
    }

    public void SetProgress(string id, int value){
        if(string.IsNullOrEmpty(id)) return;
        if(!active.Contains(id)) return;

        QuestDefinition def = GetDefinition(id);
        int clamped = def != null ? Mathf.Clamp(value, 0, Mathf.Max(1, def.targetCount)) : value;

        int prev = GetProgress(id);
        if(prev == clamped) return;

        progress[id] = clamped;
        OnQuestProgressChanged?.Invoke(id);

        if(def != null && def.targetCount > 0 && clamped >= def.targetCount)
            CompleteQuest(id);
    }

    public void AddProgress(string id, int delta) => SetProgress(id, GetProgress(id) + delta);

    public IEnumerable<string> ActiveQuests => active;

    public string GetPrimaryQuestId(){
        foreach(string id in active) return id;
        return null;
    }

    public List<string> SnapshotActive() => new List<string>(active);
    public List<string> SnapshotCompleted() => new List<string>(completed);

    public void Restore(List<string> activeIds, List<string> completedIds){
        active.Clear();
        completed.Clear();
        progress.Clear();

        if(activeIds != null)
            foreach(string id in activeIds)
                if(!string.IsNullOrEmpty(id)){
                    active.Add(id);
                    progress[id] = 0;
                }

        if(completedIds != null)
            foreach(string id in completedIds)
                if(!string.IsNullOrEmpty(id)) completed.Add(id);

        if(MarkerManager.Instance != null){
            foreach(string id in active){
                QuestDefinition def = GetDefinition(id);
                if(def != null && def.displayMode == QuestDisplayMode.Marker)
                    MarkerManager.Instance.AddMarker(id);
            }
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics(){
        if(Instance != null) Instance = null;
    }
}
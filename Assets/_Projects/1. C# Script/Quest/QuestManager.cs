using System.Collections.Generic;
using UnityEngine;
using NaughtyAttributes;

public class QuestInstance
{
    public string questId;
    public QuestDefinition definition;
    public int[] objectiveProgress;

    public bool IsComplete {
        get {
            if(definition == null || definition.objectives == null) return false;
            for(int i = 0; i < definition.objectives.Count; i++){
                QuestObjective obj = definition.objectives[i];
                if(obj == null) continue;
                if(!obj.IsComplete(objectiveProgress[i])) return false;
            }
            return true;
        }
    }
}

public class QuestManager : MonoBehaviour
{
    public static QuestManager Instance { get; private set; }

    [Header("DEFINITIONS")]
    [SerializeField] private QuestDefinition[] definitions;

    [Header("AUTO START ON NEW GAME")]
    [SerializeField] private QuestDefinition[] autoStartQuests;

    private readonly Dictionary<string, QuestDefinition> definitionById = new Dictionary<string, QuestDefinition>();
    private readonly Dictionary<string, QuestInstance> active = new Dictionary<string, QuestInstance>();
    private readonly List<string> activeOrder = new List<string>();
    private readonly HashSet<string> completed = new HashSet<string>();

    public System.Action<string> OnQuestStarted;
    public System.Action<string> OnQuestCompleted;
    public System.Action<string, int> OnObjectiveProgress;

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

    void OnValidate(){
        if(definitions == null) return;

        HashSet<string> seen = new HashSet<string>();
        for(int i = 0; i < definitions.Length; i++){
            QuestDefinition def = definitions[i];
            if(def == null){
                Debug.LogWarning($"[QuestManager] definitions[{i}] is null.", this);
                continue;
            }
            if(string.IsNullOrEmpty(def.questId)){
                Debug.LogWarning($"[QuestManager] definitions[{i}] '{def.name}' has an empty questId.", def);
                continue;
            }
            if(!seen.Add(def.questId))
                Debug.LogWarning($"[QuestManager] duplicate questId '{def.questId}' in definitions.", this);
        }
    }

    void OnEnable() => QuestEvents.OnQuestEvent += HandleQuestEvent;
    void OnDisable() => QuestEvents.OnQuestEvent -= HandleQuestEvent;

    public void StartAutoQuests(){
        if(autoStartQuests == null) return;

        for(int i = 0; i < autoStartQuests.Length; i++){
            QuestDefinition def = autoStartQuests[i];
            if(def == null || string.IsNullOrEmpty(def.questId)) continue;
            if(IsCompleted(def.questId)) continue;
            if(IsActive(def.questId)) continue;
            StartQuest(def.questId);
        }
    }

    public QuestDefinition GetDefinition(string questId){
        if(string.IsNullOrEmpty(questId)) return null;
        return definitionById.TryGetValue(questId, out QuestDefinition def) ? def : null;
    }

    public bool IsActive(string id) => !string.IsNullOrEmpty(id) && active.ContainsKey(id);
    public bool IsCompleted(string id) => !string.IsNullOrEmpty(id) && completed.Contains(id);

    public QuestInstance GetActiveQuest(string id){
        if(string.IsNullOrEmpty(id)) return null;
        return active.TryGetValue(id, out QuestInstance inst) ? inst : null;
    }

    public bool CanStart(string id){
        if(string.IsNullOrEmpty(id)) return false;
        if(active.ContainsKey(id) || completed.Contains(id)) return false;

        QuestDefinition def = GetDefinition(id);
        if(def == null){
            Debug.LogWarning($"[QuestManager] CanStart: no definition for quest '{id}' — is it in the definitions array?", this);
            return false;
        }

        if(def.prerequisites != null){
            for(int i = 0; i < def.prerequisites.Count; i++){
                QuestCondition cond = def.prerequisites[i];
                if(cond == null) continue;
                if(!cond.IsMet(id)) return false;
            }
        }

        return true;
    }

    public bool StartQuest(string id){
        if(!CanStart(id)) return false;

        QuestDefinition def = GetDefinition(id);
        if(def == null) return false;

        QuestInstance inst = new QuestInstance{
            questId = id,
            definition = def,
            objectiveProgress = new int[def.objectives != null ? def.objectives.Count : 0]
        };

        if(def.objectives != null){
            for(int i = 0; i < def.objectives.Count; i++){
                QuestObjective obj = def.objectives[i];
                if(obj == null) continue;
                int init = obj.GetInitialProgress();
                inst.objectiveProgress[i] = Mathf.Clamp(init, 0, Mathf.Max(1, obj.TargetCount));
            }
        }

        active[id] = inst;
        activeOrder.Add(id);

        OnQuestStarted?.Invoke(id);

        if(def.onStartEffects != null)
            for(int i = 0; i < def.onStartEffects.Count; i++)
                def.onStartEffects[i]?.Execute(id, false);

        if(def.MarkerEffect != null)
            def.MarkerEffect.Execute(id, false);

        CheckCompletion(inst);

        return true;
    }

    public void CompleteQuest(string id){
        if(string.IsNullOrEmpty(id)) return;
        if(!active.ContainsKey(id)) return;

        QuestInstance inst = active[id];
        active.Remove(id);
        activeOrder.Remove(id);
        completed.Add(id);

        OnQuestCompleted?.Invoke(id);

        QuestDefinition def = inst.definition;
        if(def != null){
            if(def.onCompleteEffects != null)
                for(int i = 0; i < def.onCompleteEffects.Count; i++)
                    def.onCompleteEffects[i]?.Execute(id, true);

            if(def.MarkerEffect != null)
                def.MarkerEffect.Execute(id, true);

            StartChainedQuests(def);
        }
    }

    void StartChainedQuests(QuestDefinition def){
        if(def == null || def.OnCompleteStartQuests == null) return;

        for(int i = 0; i < def.OnCompleteStartQuests.Count; i++){
            QuestDefinition next = def.OnCompleteStartQuests[i];
            if(next == null) continue;
            StartQuest(next.questId);
        }
    }

    public void AddObjectiveProgress(string questId, int objectiveIndex, int amount = 1){
        if(string.IsNullOrEmpty(questId)) return;
        if(!active.TryGetValue(questId, out QuestInstance inst)) return;

        QuestDefinition def = inst.definition;
        if(def == null || def.objectives == null) return;
        if(objectiveIndex < 0 || objectiveIndex >= def.objectives.Count) return;

        QuestObjective obj = def.objectives[objectiveIndex];
        if(obj == null) return;

        int target = Mathf.Max(1, obj.TargetCount);
        int before = inst.objectiveProgress[objectiveIndex];
        int after = Mathf.Clamp(before + amount, 0, target);
        if(after == before) return;

        inst.objectiveProgress[objectiveIndex] = after;
        OnObjectiveProgress?.Invoke(questId, objectiveIndex);

        CheckCompletion(inst);
    }

    void HandleQuestEvent(QuestEvent evt){
        if(active.Count == 0) return;

        List<QuestInstance> instances = new List<QuestInstance>(active.Values);
        for(int i = 0; i < instances.Count; i++){
            QuestInstance inst = instances[i];
            QuestDefinition def = inst.definition;
            if(def == null || def.objectives == null) continue;

            for(int o = 0; o < def.objectives.Count; o++){
                QuestObjective obj = def.objectives[o];
                if(obj == null) continue;
                if(obj.IsComplete(inst.objectiveProgress[o])) continue;
                if(!obj.Matches(evt)) continue;

                AddObjectiveProgress(inst.questId, o, Mathf.Max(1, evt.amount));
            }
        }
    }

    void CheckCompletion(QuestInstance inst){
        if(inst == null) return;
        if(inst.IsComplete) CompleteQuest(inst.questId);
    }

    public IEnumerable<string> ActiveQuests => activeOrder;

    public string GetPrimaryQuestId(){
        for(int i = 0; i < activeOrder.Count; i++)
            if(active.ContainsKey(activeOrder[i])) return activeOrder[i];
        return null;
    }

    public QuestInstance GetPrimaryQuest(){
        string id = GetPrimaryQuestId();
        return string.IsNullOrEmpty(id) ? null : active[id];
    }

    public List<string> SnapshotActive() => new List<string>(activeOrder);
    public List<string> SnapshotCompleted() => new List<string>(completed);

    public List<QuestProgressSave> SnapshotActiveProgress(){
        List<QuestProgressSave> list = new List<QuestProgressSave>(activeOrder.Count);
        for(int i = 0; i < activeOrder.Count; i++){
            string id = activeOrder[i];
            if(!active.TryGetValue(id, out QuestInstance inst)) continue;
            list.Add(new QuestProgressSave{
                questId = id,
                objectiveProgress = inst.objectiveProgress != null ? (int[])inst.objectiveProgress.Clone() : new int[0]
            });
        }
        return list;
    }

    public void Restore(List<string> activeIds, List<string> completedIds){
        Restore(activeIds, completedIds, null);
    }

    public void Restore(List<string> activeIds, List<string> completedIds, List<QuestProgressSave> progressSaves){
        active.Clear();
        activeOrder.Clear();
        completed.Clear();

        Dictionary<string, int[]> progressById = new Dictionary<string, int[]>();
        if(progressSaves != null)
            for(int i = 0; i < progressSaves.Count; i++){
                QuestProgressSave p = progressSaves[i];
                if(p == null || string.IsNullOrEmpty(p.questId)) continue;
                progressById[p.questId] = p.objectiveProgress;
            }

        if(completedIds != null)
            foreach(string id in completedIds)
                if(!string.IsNullOrEmpty(id)) completed.Add(id);

        if(activeIds != null){
            foreach(string id in activeIds){
                if(string.IsNullOrEmpty(id)) continue;
                if(completed.Contains(id)) continue;

                QuestDefinition def = GetDefinition(id);
                if(def == null) continue;

                int count = def.objectives != null ? def.objectives.Count : 0;
                int[] progress = new int[count];
                if(progressById.TryGetValue(id, out int[] saved) && saved != null){
                    for(int i = 0; i < count && i < saved.Length; i++)
                        progress[i] = saved[i];
                }

                QuestInstance inst = new QuestInstance{
                    questId = id,
                    definition = def,
                    objectiveProgress = progress
                };

                active[id] = inst;
                activeOrder.Add(id);
            }
        }

        foreach(QuestInstance inst in active.Values){
            QuestDefinition def = inst.definition;
            if(def == null) continue;

            if(def.onStartEffects != null)
                for(int i = 0; i < def.onStartEffects.Count; i++)
                    def.onStartEffects[i]?.Execute(inst.questId, false);

            if(def.MarkerEffect != null)
                def.MarkerEffect.Execute(inst.questId, false);
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics(){
        if(Instance != null) Instance = null;
    }

    #region EDITOR TOOLS
    [Button("REFRESH DEFINITIONS", EButtonEnableMode.Editor)]
    void RefreshDefinitionsEditor(){
        string[] guids = UnityEditor.AssetDatabase.FindAssets("t:QuestDefinition");
        List<QuestDefinition> defs = new List<QuestDefinition>(guids.Length);

        for(int i = 0; i < guids.Length; i++){
            string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[i]);
            QuestDefinition def = UnityEditor.AssetDatabase.LoadAssetAtPath<QuestDefinition>(path);
            if(def == null) continue;
            defs.Add(def);
        }

        definitions = defs.ToArray();

        UnityEditor.EditorUtility.SetDirty(this);
        if(gameObject.scene.IsValid())
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
    }
    #endregion

    #region DEBUG
    [Button("Debug: Clear Active Quests", EButtonEnableMode.Playmode)]
    public void DebugClearActive() => ClearActiveQuests();

    [Button("Debug: Clear Completed Quests", EButtonEnableMode.Playmode)]
    public void DebugClearCompleted() => ClearCompletedQuests();

    [Button("Debug: Clear All Quests", EButtonEnableMode.Playmode)]
    public void DebugClearAll() => ClearAllQuests();

    public void ClearActiveQuests(){
        string[] ids = new string[activeOrder.Count];
        activeOrder.CopyTo(ids);

        for(int i = 0; i < ids.Length; i++){
            if(!active.TryGetValue(ids[i], out QuestInstance inst)) continue;
            QuestDefinition def = inst.definition;
            if(def == null) continue;

            if(def.onCompleteEffects != null)
                for(int e = 0; e < def.onCompleteEffects.Count; e++)
                    def.onCompleteEffects[e]?.Execute(ids[i], true);

            if(def.MarkerEffect != null)
                def.MarkerEffect.Execute(ids[i], true);
        }

        active.Clear();
        activeOrder.Clear();

        for(int i = 0; i < ids.Length; i++)
            OnQuestCompleted?.Invoke(ids[i]);
    }

    public void ClearCompletedQuests(){
        completed.Clear();
    }

    public void ClearAllQuests(){
        ClearActiveQuests();
        ClearCompletedQuests();
    }

    public bool DebugCompleteQuest(string questId){
        if(string.IsNullOrEmpty(questId)) return false;
        if(!active.ContainsKey(questId)) return false;
        CompleteQuest(questId);
        return true;
    }

    public bool DebugRemoveQuest(string questId){
        if(string.IsNullOrEmpty(questId)) return false;

        bool wasActive = active.Remove(questId);
        activeOrder.Remove(questId);
        bool wasCompleted = completed.Remove(questId);

        if(wasActive){
            QuestDefinition def = GetDefinition(questId);
            if(def != null){
                if(def.onCompleteEffects != null)
                    for(int e = 0; e < def.onCompleteEffects.Count; e++)
                        def.onCompleteEffects[e]?.Execute(questId, true);

                if(def.MarkerEffect != null)
                    def.MarkerEffect.Execute(questId, true);
            }
            OnQuestCompleted?.Invoke(questId);
        }

        return wasActive || wasCompleted;
    }
    #endregion
}
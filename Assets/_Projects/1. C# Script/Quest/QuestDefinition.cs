using UnityEngine;
using System.Collections.Generic;
using NaughtyAttributes;

[CreateAssetMenu(fileName = "Quest Definition", menuName = "Quest/Quest Definition")]
public class QuestDefinition : DialogueAction
{
    [Header("IDENTITY")]
    public string questId;
    public string title;
    [TextArea(2, 4)] public string description;

    [Header("MARKER")]
    [SerializeField] private MarkerEffect markerEffect;

    [Header("OBJECTIVES")]
    public List<QuestObjective> objectives = new List<QuestObjective>();

    [Header("PREREQUISITES")]
    public List<QuestCondition> prerequisites = new List<QuestCondition>();

    [Header("EFFECTS")]
    public List<QuestEffect> onStartEffects = new List<QuestEffect>();
    public List<QuestEffect> onCompleteEffects = new List<QuestEffect>();

    [Header("CHAIN")]
    [SerializeField] private List<QuestDefinition> onCompleteStartQuests = new List<QuestDefinition>();

    public MarkerEffect MarkerEffect => markerEffect;
    public List<QuestDefinition> OnCompleteStartQuests => onCompleteStartQuests;

    [Button("Sync ID to asset name")]
    void SyncIdToName(){
        questId = name;
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
#endif
    }

    public override void Execute(){
        if(string.IsNullOrEmpty(questId)) return;
        if(QuestManager.Instance == null) return;
        QuestManager.Instance.StartQuest(questId);
    }
}
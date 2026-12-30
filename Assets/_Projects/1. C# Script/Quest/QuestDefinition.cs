using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "Quest Definition", menuName = "Quest/Quest Definition")]
public class QuestDefinition : DialogueAction
{
    [Header("IDENTITY")]
    public string questId;
    public string title;
    [TextArea(2, 4)] public string description;

    [Header("OBJECTIVES")]
    public List<QuestObjective> objectives = new List<QuestObjective>();

    [Header("PREREQUISITES")]
    public List<QuestCondition> prerequisites = new List<QuestCondition>();

    [Header("EFFECTS")]
    public List<QuestEffect> onStartEffects = new List<QuestEffect>();
    public List<QuestEffect> onCompleteEffects = new List<QuestEffect>();

    public override void Execute(){
        if(string.IsNullOrEmpty(questId)) return;
        if(QuestManager.Instance == null) return;
        QuestManager.Instance.StartQuest(questId);
    }
}
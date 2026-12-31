using UnityEngine;

[CreateAssetMenu(fileName = "Cond_QuestCompleted", menuName = "Dialogue/Conditions/Quest Completed")]
public class CondQuestCompleted : DialogueCondition
{
    [SerializeField] private QuestDefinition quest;

    public override bool IsMet(){
        if(quest == null) return false;
        if(QuestManager.Instance == null) return false;
        return QuestManager.Instance.IsCompleted(quest.questId);
    }
}
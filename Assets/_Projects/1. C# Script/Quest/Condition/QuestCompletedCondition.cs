using UnityEngine;

[CreateAssetMenu(fileName = "Quest Completed Condition", menuName = "Quest/Conditions/Quest Completed")]
public class QuestCompletedCondition : QuestCondition
{
    [SerializeField] private string requiredQuestId;

    public override bool IsMet(string questId){
        if(QuestManager.Instance == null) return false;
        if(string.IsNullOrEmpty(requiredQuestId)) return true;
        return QuestManager.Instance.IsCompleted(requiredQuestId);
    }
}
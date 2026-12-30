using UnityEngine;

[CreateAssetMenu(fileName = "Start Quest Effect", menuName = "Quest/Effects/Start Quest")]
public class StartQuestEffect : QuestEffect
{
    [SerializeField] private QuestDefinition quest;

    public override void Execute(string questId){
        if(quest == null) return;
        if(QuestManager.Instance == null) return;
        QuestManager.Instance.StartQuest(quest.questId);
    }
}
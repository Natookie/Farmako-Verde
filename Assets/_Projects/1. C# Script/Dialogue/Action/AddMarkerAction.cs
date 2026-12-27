using UnityEngine;

[CreateAssetMenu(menuName = "Dialogue/Actions/Add Marker")]
public class AddMarkerAction : DialogueAction
{
    public string questId;
    public override void Execute(){
        if(QuestManager.Instance == null) return;
        QuestManager.Instance.StartQuest(questId);
    }
}
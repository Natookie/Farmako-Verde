using UnityEngine;

[CreateAssetMenu(menuName = "Dialogue/Actions/Remove Marker")]
public class RemoveMarkerAction : DialogueAction
{
    public string markerId;

    public override void Execute(){
        if(QuestManager.Instance == null) return;
        QuestManager.Instance.CompleteQuest(markerId);
    }
}
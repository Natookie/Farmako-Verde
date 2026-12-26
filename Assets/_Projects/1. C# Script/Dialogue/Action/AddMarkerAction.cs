using UnityEngine;

[CreateAssetMenu(menuName = "Dialogue/Actions/Add Marker")]
public class AddMarkerAction : DialogueAction
{
    public string markerId;

    public override void Execute(){
        if(QuestManager.Instance == null){
            Debug.LogWarning("AddMarkerAction: no QuestManager in scene.");
            return;
        }

        QuestManager.Instance.StartQuest(markerId);
    }
}
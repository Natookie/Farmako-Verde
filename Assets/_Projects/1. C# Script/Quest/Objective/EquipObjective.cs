using UnityEngine;
using NaughtyAttributes;

[CreateAssetMenu(fileName = "Equip Objective", menuName = "Quest/Objectives/Equip")]
public class EquipObjective : QuestObjective
{
    [SerializeField] private ItemData targetItem;
    [SerializeField, Min(1)] private int targetCount = 1;
    [SerializeField] private string completionFormat = "{0}/{1}";

    public ItemData TargetItem => targetItem;
    public override int TargetCount => targetCount;

    public override bool Matches(QuestEvent evt){
        if(evt.type != QuestEventType.Equipped) return false;
        if(targetItem == null) return true;
        return evt.item == targetItem;
    }

    public override int GetInitialProgress(){
        if(targetItem == null) return 0;
        if(Hotbar.Instance == null) return 0;
        return Hotbar.Instance.IsItemInUse(targetItem) ? 1 : 0;
    }

    public override string GetProgressDisplay(int progress){
        return string.Format(completionFormat, progress, targetCount);
    }
}
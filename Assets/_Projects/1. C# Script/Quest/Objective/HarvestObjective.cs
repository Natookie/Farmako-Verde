using UnityEngine;
using NaughtyAttributes;

[CreateAssetMenu(fileName = "Harvest Objective", menuName = "Quest/Objectives/Harvest")]
public class HarvestObjective : QuestObjective
{
    [SerializeField] private ItemData targetItem;
    [SerializeField, Min(1)] private int targetCount = 1;
    [SerializeField] private string completionFormat = "{0}/{1}";

    public ItemData TargetItem => targetItem;
    public override int TargetCount => targetCount;

    public override bool Matches(QuestEvent evt){
        if(evt.type != QuestEventType.Harvested) return false;
        if(targetItem == null) return true;
        return evt.item == targetItem;
    }

    public override string GetProgressDisplay(int progress) => string.Format(completionFormat, progress, targetCount);
}
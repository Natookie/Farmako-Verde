using UnityEngine;
using NaughtyAttributes;

[CreateAssetMenu(fileName = "Plant Objective", menuName = "Quest/Objectives/Plant")]
public class PlantObjective : QuestObjective
{
    [SerializeField] private ItemData targetSeed;
    [SerializeField, Min(1)] private int targetCount = 1;
    [SerializeField] private string completionFormat = "{0}/{1}";

    public ItemData TargetSeed => targetSeed;
    public override int TargetCount => targetCount;

    public override bool Matches(QuestEvent evt){
        if(evt.type != QuestEventType.Planted) return false;
        if(targetSeed == null) return true;
        return evt.item == targetSeed;
    }

    public override string GetProgressDisplay(int progress){
        return string.Format(completionFormat, progress, targetCount);
    }
}
using UnityEngine;
using NaughtyAttributes;

[CreateAssetMenu(fileName = "Plant Objective", menuName = "Quest/Objectives/Plant")]
public class PlantObjective : QuestObjective
{
    [SerializeField] private string seedItemName;
    [SerializeField, Min(1)] private int targetCount = 1;
    [SerializeField] private string completionFormat = "{0}/{1}";

    public string SeedItemName => seedItemName;
    public override int TargetCount => targetCount;

    public override bool Matches(QuestEvent evt){
        if(evt.type != QuestEventType.Planted) return false;
        if(string.IsNullOrEmpty(seedItemName)) return true;
        return string.Equals(evt.key, seedItemName);
    }

    public override string GetProgressDisplay(int progress){
        return string.Format(completionFormat, progress, targetCount);
    }
}
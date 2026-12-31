using UnityEngine;
using NaughtyAttributes;

[CreateAssetMenu(fileName = "Go To Objective", menuName = "Quest/Objectives/Go To")]
public class GoToObjective : QuestObjective
{
    [SerializeField] private string targetAreaId;
    [SerializeField, Min(1)] private int targetCount = 1;
    [SerializeField] private string completionFormat = "{0}/{1}";

    public string TargetAreaId => targetAreaId;
    public override int TargetCount => targetCount;

    public override bool Matches(QuestEvent evt){
        if(evt.type != QuestEventType.EnteredArea) return false;
        if(string.IsNullOrEmpty(targetAreaId)) return true;
        return string.Equals(evt.key, targetAreaId);
    }

    public override int GetInitialProgress(){
        GoToAreaTrigger trigger = GoToAreaTrigger.Find(targetAreaId);
        return trigger != null && trigger.PlayerInside ? 1 : 0;
    }

    public override string GetProgressDisplay(int progress){
        return string.Format(completionFormat, progress, targetCount);
    }
}
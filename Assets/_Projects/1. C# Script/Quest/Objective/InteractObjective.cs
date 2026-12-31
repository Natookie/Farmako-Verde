using UnityEngine;
using NaughtyAttributes;

[CreateAssetMenu(fileName = "Interact Objective", menuName = "Quest/Objectives/Interact")]
public class InteractObjective : QuestObjective
{
    [SerializeField] private string targetId;
    [SerializeField, Min(1)] private int targetCount = 1;
    [SerializeField] private string completionFormat = "{0}/{1}";

    public string TargetId => targetId;
    public override int TargetCount => targetCount;

    public override bool Matches(QuestEvent evt){
        if(evt.type != QuestEventType.Interacted) return false;
        if(string.IsNullOrEmpty(targetId)) return true;
        return string.Equals(evt.key, targetId);
    }

    public override string GetProgressDisplay(int progress) => string.Format(completionFormat, progress, targetCount);
}
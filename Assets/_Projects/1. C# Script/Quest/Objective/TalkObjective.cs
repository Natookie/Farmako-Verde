using UnityEngine;
using NaughtyAttributes;

[CreateAssetMenu(fileName = "Talk Objective", menuName = "Quest/Objectives/Talk")]
public class TalkObjective : QuestObjective
{
    [SerializeField] private Speaker targetSpeaker;
    [SerializeField, Min(1)] private int targetCount = 1;
    [SerializeField] private string completionFormat = "{0}/{1}";

    public Speaker TargetSpeaker => targetSpeaker;
    public override int TargetCount => targetCount;

    public override bool Matches(QuestEvent evt){
        if(evt.type != QuestEventType.TalkedTo) return false;
        if(targetSpeaker == null) return true;
        return evt.speaker == targetSpeaker;
    }

    public override string GetProgressDisplay(int progress) => string.Format(completionFormat, progress, targetCount);
}
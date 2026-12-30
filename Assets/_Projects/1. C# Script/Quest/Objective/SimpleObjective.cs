using UnityEngine;

[CreateAssetMenu(fileName = "Simple Objective", menuName = "Quest/Objectives/Simple")]
public class SimpleObjective : QuestObjective
{
    [SerializeField, Min(1)] private int targetCount = 1;
    [SerializeField] private string completionFormat = "{0}/{1}";

    public override int TargetCount => targetCount;
    public override bool Matches(QuestEvent evt) => false;
    public override string GetProgressDisplay(int progress) => string.Format(completionFormat, progress, targetCount);
}
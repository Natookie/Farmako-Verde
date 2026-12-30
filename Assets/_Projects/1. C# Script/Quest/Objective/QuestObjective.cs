using UnityEngine;

public enum QuestEventType { Planted, Harvested, Killed, TalkedTo, Equipped, ItemObtained, Custom }

public struct QuestEvent
{
    public QuestEventType type;
    public string key;
    public int amount;
    public Speaker speaker;
    public ItemData item;
}

public abstract class QuestObjective : ScriptableObject
{
    public abstract int TargetCount { get; }
    public abstract string GetProgressDisplay(int progress);
    public abstract bool Matches(QuestEvent evt);
    public virtual bool IsComplete(int progress) => TargetCount > 0 && progress >= TargetCount;
    public virtual int GetInitialProgress() => 0;
}
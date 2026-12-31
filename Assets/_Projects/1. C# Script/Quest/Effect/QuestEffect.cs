using UnityEngine;

public abstract class QuestEffect : ScriptableObject
{
    public abstract void Execute(string questId, bool isComplete);
}
using UnityEngine;

public abstract class DialogueCondition : ScriptableObject
{
    public abstract bool IsMet();
    public virtual void OnConsumed() { }
}
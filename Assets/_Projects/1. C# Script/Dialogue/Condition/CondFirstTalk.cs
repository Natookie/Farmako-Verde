using UnityEngine;

[CreateAssetMenu(fileName = "Cond_FirstTalk", menuName = "Dialogue/Conditions/First Talk")]
public class CondFirstTalk : DialogueCondition
{
    [Tooltip("Leave empty to key off the owning DialogueTrigger's GameObject.")]
    [SerializeField] private string keyOverride;

    private string resolvedKey;

    public override bool IsMet(){
        resolvedKey = string.IsNullOrEmpty(keyOverride) ? DialogueFlags.CurrentTriggerKey : keyOverride;
        return !DialogueFlags.Has(resolvedKey);
    }

    public override void OnConsumed(){
        if(string.IsNullOrEmpty(resolvedKey)) return;
        DialogueFlags.Set(resolvedKey);
    }
}
using UnityEngine;

[CreateAssetMenu(fileName = "Cond_FirstTalk", menuName = "Dialogue/Conditions/First Talk")]
public class CondFirstTalk : DialogueCondition
{
    [Tooltip("Leave empty to key off the owning DialogueTrigger's GameObject.")]
    [SerializeField] private string keyOverride;

    string ResolveKey() => string.IsNullOrEmpty(keyOverride) ? DialogueFlags.CurrentTriggerKey : keyOverride;
    public override bool IsMet() => !DialogueFlags.Has(ResolveKey());
    public override void OnConsumed(){
        string key = ResolveKey();
        if(string.IsNullOrEmpty(key)) return;
        DialogueFlags.Set(key);
    }
}
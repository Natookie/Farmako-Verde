using UnityEngine;
using System.Collections.Generic;
using NaughtyAttributes;

public class DialogueTrigger : MonoBehaviour, IInteractable
{
    [System.Serializable]
    public class Entry
    {
        [SerializeField] private DialogueCondition condition;
        [SerializeField] private DialogueGraph graph;

        public DialogueCondition Condition => condition;
        public DialogueGraph Graph => graph;
    }

    [Header("ENTRIES"), Tooltip("First entry whose condition is met wins")]
    [SerializeField] private List<Entry> entries = new List<Entry>();
    [SerializeField] private Speaker speaker;

    [Header("QUICK DEBUG")]
    [ReadOnly] [SerializeField] private string resolvedGraphName;

    void IInteractable.Interact(){
        DialogueFlags.CurrentTriggerKey = GetInstanceKey();

        Entry chosen = PickEntry();
        if(chosen == null || chosen.Graph == null){
            Debug.LogWarning($"DialogueTrigger on {name}: no matching entry / graph.");
            return;
        }

        resolvedGraphName = chosen.Graph.name;

        PanelManager.Instance.ToggleDialogue();
        DialogueManager.Instance.StartDialogue(chosen.Graph, speaker);

        chosen.Condition?.OnConsumed();
    }

    Entry PickEntry(){
        for(int i = 0; i < entries.Count; i++){
            Entry e = entries[i];
            if(e == null || e.Graph == null) continue;
            if(e.Condition == null || e.Condition.IsMet()) return e;
        }
        return null;
    }

    string GetInstanceKey() => $"{gameObject.scene.name}_{gameObject.name}";
    string IInteractable.GetPrompt() => speaker != null ? $"Talk to {speaker.speakerName}" : "Talk";

    void IInteractable.OnHoverEnter() { }
    void IInteractable.OnHoverExit() { }
}
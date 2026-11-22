using UnityEngine;

public class DialogueTrigger : MonoBehaviour, IInteractable
{
    [Header("REFERENCES")]
    [SerializeField] private DialogueGraph graph;

    void IInteractable.Interact(){
        PanelManager.Instance.ToggleDialogue();
        DialogueManager.Instance.StartDialogue(graph);
    }
}
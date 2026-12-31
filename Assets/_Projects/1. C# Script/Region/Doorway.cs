using UnityEngine;
using UnityEngine.Events;

public class Doorway : MonoBehaviour, IInteractable
{
    [SerializeField] private string prompt = "Interact Here";
    [SerializeField] private string id;
    public string Id => id;

    public UnityEvent evt;
    void IInteractable.Interact(){
        QuestEvents.Interacted(id);
        evt.Invoke();
    }
    string IInteractable.GetPrompt() => prompt;

    void IInteractable.OnHoverEnter() { }
    void IInteractable.OnHoverExit() { }
}
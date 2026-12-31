using UnityEngine;

public class BrewingStation : MonoBehaviour, IInteractable
{
    [SerializeField] private string prompt = "Interact Here";
    [SerializeField] private string id;
    public string Id => id;

    void IInteractable.Interact(){
        QuestEvents.Interacted(id);
        PanelManager.Instance.ToggleBrewing();
    }
    string IInteractable.GetPrompt() => prompt;

    void IInteractable.OnHoverEnter() { }
    void IInteractable.OnHoverExit() { }
}
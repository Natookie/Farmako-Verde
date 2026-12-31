using UnityEngine;

public class ShrineStation : MonoBehaviour, IInteractable
{
    [SerializeField] private string prompt = "Interact Here";
    [SerializeField] private string id;
    public string Id => id;

    void IInteractable.Interact(){
        QuestEvents.Interacted(id);
        PanelManager.Instance.ToggleShrine();
    }
    string IInteractable.GetPrompt() => prompt;

    void IInteractable.OnHoverEnter() { }
    void IInteractable.OnHoverExit() { }

}
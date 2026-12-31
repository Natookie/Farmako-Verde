using UnityEngine;

public class OrderBoardStation : MonoBehaviour, IInteractable
{
    [SerializeField] private string prompt = "Interact Here";
    [SerializeField] private string id;

    void IInteractable.Interact(){
        QuestEvents.Interacted(id);
        if(PanelManager.Instance != null) PanelManager.Instance.ToggleOrderBoard();
    }

    string IInteractable.GetPrompt() => prompt;

    void IInteractable.OnHoverEnter() { }
    void IInteractable.OnHoverExit() { }
}
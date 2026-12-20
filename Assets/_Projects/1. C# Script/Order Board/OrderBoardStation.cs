using UnityEngine;

public class OrderBoardStation : MonoBehaviour, IInteractable
{
    [SerializeField] private string prompt = "Interact Here";

    void IInteractable.Interact(){
        if(PanelManager.Instance != null)
            PanelManager.Instance.ToggleOrderBoard();
    }

    string IInteractable.GetPrompt() => prompt;

    void IInteractable.OnHoverEnter() { }
    void IInteractable.OnHoverExit() { }
}
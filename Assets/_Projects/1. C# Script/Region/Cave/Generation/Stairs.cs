using UnityEngine;

public class Stairs : MonoBehaviour, IInteractable
{
    [SerializeField] private string prompt = "Interact Here";

    void IInteractable.Interact(){
        if(CaveUI.Instance == null) return;
        CaveUI.Instance.ToggleCavePanel();
    }

    void IInteractable.OnHoverEnter() { }
    void IInteractable.OnHoverExit() { }

    string IInteractable.GetPrompt() => prompt;
}
using UnityEngine;
using Nova;

public class Stairs : MonoBehaviour, IInteractable
{   
    [SerializeField] private string prompt = "Interact Here";

    void IInteractable.Interact(){
        if(PanelManager.Instance != null && PanelManager.Instance.IsAnyPanelOpen) return;
        if(CaveUI.Instance == null) return;
        CaveUI.Instance.ToggleCavePanel();
    }

    void OnMouseDown(){
        if(PanelManager.Instance != null && PanelManager.Instance.IsAnyPanelOpen) return;
        if(CaveUI.Instance == null) return;
        CaveUI.Instance.ToggleCavePanel();
    }

    string IInteractable.GetPrompt() => prompt;
}
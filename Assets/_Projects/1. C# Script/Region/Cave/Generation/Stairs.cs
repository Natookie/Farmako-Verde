using UnityEngine;
using Nova;

public class Stairs : MonoBehaviour, IInteractable
{   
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
}
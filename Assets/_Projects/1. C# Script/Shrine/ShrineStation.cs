using UnityEngine;

public class ShrineStation : MonoBehaviour, IInteractable
{
    [SerializeField] private string prompt = "Interact Here";

    void IInteractable.Interact() => PanelManager.Instance.ToggleShrine();
    string IInteractable.GetPrompt() => prompt;

    void IInteractable.OnHoverEnter() { }
    void IInteractable.OnHoverExit() { }
}
using UnityEngine;

public class BrewingStation : MonoBehaviour, IInteractable
{
    [SerializeField] private string prompt = "Interact Here";

    void IInteractable.Interact() => PanelManager.Instance.ToggleBrewing();
    string IInteractable.GetPrompt() => prompt;

    void IInteractable.OnHoverEnter() { }
    void IInteractable.OnHoverExit() { }
}
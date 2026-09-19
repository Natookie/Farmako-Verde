using UnityEngine;

public class BrewingStation : MonoBehaviour, IInteractable
{
    void IInteractable.Interact() => PanelManager.Instance.ToggleBrewing();
}
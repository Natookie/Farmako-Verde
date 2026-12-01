using UnityEngine;

public class ShrineStation : MonoBehaviour, IInteractable
{
    void IInteractable.Interact() => PanelManager.Instance.ToggleShrine();
}
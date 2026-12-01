using UnityEngine;
using Nova;

public class Stairs : MonoBehaviour, IInteractable
{   
    void IInteractable.Interact() => CaveUI.Instance.ToggleCavePanel();
    void OnMouseDown() => CaveUI.Instance.ToggleCavePanel();
}
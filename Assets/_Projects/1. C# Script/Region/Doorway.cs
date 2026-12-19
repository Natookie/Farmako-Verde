using UnityEngine;
using UnityEngine.Events;

public class Doorway : MonoBehaviour, IInteractable
{
    [SerializeField] private string prompt = "Interact Here";

    public UnityEvent evt;
    void IInteractable.Interact() => evt.Invoke();
    string IInteractable.GetPrompt() => prompt;

    void IInteractable.OnHoverEnter() { }
    void IInteractable.OnHoverExit() { }
}
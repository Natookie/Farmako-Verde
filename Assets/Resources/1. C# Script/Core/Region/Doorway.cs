using UnityEngine;
using UnityEngine.Events;

public class Doorway : MonoBehaviour, IInteractable
{
    public UnityEvent evt;
    void IInteractable.Interact() => evt.Invoke();
}
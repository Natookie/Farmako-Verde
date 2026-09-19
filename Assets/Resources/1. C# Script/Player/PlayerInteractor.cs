using UnityEngine;

public class PlayerInteractor : MonoBehaviour
{
    [SerializeField] private float range = 2f;

    public void TryInteract(){
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, range);
        foreach(Collider2D c in hits){
            IInteractable interactable = c.GetComponent<IInteractable>();
            if(interactable != null){
                interactable.Interact();
                return;
            }
        }
    }
}
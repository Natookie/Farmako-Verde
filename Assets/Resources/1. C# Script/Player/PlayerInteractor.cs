using UnityEngine;

public class PlayerInteractor : MonoBehaviour
{
    [SerializeField] private float range = 2f;
    [SerializeField] private float height = 2f;
    [SerializeField] private LayerMask interactableMask = ~0;

    public void TryInteract(){
        Vector3 bottom = transform.position + Vector3.down * (height * 0.5f);
        Vector3 top    = transform.position + Vector3.up   * (height * 0.5f);

        Collider[] hits = Physics.OverlapCapsule(bottom, top, range, interactableMask, QueryTriggerInteraction.Collide);
        foreach(Collider c in hits){
            if(c.gameObject == gameObject) continue;

            IInteractable interactable = c.GetComponentInParent<IInteractable>();
            if(interactable != null){
                interactable.Interact();
                return;
            }
        }
    }
}
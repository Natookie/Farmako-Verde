using UnityEngine;
using System.Collections.Generic;

public class PlayerInteractor : MonoBehaviour
{
    [Header("DETECTION")]
    [SerializeField] private float range = 2f;
    [SerializeField] private float height = 2f;
    [SerializeField] private LayerMask interactableMask = ~0;
    [SerializeField] private float scanInterval = 0.1f;

    [Header("REFERENCES")]
    [SerializeField] private PromptUI promptUI;

    private readonly Collider[] hits = new Collider[16];
    private readonly Dictionary<Collider, IInteractable> interactableCache = new Dictionary<Collider, IInteractable>();
    private readonly HashSet<Collider> seenThisScan = new HashSet<Collider>();

    private IInteractable currentTarget;
    private float scanTimer;
    private Vector3 lastScanPos;

    void Update(){
        scanTimer -= Time.deltaTime;

        bool moved = (transform.position - lastScanPos).sqrMagnitude > 0.0001f;

        if(scanTimer <= 0f && moved){
            scanTimer = scanInterval;
            lastScanPos = transform.position;
            RefreshTarget();
            UpdatePrompt();
        }
    }

    void RefreshTarget(){
        currentTarget = null;
        seenThisScan.Clear();

        Vector3 bottom = transform.position + Vector3.down * (height * 0.5f);
        Vector3 top    = transform.position + Vector3.up   * (height * 0.5f);

        int count = Physics.OverlapCapsuleNonAlloc(bottom, top, range, hits, interactableMask, QueryTriggerInteraction.Collide);

        float bestDist = float.MaxValue;

        for(int i = 0; i < count; i++){
            Collider c = hits[i];
            if(c == null || c.gameObject == gameObject) continue;

            seenThisScan.Add(c);

            if(!interactableCache.TryGetValue(c, out IInteractable interactable)){
                interactable = c.GetComponentInParent<IInteractable>();
                interactableCache[c] = interactable;
            }

            if(interactable == null) continue;

            float dist = (c.transform.position - transform.position).sqrMagnitude;
            if(dist < bestDist){
                bestDist = dist;
                currentTarget = interactable;
            }
        }

        PruneCache();
    }

    void PruneCache(){
        if(interactableCache.Count <= seenThisScan.Count) return;

        cachedPruneBuffer.Clear();
        foreach(var kvp in interactableCache){
            if(!seenThisScan.Contains(kvp.Key)) cachedPruneBuffer.Add(kvp.Key);
        }
        for(int i = 0; i < cachedPruneBuffer.Count; i++) interactableCache.Remove(cachedPruneBuffer[i]);
    }

    private readonly List<Collider> cachedPruneBuffer = new List<Collider>();

    void UpdatePrompt(){
        if(promptUI == null) return;
        promptUI.SetInteraction(currentTarget != null ? currentTarget.GetPrompt() : "");
    }

    public void TryInteract(){
        if(currentTarget != null){
            currentTarget.Interact();
            return;
        }

        RefreshTarget();
        currentTarget?.Interact();
        UpdatePrompt();
    }
}
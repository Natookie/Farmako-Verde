using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using NaughtyAttributes;

public class PlayerInteractor : MonoBehaviour
{
    [Header("PROXIMITY")]
    [SerializeField] private float range = 2f;
    [SerializeField] private float height = 2f;
    [SerializeField] private LayerMask interactableMask = ~0;
    [SerializeField] private float scanInterval = 0.1f;

    [Header("MOUSE")]
    [SerializeField] private Camera mainCamera;
    [SerializeField] private float clickRange = 3f;
    [SerializeField] private LayerMask hoverBlockMask = 0;
    [SerializeField] private int hoverMaxHits = 16;

    [Header("REFERENCES")]
    [SerializeField] private PromptUI promptUI;
    [SerializeField] private PlayerCombat combat;
    [SerializeField] private PlayerMining mining;

    [Header("QUICK DEBUG")]
    [SerializeField, ReadOnly] private string currentProximityTarget;
    [SerializeField, ReadOnly] private string currentClickTarget;

    private readonly Collider[] hits = new Collider[16];
    private readonly Dictionary<Collider, IInteractable> interactableCache = new Dictionary<Collider, IInteractable>();
    private readonly HashSet<Collider> seenThisScan = new HashSet<Collider>();
    private readonly List<Collider> cachedPruneBuffer = new List<Collider>();

    private RaycastHit[] hoverHits = new RaycastHit[16];
    private readonly List<RaycastHit> hoverSorted = new List<RaycastHit>(16);

    private IInteractable currentTarget;
    private float scanTimer;
    private Vector3 lastScanPos;

    private IInteractable currentClickInteractable;
    private Collider currentClickCollider;

    void Awake(){
        if(combat == null) combat = GetComponent<PlayerCombat>();
        if(mining == null) mining = GetComponent<PlayerMining>();

        hoverMaxHits = Mathf.Max(1, hoverMaxHits);
        hoverHits = new RaycastHit[hoverMaxHits];
    }

    void Update(){
        UpdateProximity();
        UpdateMouseHover();

        if(Mouse.current == null) return;

        bool overUI = PointerState.IsPointerOverInteractiveUI();
        bool panelOpen = PanelManager.Instance != null && PanelManager.Instance.IsAnyPanelOpen;

        bool lmbPressed = Mouse.current.leftButton.wasPressedThisFrame;
        bool lmbHeld = Mouse.current.leftButton.isPressed;

        if(lmbPressed && !overUI && !panelOpen){
            if(TryInteractClicked()) return;
        }

        if(lmbHeld && !overUI && !panelOpen){
            if(combat != null) combat.TryFire();
            if(mining != null) mining.TryMine();
        }
    }

    #region PROXIMITY
    void UpdateProximity(){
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
                currentProximityTarget = interactable.GetPrompt();
            }
        }

        if(currentTarget == null) currentProximityTarget = "";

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

    void UpdatePrompt(){
        if(promptUI == null) return;
        promptUI.SetInteraction(currentTarget != null ? currentTarget.GetPrompt() : "");
    }
    #endregion

    #region MOUSE
    void UpdateMouseHover(){
        IInteractable hitInteractable = null;
        Collider hitCollider = null;

        if(mainCamera != null && Mouse.current != null){
            Ray ray = mainCamera.ScreenPointToRay(Mouse.current.position.ReadValue());

            int count = Physics.RaycastNonAlloc(ray, hoverHits, 100f, interactableMask, QueryTriggerInteraction.Collide);

            if(count > 0){
                hoverSorted.Clear();
                for(int i = 0; i < count; i++) hoverSorted.Add(hoverHits[i]);
                hoverSorted.Sort(CompareHitDistance);

                float blockerDist = float.MaxValue;

                for(int i = 0; i < hoverSorted.Count; i++){
                    RaycastHit h = hoverSorted[i];

                    if(hoverBlockMask != 0 && ((hoverBlockMask.value & (1 << h.collider.gameObject.layer)) != 0)){
                        blockerDist = h.distance;
                        break;
                    }

                    if(h.distance >= blockerDist) break;

                    IInteractable interactable = h.collider.GetComponentInParent<IInteractable>();
                    if(interactable == null) continue;

                    if(!IsWithinRange(h.collider, clickRange)) continue;

                    hitInteractable = interactable;
                    hitCollider = h.collider;
                    break;
                }
            }
        }

        if(hitInteractable == currentClickInteractable) return;

        if(currentClickInteractable != null)
            currentClickInteractable.OnHoverExit();

        currentClickInteractable = hitInteractable;
        currentClickCollider = hitCollider;

        if(currentClickInteractable != null){
            currentClickInteractable.OnHoverEnter();
            currentClickTarget = currentClickCollider != null ? currentClickCollider.name : "(unknown)";
        }
        else currentClickTarget = "";
    }

    static int CompareHitDistance(RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance);

    bool TryInteractClicked(){
        if(currentClickInteractable == null) return false;
        if(!IsWithinRange(currentClickCollider, clickRange)) return false;

        DoInteract(currentClickInteractable);
        return true;
    }

    bool IsWithinRange(Collider collider, float maxRange){
        if(collider == null) return false;
        if(maxRange <= 0f) return true;

        Vector3 closest = collider.bounds.ClosestPoint(transform.position);
        return Vector3.Distance(transform.position, closest) <= maxRange;
    }
    #endregion

    public void TryInteract(){
        if(currentTarget != null){
            DoInteract(currentTarget);
            return;
        }

        RefreshTarget();
        DoInteract(currentTarget);
        UpdatePrompt();
    }

    void DoInteract(IInteractable target){
        if(target == null) return;

        target.Interact();

        if(target is MonoBehaviour mb){
            QuestTargetId idComp = mb.GetComponentInParent<QuestTargetId>();
            if(idComp != null) QuestEvents.Interacted(idComp.Id);
        }
    }
}